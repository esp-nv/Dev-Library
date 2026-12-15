[⬅️ Предишна](11-03-API-Design-And-Communication-Protocols-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-00-Event-Driven-Architecture-And-Messaging.md)

---

# ☕ 11-04. API Design & Communication Protocols — Java 21+

**Резюме:** Продукционна имплементация на ключовите шаблони за проектиране на модерни API и комуникационни протоколи в **Java 21+**. Покрива **Idempotency Key Handler** (защита срещу дублирани `POST` операции с откриване на `422 Conflict` при променено тяло), **Opaque Cursor (Keyset) Pagination** с HMAC-SHA256 подпис срещу манипулация от клиента, **Webhook HMAC-SHA256 Signer & Verifier** (със защита срещу **Replay Attacks** и **Timing Attacks** чрез `MessageDigest.isEqual`), стандартизирани **RFC 9457 Problem Details** грешки, продукционни Java инструменти (**Spring Boot 3 + `ProblemDetail`**, **`grpc-java`**, **Netflix DGS / Spring for GraphQL**) и изолирани **JUnit 5** тестове.

---

## 1. Idempotency Key Handler (Безопасни Повторения на `POST` Заявки)

Осигурява точно-веднъж изпълнение (`Exactly-Once`) при мрежови прекъсвания и повторения на мутиращи HTTP заявки чрез атомарно заключване по `Idempotency-Key` и SHA-256 хеш на payload-а:

```java
package io.devlibrary.apidesign;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.HexFormat;
import java.util.Map;
import java.util.Objects;
import java.util.concurrent.ConcurrentHashMap;
import java.util.function.Function;

public final class IdempotencyProcessor {

    public static final class IdempotencyConflictException extends RuntimeException {
        public IdempotencyConflictException(String message) {
            super(message);
        }
    }

    public record ApiResponse(int statusCode, String jsonBody) {}

    public record ExecutionResult(ApiResponse response, boolean replayed) {}

    private enum EntryState { IN_PROGRESS, COMPLETED }

    private static final class IdempotencyRecord {
        final String payloadHash;
        EntryState state;
        Instant expiresAt;
        ApiResponse response;

        IdempotencyRecord(String payloadHash, EntryState state, Instant expiresAt) {
            this.payloadHash = payloadHash;
            this.state = state;
            this.expiresAt = expiresAt;
        }
    }

    private final Duration ttl;
    private final Clock clock;
    private final Map<String, IdempotencyRecord> records = new ConcurrentHashMap<>();
    private final Object lock = new Object();

    public IdempotencyProcessor(Duration ttl, Clock clock) {
        this.ttl = Objects.requireNonNull(ttl);
        this.clock = Objects.requireNonNull(clock);
    }

    public IdempotencyProcessor() {
        this(Duration.ofHours(24), Clock.systemUTC());
    }

    private static String sha256Hex(String input) {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            byte[] hash = digest.digest(input.getBytes(StandardCharsets.UTF_8));
            return HexFormat.of().formatHex(hash);
        } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException("SHA-256 не е наличен.", e);
        }
    }

    public ExecutionResult execute(
            String idempotencyKey,
            String payloadJson,
            Function<String, ApiResponse> handler) {

        if (idempotencyKey == null || idempotencyKey.isBlank()) {
            throw new IllegalArgumentException("Idempotency-Key не може да бъде празен.");
        }

        String payloadHash = sha256Hex(payloadJson);
        Instant now = clock.instant();
        IdempotencyRecord record;

        synchronized (lock) {
            IdempotencyRecord existing = records.get(idempotencyKey);
            if (existing != null && existing.expiresAt.isAfter(now)) {
                if (!existing.payloadHash.equals(payloadHash)) {
                    throw new IdempotencyConflictException(
                            "Idempotency-Key вече е използван с различно тяло на заявката.");
                }
                if (existing.state == EntryState.IN_PROGRESS) {
                    throw new IdempotencyConflictException(
                            "Заявка с този Idempotency-Key се обработва в момента.");
                }
                return new ExecutionResult(existing.response, true);
            }

            record = new IdempotencyRecord(payloadHash, EntryState.IN_PROGRESS, now.plus(ttl));
            records.put(idempotencyKey, record);
        }

        try {
            ApiResponse response = handler.apply(payloadJson);
            synchronized (lock) {
                record.state = EntryState.COMPLETED;
                record.response = response;
                record.expiresAt = clock.instant().plus(ttl);
            }
            return new ExecutionResult(response, false);
        } catch (RuntimeException ex) {
            synchronized (lock) {
                records.remove(idempotencyKey);
            }
            throw ex;
        }
    }
}
```

