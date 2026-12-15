[⬅️ Предишна](01-03-RESTful-API-Design-And-Production-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-05-RESTful-API-Design-And-Production-PHP-Laravel.md)

---

# ☕ 01-04. RESTful API Design, Validation, RFC 9457 & Rate Limiting — Java

**Резюме:** Продукционна имплементация на ключовите RESTful API механизми в **Java 21+**. Покрива стандартизирани грешки по **RFC 9457 (`ApiProblemDetails`)**, thread-safe защита от дублирани `POST` заявки чрез **`IdempotencyStore`** със SHA-256 fingerprint, **Cursor (Keyset) пагинация**, **`TokenBucketRateLimiter`**, интеграция със **Spring Boot 3+ Web (`@RestControllerAdvice`, `ProblemDetail`)** и изолирани **`JUnit 5`** тестове.

---

## 1. Стандартизирани Грешки по RFC 9457 (`ApiProblemDetails`)

Използваме неизменяем `record`, който моделира `application/problem+json` структурата със строга типизация:

```java
package com.devlibrary.restapi;

import java.util.List;
import java.util.Map;

public record ApiProblemDetails(
        String type,
        String title,
        int status,
        String detail,
        String instance,
        String traceId,
        Map<String, List<String>> errors
) {
    public static ApiProblemDetails of(String type, String title, int status, String detail, String instance) {
        return new ApiProblemDetails(type, title, status, detail, instance, null, null);
    }
}

public final class ApiProblemException extends RuntimeException {
    private final ApiProblemDetails problem;

    public ApiProblemException(ApiProblemDetails problem) {
        super(problem.detail());
        this.problem = problem;
    }

    public ApiProblemDetails getProblem() {
        return problem;
    }
}
```

---

## 2. Идемпотентност на `POST` Заявки (`IdempotencyStore`)

Thread-safe хранилище с `ConcurrentHashMap` и `ReentrantLock` (съвместим с Java 21 Virtual Threads без pinning при чисти in-memory операции), изчисляващо SHA-256 отпечатък на тялото:

```java
package com.devlibrary.restapi;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.time.Duration;
import java.time.Instant;
import java.util.HexFormat;
import java.util.Map;
import java.util.Objects;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.locks.ReentrantLock;

public final class IdempotencyStore {

    public enum Status {
        IN_PROGRESS,
        COMPLETED
    }

    public record StoredHttpResponse(
            int statusCode,
            String jsonBody,
            Map<String, String> headers
    ) {
        public StoredHttpResponse(int statusCode, String jsonBody) {
            this(statusCode, jsonBody, Map.of());
        }
    }

    private static final class Entry {
        final String payloadHash;
        Status status;
        Instant expiresAt;
        StoredHttpResponse response;

        Entry(String payloadHash, Status status, Instant expiresAt) {
            this.payloadHash = payloadHash;
            this.status = status;
            this.expiresAt = expiresAt;
        }
    }

    private final Duration ttl;
    private final Map<String, Entry> entries = new ConcurrentHashMap<>();
    private final ReentrantLock lock = new ReentrantLock();

    public IdempotencyStore(Duration ttl) {
        this.ttl = Objects.requireNonNull(ttl);
    }

    public static String computePayloadHash(String rawPayload) {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            String normalized = rawPayload == null ? "" : rawPayload.trim();
            byte[] hash = digest.digest(normalized.getBytes(StandardCharsets.UTF_8));
            return HexFormat.of().formatHex(hash);
        } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException("SHA-256 algorithm unavailable", e);
        }
    }

    public StoredHttpResponse beginOrReplay(String key, String rawPayload, String instance, Instant now) {
        if (key == null || key.isBlank()) {
            throw new ApiProblemException(ApiProblemDetails.of(
                    "https://example.com",
                    "Missing Idempotency-Key Header",
                    400,
                    "Хедърът 'Idempotency-Key' е задължителен за тази операция.",
                    instance
            ));
        }

        Instant currentTime = now != null ? now : Instant.now();
        String payloadHash = computePayloadHash(rawPayload);

        lock.lock();
        try {
            Entry existing = entries.get(key);
            if (existing != null && !existing.expiresAt.isAfter(currentTime)) {
                entries.remove(key);
                existing = null;
            }

            if (existing == null) {
                entries.put(key, new Entry(payloadHash, Status.IN_PROGRESS, currentTime.plus(ttl)));
                return null;
            }

            if (!existing.payloadHash.equals(payloadHash)) {
                throw new ApiProblemException(ApiProblemDetails.of(
                        "https://example.com",
                        "Idempotency Key Payload Mismatch",
                        422,
                        "Същият Idempotency-Key е използван с различно тяло на заявката.",
                        instance
                ));
            }

            if (existing.status == Status.IN_PROGRESS) {
                throw new ApiProblemException(ApiProblemDetails.of(
                        "https://example.com",
                        "Concurrent Request In Progress",
                        409,
                        "Заявка с този Idempotency-Key все още се обработва.",
                        instance
                ));
            }

            return existing.response;
        } finally {
            lock.unlock();
        }
    }

    public void complete(String key, StoredHttpResponse response, Instant now) {
        Instant currentTime = now != null ? now : Instant.now();
        lock.lock();
        try {
            Entry entry = entries.get(key);
            if (entry != null) {
                entry.status = Status.COMPLETED;
                entry.response = response;
                entry.expiresAt = currentTime.plus(ttl);
            }
        } finally {
            lock.unlock();
        }
    }

    public void abort(String key) {
        lock.lock();
        try {
            entries.remove(key);
        } finally {
            lock.unlock();
        }
    }
}
```