---

## 2. Opaque Cursor (Keyset) Pagination с HMAC-SHA256 Подпис

Кодира позицията (`createdAt`, `id`) в непрозрачен Base64URL токен и го подписва с `HmacSHA256`, като използва `MessageDigest.isEqual` за проверка в константно време срещу Timing атаки:

```java
package io.devlibrary.apidesign;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.MessageDigest;
import java.time.Instant;
import java.util.Arrays;
import java.util.Base64;
import java.util.List;
import javax.crypto.Mac;
import javax.crypto.spec.SecretKeySpec;

public final class CursorPaginator {

    public static final class InvalidCursorException extends RuntimeException {
        public InvalidCursorException(String message) {
            super(message);
        }
    }

    public record OrderRecord(String id, Instant createdAt, long amountCents) {}

    public record CursorPosition(Instant createdAt, String id) {}

    public record CursorPage<T>(List<T> items, String nextCursor, boolean hasMore) {}

    private final byte[] secret;

    public CursorPaginator(byte[] signingSecret) {
        if (signingSecret == null || signingSecret.length < 16) {
            throw new IllegalArgumentException("Тайният ключ трябва да е поне 16 байта.");
        }
        this.secret = Arrays.copyOf(signingSecret, signingSecret.length);
    }

    private byte[] computeShortMac(byte[] data) {
        try {
            Mac mac = Mac.getInstance("HmacSHA256");
            mac.init(new SecretKeySpec(secret, "HmacSHA256"));
            byte[] full = mac.doFinal(data);
            return Arrays.copyOf(full, 16);
        } catch (GeneralSecurityException e) {
            throw new IllegalStateException("Грешка при HMAC изчисление.", e);
        }
    }

    public String encodeCursor(CursorPosition pos) {
        String rawPayload = pos.createdAt().toString() + "|" + pos.id();
        byte[] payloadBytes = rawPayload.getBytes(StandardCharsets.UTF_8);
        byte[] shortMac = computeShortMac(payloadBytes);

        byte[] combined = new byte[payloadBytes.length + 1 + shortMac.length];
        System.arraycopy(payloadBytes, 0, combined, 0, payloadBytes.length);
        combined[payloadBytes.length] = (byte) '.';
        System.arraycopy(shortMac, 0, combined, payloadBytes.length + 1, shortMac.length);

        return Base64.getUrlEncoder().withoutPadding().encodeToString(combined);
    }

    public CursorPosition decodeCursor(String cursor) {
        byte[] decoded;
        try {
            decoded = Base64.getUrlDecoder().decode(cursor);
        } catch (IllegalArgumentException e) {
            throw new InvalidCursorException("Невалиден Base64URL формат на курсора.");
        }

        int dotIndex = -1;
        for (int i = decoded.length - 1; i >= 0; i--) {
            if (decoded[i] == (byte) '.') {
                dotIndex = i;
                break;
            }
        }

        if (dotIndex <= 0 || decoded.length - dotIndex - 1 != 16) {
            throw new InvalidCursorException("Невалидна структура на курсора.");
        }

        byte[] payloadBytes = Arrays.copyOfRange(decoded, 0, dotIndex);
        byte[] providedMac = Arrays.copyOfRange(decoded, dotIndex + 1, decoded.length);
        byte[] expectedMac = computeShortMac(payloadBytes);

        if (!MessageDigest.isEqual(providedMac, expectedMac)) {
            throw new InvalidCursorException("Подписът на курсора е невалиден.");
        }

        String rawPayload = new String(payloadBytes, StandardCharsets.UTF_8);
        int sepIndex = rawPayload.indexOf('|');
        if (sepIndex <= 0) {
            throw new InvalidCursorException("Повреден payload в курсора.");
        }

        Instant ts = Instant.parse(rawPayload.substring(0, sepIndex));
        String id = rawPayload.substring(sepIndex + 1);
        return new CursorPosition(ts, id);
    }

    public CursorPage<OrderRecord> paginate(List<OrderRecord> sortedDescItems, int limit, String cursor) {
        if (limit <= 0) {
            throw new IllegalArgumentException("limit трябва да е > 0.");
        }

        CursorPosition startPos = (cursor != null && !cursor.isBlank()) ? decodeCursor(cursor) : null;

        List<OrderRecord> window = sortedDescItems.stream()
                .filter(item -> startPos == null
                        || item.createdAt().isBefore(startPos.createdAt())
                        || (item.createdAt().equals(startPos.createdAt())
                                && item.id().compareTo(startPos.id()) < 0))
                .limit(limit + 1L)
                .toList();

        boolean hasMore = window.size() > limit;
        List<OrderRecord> pageItems = hasMore ? window.subList(0, limit) : window;

        String nextCursor = null;
        if (hasMore && !pageItems.isEmpty()) {
            OrderRecord last = pageItems.getLast();
            nextCursor = encodeCursor(new CursorPosition(last.createdAt(), last.id()));
        }

        return new CursorPage<>(pageItems, nextCursor, hasMore);
    }
}
```

---

## 3. Webhook HMAC-SHA256 Signer/Verifier & RFC 9457 Problem Details

Използва `java.time.Clock` за тестируема защита срещу **Replay Attacks** и `MessageDigest.isEqual` срещу **Timing Attacks**:

```java
package io.devlibrary.apidesign;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.MessageDigest;
import java.time.Clock;
import java.time.Duration;
import java.util.Arrays;
import java.util.HexFormat;
import javax.crypto.Mac;
import javax.crypto.spec.SecretKeySpec;

public final class WebhookSigner {

    public static final class WebhookVerificationException extends RuntimeException {
        public WebhookVerificationException(String message) {
            super(message);
        }
    }

    public record SignedHeaders(String timestampHeader, String signatureHeader) {}

    public record ProblemDetails(
            String type,
            String title,
            int status,
            String detail,
            String instance,
            String traceId) {}

    private final byte[] secret;
    private final Duration tolerance;
    private final Clock clock;

    public WebhookSigner(byte[] secret, Duration tolerance, Clock clock) {
        this.secret = Arrays.copyOf(secret, secret.length);
        this.tolerance = tolerance;
        this.clock = clock;
    }

    public SignedHeaders sign(byte[] rawBody, long unixTimestamp) {
        try {
            byte[] prefix = (unixTimestamp + ".").getBytes(StandardCharsets.UTF_8);
            byte[] signedPayload = new byte[prefix.length + rawBody.length];
            System.arraycopy(prefix, 0, signedPayload, 0, prefix.length);
            System.arraycopy(rawBody, 0, signedPayload, prefix.length, rawBody.length);

            Mac mac = Mac.getInstance("HmacSHA256");
            mac.init(new SecretKeySpec(secret, "HmacSHA256"));
            String hex = HexFormat.of().formatHex(mac.doFinal(signedPayload));

            return new SignedHeaders(String.valueOf(unixTimestamp), "v1=" + hex);
        } catch (GeneralSecurityException e) {
            throw new IllegalStateException("Грешка при подписване на Webhook.", e);
        }
    }

    public SignedHeaders sign(byte[] rawBody) {
        return sign(rawBody, clock.instant().getEpochSecond());
    }

    public void verify(byte[] rawBody, String timestampHeader, String signatureHeader) {
        long ts;
        try {
            ts = Long.parseLong(timestampHeader.trim());
        } catch (NumberFormatException e) {
            throw new WebhookVerificationException("Невалиден X-Timestamp header.");
        }

        long now = clock.instant().getEpochSecond();
        if (Math.abs(now - ts) > tolerance.toSeconds()) {
            throw new WebhookVerificationException("Webhook timestamp е извън допустимия времеви прозорец (Replay защита).");
        }

        SignedHeaders expected = sign(rawBody, ts);
        byte[] providedBytes = signatureHeader.trim().getBytes(StandardCharsets.UTF_8);
        byte[] expectedBytes = expected.signatureHeader().getBytes(StandardCharsets.UTF_8);

        if (!MessageDigest.isEqual(providedBytes, expectedBytes)) {
            throw new WebhookVerificationException("Невалиден HMAC-SHA256 подпис.");
        }
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **Spring Boot 3 + `ProblemDetail` (Spring Framework 6):** Нативна поддръжка на **RFC 9457 (`application/problem+json`)**, декларативна валидация с Jakarta Validation и Virtual Threads (Project Loom) за висока пропускателна способност.
* **`grpc-java` + `protobuf-maven-plugin`:** Високопроизводителна Java имплементация на **gRPC** върху Netty HTTP/2 с автоматично генериране на типово-безопасни stub класове от `.proto` дефиниции.
* **Netflix DGS / Spring for GraphQL:** Водещите GraphQL рамки за Java с кодогенерация от GraphQL схеми, `BatchLoader` поддръжка срещу N+1 заявки и инструменти за ограничаване на сложността на заявките.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package io.devlibrary.apidesign;

import static org.junit.jupiter.api.Assertions.*;

import io.devlibrary.apidesign.CursorPaginator.InvalidCursorException;
import io.devlibrary.apidesign.CursorPaginator.OrderRecord;
import io.devlibrary.apidesign.IdempotencyProcessor.ApiResponse;
import io.devlibrary.apidesign.IdempotencyProcessor.IdempotencyConflictException;
import io.devlibrary.apidesign.WebhookSigner.WebhookVerificationException;
import java.nio.charset.StandardCharsets;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneOffset;
import java.util.List;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.concurrent.atomic.AtomicReference;
import org.junit.jupiter.api.Test;

final class ApiDesignPatternsTest {

    @Test
    void idempotencyProcessorReplaysResponseAndBlocksPayloadChange() {
        var processor = new IdempotencyProcessor();
        var calls = new AtomicInteger(0);

        var res1 = processor.execute("idem-java-01", "{\"amount\":250}", body -> {
            calls.incrementAndGet();
            return new ApiResponse(201, "{\"paymentId\":\"pay_900\"}");
        });

        assertEquals(201, res1.response().statusCode());
        assertFalse(res1.replayed());
        assertEquals(1, calls.get());

        // Повторение със същия ключ и същия payload -> кеширан отговор
        var res2 = processor.execute("idem-java-01", "{\"amount\":250}", body -> {
            calls.incrementAndGet();
            return new ApiResponse(201, "{\"paymentId\":\"pay_901\"}");
        });

        assertEquals(res1.response(), res2.response());
        assertTrue(res2.replayed());
        assertEquals(1, calls.get());

        // Опит за преизползване на ключа с различна сума -> IdempotencyConflictException
        assertThrows(IdempotencyConflictException.class, () ->
                processor.execute("idem-java-01", "{\"amount\":999}", body -> new ApiResponse(201, "{}")));
    }

    @Test
    void cursorPaginatorTraversesPagesAndDetectsTampering() {
        var paginator = new CursorPaginator("java-cursor-secret-key-2026-prod".getBytes(StandardCharsets.UTF_8));
        Instant base = Instant.parse("2026-12-14T10:00:00Z");

        var orders = List.of(
                new OrderRecord("ord-3", base.plusSeconds(30), 3000),
                new OrderRecord("ord-2", base.plusSeconds(20), 2000),
                new OrderRecord("ord-1", base.plusSeconds(10), 1000));

        var page1 = paginator.paginate(orders, 2, null);
        assertEquals(List.of("ord-3", "ord-2"), page1.items().stream().map(OrderRecord::id).toList());
        assertTrue(page1.hasMore());
        assertNotNull(page1.nextCursor());

        var page2 = paginator.paginate(orders, 2, page1.nextCursor());
        assertEquals(List.of("ord-1"), page2.items().stream().map(OrderRecord::id).toList());
        assertFalse(page2.hasMore());
        assertNull(page2.nextCursor());

        String tampered = page1.nextCursor().substring(0, page1.nextCursor().length() - 2) + "ZZ";
        assertThrows(InvalidCursorException.class, () -> paginator.paginate(orders, 2, tampered));
    }

    @Test
    void webhookSignerVerifiesSignatureAndBlocksReplayAttacks() {
        var currentInstant = new AtomicReference<>(Instant.parse("2026-12-14T15:00:00Z"));
        Clock mutableClock = new Clock() {
            @Override public ZoneOffset getZone() { return ZoneOffset.UTC; }
            @Override public Clock withZone(java.time.ZoneId zone) { return this; }
            @Override public Instant instant() { return currentInstant.get(); }
        };

        var signer = new WebhookSigner(
                "whsec_java_live_secret_987654".getBytes(StandardCharsets.UTF_8),
                Duration.ofMinutes(5),
                mutableClock);

        byte[] body = "{\"event\":\"payment.captured\"}".getBytes(StandardCharsets.UTF_8);
        var headers = signer.sign(body);

        assertDoesNotThrow(() -> signer.verify(body, headers.timestampHeader(), headers.signatureHeader()));

        // Replay атака след 10 минути
        currentInstant.set(currentInstant.get().plus(Duration.ofMinutes(10)));
        assertThrows(WebhookVerificationException.class,
                () -> signer.verify(body, headers.timestampHeader(), headers.signatureHeader()));
    }
}
```

---

[⬅️ Предишна](11-03-API-Design-And-Communication-Protocols-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-00-Event-Driven-Architecture-And-Messaging.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