---

## 3. Cursor (Keyset) Пагинация & Token Bucket Rate Limiter

Стабилна пагинация без `OFFSET` деградация с Base64URL курсори и прецизен Token Bucket лимитер:

```java
package com.devlibrary.restapi;

import java.nio.charset.StandardCharsets;
import java.time.Duration;
import java.time.Instant;
import java.util.Base64;
import java.util.Comparator;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.locks.ReentrantLock;
import java.util.function.ToLongFunction;

public final class KeysetPaginator {

    public record CursorPage<T>(
            List<T> items,
            String nextCursor,
            boolean hasMore
    ) {}

    private KeysetPaginator() {}

    public static String encodeCursor(long lastId) {
        String raw = "{\"id\":" + lastId + "}";
        return Base64.getUrlEncoder().withoutPadding()
                .encodeToString(raw.getBytes(StandardCharsets.UTF_8));
    }

    public static long decodeCursor(String cursor, String instance) {
        if (cursor == null || cursor.isBlank()) {
            return 0L;
        }
        try {
            byte bytes = Base64.getUrlDecoder().decode(cursor);
            String json = new String(bytes, StandardCharsets.UTF_8).trim();
            if (!json.startsWith("{\"id\":") || !json.endsWith("}")) {
                throw new IllegalArgumentException("Invalid JSON cursor format");
            }
            String numPart = json.substring(6, json.length() - 1).trim();
            long id = Long.parseLong(numPart);
            if (id < 0) {
                throw new IllegalArgumentException("Negative cursor id");
            }
            return id;
        } catch (Exception ex) {
            throw new ApiProblemException(ApiProblemDetails.of(
                    "https://example.com",
                    "Invalid Pagination Cursor",
                    400,
                    "Подаденият курсор за пагинация е невалиден или повреден.",
                    instance
            ));
        }
    }

    public static <T> CursorPage<T> paginate(
            List<T> source,
            ToLongFunction<T> idExtractor,
            String cursor,
            int limit,
            String instance
    ) {
        if (limit < 1 || limit > 100) {
            throw new ApiProblemException(ApiProblemDetails.of(
                    "https://example.com",
                    "Invalid Page Limit",
                    400,
                    "Параметърът 'limit' трябва да бъде между 1 и 100.",
                    instance
            ));
        }

        long afterId = decodeCursor(cursor, instance);
        List<T> filtered = source.stream()
                .sorted(Comparator.comparingLong(idExtractor))
                .filter(item -> idExtractor.applyAsLong(item) > afterId)
                .limit(limit + 1L)
                .toList();

        boolean hasMore = filtered.size() > limit;
        List<T> pageItems = hasMore ? filtered.subList(0, limit) : filtered;
        String nextCursor = (hasMore && !pageItems.isEmpty())
                ? encodeCursor(idExtractor.applyAsLong(pageItems.getLast()))
                : null;

        return new CursorPage<>(pageItems, nextCursor, hasMore);
    }
}

public final class TokenBucketRateLimiter {

    public record Decision(
            boolean allowed,
            int limit,
            int remaining,
            int retryAfterSeconds
    ) {}

    private record BucketState(double available, Instant lastUpdated) {}

    private final double capacity;
    private final double refillRatePerSec;
    private final Map<String, BucketState> buckets = new HashMap<>();
    private final ReentrantLock lock = new ReentrantLock();

    public TokenBucketRateLimiter(int capacity, double refillRatePerSec) {
        if (capacity <= 0 || refillRatePerSec <= 0) {
            throw new IllegalArgumentException("Капацитетът и скоростта трябва да са положителни.");
        }
        this.capacity = capacity;
        this.refillRatePerSec = refillRatePerSec;
    }

    public Decision consume(String clientKey, double tokens, Instant now) {
        Instant currentTime = now != null ? now : Instant.now();

        lock.lock();
        try {
            BucketState state = buckets.getOrDefault(clientKey, new BucketState(capacity, currentTime));
            double elapsedSec = Math.max(0.0, Duration.between(state.lastUpdated(), currentTime).toMillis() / 1000.0);
            double available = Math.min(capacity, state.available() + elapsedSec * refillRatePerSec);

            if (available >= tokens) {
                available -= tokens;
                buckets.put(clientKey, new BucketState(available, currentTime));
                return new Decision(true, (int) capacity, (int) Math.floor(available), 0);
            }

            double missing = tokens - available;
            int retryAfter = Math.max(1, (int) Math.ceil(missing / refillRatePerSec));
            buckets.put(clientKey, new BucketState(available, currentTime));
            return new Decision(false, (int) capacity, 0, retryAfter);
        } finally {
            lock.unlock();
        }
    }
}
```

---

## 4. Продукционна Интеграция със Spring Boot 3+ Web

Spring Boot 3+ поддържа нативно RFC 9457 чрез класа `org.springframework.http.ProblemDetail` и `@RestControllerAdvice`:

```java
// Примерен скелет за Spring Boot 3+ Web (spring-boot-starter-web & spring-boot-starter-validation)
package com.devlibrary.restapi.web;

import com.devlibrary.restapi.ApiProblemDetails;
import com.devlibrary.restapi.ApiProblemException;
import jakarta.servlet.http.HttpServletRequest;
import org.springframework.http.HttpStatusCode;
import org.springframework.http.MediaType;
import org.springframework.http.ProblemDetail;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.MethodArgumentNotValidException;
import org.springframework.web.bind.annotation.ExceptionHandler;
import org.springframework.web.bind.annotation.RestControllerAdvice;

import java.net.URI;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

@RestControllerAdvice
public class GlobalApiExceptionHandler {

    @ExceptionHandler(ApiProblemException.class)
    public ResponseEntity<ProblemDetail> handleApiProblem(ApiProblemException ex, HttpServletRequest request) {
        ApiProblemDetails p = ex.getProblem();
        ProblemDetail pd = ProblemDetail.forStatusAndDetail(HttpStatusCode.valueOf(p.status()), p.detail());
        pd.setType(URI.create(p.type()));
        pd.setTitle(p.title());
        pd.setInstance(URI.create(request.getRequestURI()));
        if (p.errors() != null) {
            pd.setProperty("errors", p.errors());
        }
        return ResponseEntity.status(p.status())
                .contentType(MediaType.APPLICATION_PROBLEM_JSON)
                .body(pd);
    }

    @ExceptionHandler(MethodArgumentNotValidException.class)
    public ResponseEntity<ProblemDetail> handleValidation(MethodArgumentNotValidException ex, HttpServletRequest request) {
        ProblemDetail pd = ProblemDetail.forStatusAndDetail(
                HttpStatusCode.valueOf(422),
                "Едно или повече входни полета не отговарят на правилата за валидация."
        );
        pd.setType(URI.create("https://example.com"));
        pd.setTitle("Input Validation Failed");
        pd.setInstance(URI.create(request.getRequestURI()));

        Map<String, List<String>> fieldErrors = new HashMap<>();
        ex.getBindingResult().getFieldErrors().forEach(err ->
                fieldErrors.put(err.getField(), List.of(err.getDefaultMessage() != null ? err.getDefaultMessage() : "Invalid value"))
        );
        pd.setProperty("errors", fieldErrors);

        return ResponseEntity.status(422)
                .contentType(MediaType.APPLICATION_PROBLEM_JSON)
                .body(pd);
    }
}
```

---

## 5. Unit Тестове (`JUnit 5`)

```java
package com.devlibrary.restapi;

import org.junit.jupiter.api.Test;

import java.time.Duration;
import java.time.Instant;
import java.util.List;

import static org.junit.jupiter.api.Assertions.*;

class RestApiPrimitivesTest {

    record OrderDto(long id, String sku) {}

    @Test
    void idempotencyStoreReplaysCompletedAndBlocksConflictsOrMismatches() {
        var store = new IdempotencyStore(Duration.ofMinutes(15));
        var t0 = Instant.parse("2026-01-01T10:00:00Z");
        String payload = "{\"customerId\":\"cust-1\",\"amount\":150.00}";

        // 1. Първа заявка -> null
        assertNull(store.beginOrReplay("idem-1", payload, "/api/v1/orders", t0));

        // 2. Конкурентна заявка преди complete -> 409 Conflict
        var conflictEx = assertThrows(ApiProblemException.class, () ->
                store.beginOrReplay("idem-1", payload, "/api/v1/orders", t0.plusSeconds(1)));
        assertEquals(409, conflictEx.getProblem().status());

        // 3. Завършване
        var expected = new IdempotencyStore.StoredHttpResponse(201, "{\"orderId\":\"ord-88\"}");
        store.complete("idem-1", expected, t0.plusSeconds(2));

        // 4. Повторен опит -> връща кеширания 201 отговор
        var replayed = store.beginOrReplay("idem-1", payload, "/api/v1/orders", t0.plusSeconds(5));
        assertEquals(expected, replayed);

        // 5. Същият ключ с променено тяло -> 422 Unprocessable Entity
        var mismatchEx = assertThrows(ApiProblemException.class, () ->
                store.beginOrReplay("idem-1", "{\"customerId\":\"cust-1\",\"amount\":999.00}", "/api/v1/orders", t0.plusSeconds(6)));
        assertEquals(422, mismatchEx.getProblem().status());
    }

    @Test
    void keysetPaginatorTraversesCollectionWithoutDrift() {
        var orders = List.of(
                new OrderDto(10L, "SKU-10"),
                new OrderDto(20L, "SKU-20"),
                new OrderDto(30L, "SKU-30"),
                new OrderDto(40L, "SKU-40"),
                new OrderDto(50L, "SKU-50")
        );

        var p1 = KeysetPaginator.paginate(orders, OrderDto::id, null, 2, "/api/v1/orders");
        assertEquals(List.of(10L, 20L), p1.items().stream().map(OrderDto::id).toList());
        assertTrue(p1.hasMore());
        assertNotNull(p1.nextCursor());

        var p2 = KeysetPaginator.paginate(orders, OrderDto::id, p1.nextCursor(), 2, "/api/v1/orders");
        assertEquals(List.of(30L, 40L), p2.items().stream().map(OrderDto::id).toList());
        assertTrue(p2.hasMore());

        var p3 = KeysetPaginator.paginate(orders, OrderDto::id, p2.nextCursor(), 2, "/api/v1/orders");
        assertEquals(List.of(50L), p3.items().stream().map(OrderDto::id).toList());
        assertFalse(p3.hasMore());
        assertNull(p3.nextCursor());
    }

    @Test
    void tokenBucketRateLimiterEnforcesBurstAndRefills() {
        var limiter = new TokenBucketRateLimiter(2, 0.5);
        var t0 = Instant.parse("2026-01-01T12:00:00Z");

        var d1 = limiter.consume("client-a", 1.0, t0);
        var d2 = limiter.consume("client-a", 1.0, t0);
        var d3 = limiter.consume("client-a", 1.0, t0);

        assertTrue(d1.allowed());
        assertEquals(1, d1.remaining());
        assertTrue(d2.allowed());
        assertEquals(0, d2.remaining());
        assertFalse(d3.allowed());
        assertEquals(2, d3.retryAfterSeconds());

        var d4 = limiter.consume("client-a", 1.0, t0.plusSeconds(2));
        assertTrue(d4.allowed());
        assertEquals(0, d4.remaining());
    }
}
```

---

[⬅️ Предишна](01-03-RESTful-API-Design-And-Production-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-05-RESTful-API-Design-And-Production-PHP-Laravel.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
