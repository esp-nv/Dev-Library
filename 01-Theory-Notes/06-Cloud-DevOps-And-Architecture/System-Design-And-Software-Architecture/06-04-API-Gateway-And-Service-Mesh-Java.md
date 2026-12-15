[⬅️ Предишна](06-03-API-Gateway-And-Service-Mesh-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-00-Distributed-Caching-And-Consistency.md)

---

# ☕ 06-04. API Gateway, BFF & Service Mesh — Java (21+)

**Резюме:** Продукционна имплементация на шаблоните **API Gateway, BFF & Service Mesh** в **Java 21+**. Покрива потокобезопасен **Token Bucket Rate Limiter** с `java.time.Clock`, **API Gateway Router & Header Sanitizer** (HMAC-SHA256 верификация с `MessageDigest.isEqual` и защита от spoofing на `X-User-*` хедъри), паралелен **Mobile BFF Response Aggregator** с **Java 21 Virtual Threads** (`Executors.newVirtualThreadPerTaskExecutor()`), продукционни Java инструменти (**Spring Cloud Gateway**, **Bucket4j**, **Istio / Envoy**) и изолирани **JUnit 5** тестове.

---

## 1. Token Bucket Rate Limiter (Ограничаване на трафика)

Потокобезопасна имплементация на **Token Bucket**, използваща `java.time.Clock` за детерминистично тестване на времето. Позволява кратки пикове (**Bursts**) до размера на кофата (`capacity`) и попълва жетони с константна скорост в секунда:

```java
package com.devlibrary.gateway;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.concurrent.ConcurrentHashMap;

public final class TokenBucketRateLimiter {

    private static final class BucketState {
        double tokens;
        Instant lastRefill;

        BucketState(double tokens, Instant lastRefill) {
            this.tokens = tokens;
            this.lastRefill = lastRefill;
        }
    }

    private final double capacity;
    private final double refillRatePerSec;
    private final Clock clock;
    private final ConcurrentHashMap<String, BucketState> buckets = new ConcurrentHashMap<>();

    public TokenBucketRateLimiter(int capacity, double refillRatePerSec, Clock clock) {
        if (capacity <= 0 || refillRatePerSec <= 0) {
            throw new IllegalArgumentException("capacity и refillRatePerSec трябва да са > 0.");
        }
        this.capacity = capacity;
        this.refillRatePerSec = refillRatePerSec;
        this.clock = clock;
    }

    public boolean allowRequest(String clientKey, double tokensCost) {
        Instant now = Instant.now(clock);
        BucketState bucket = buckets.computeIfAbsent(clientKey, k -> new BucketState(capacity, now));

        synchronized (bucket) {
            double elapsedSec = Math.max(0.0, Duration.between(bucket.lastRefill, now).toNanos() / 1_000_000_000.0);
            bucket.tokens = Math.min(capacity, bucket.tokens + elapsedSec * refillRatePerSec);
            bucket.lastRefill = now;

            if (bucket.tokens >= tokensCost) {
                bucket.tokens -= tokensCost;
                return true;
            }
            return false;
        }
    }

    public boolean allowRequest(String clientKey) {
        return allowRequest(clientKey, 1.0);
    }
}
```

---

## 2. API Gateway Router & Auth Header Propagation

Маршрутизира входящите заявки по най-дългия съвпадащ префикс, проверява `Bearer` токена чрез `MessageDigest.isEqual` (защита срещу timing атаки), премахва недоверените клиентски `X-User-*` хедъри и инжектира проверени вътрешни хедъри към upstream услугата:

```java
package com.devlibrary.gateway;

import javax.crypto.Mac;
import javax.crypto.spec.SecretKeySpec;
import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.MessageDigest;
import java.util.Arrays;
import java.util.Comparator;
import java.util.HexFormat;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

public record GatewayRequest(String method, String path, Map<String, String> headers) {}

public record RoutedUpstreamRequest(
        String upstreamService,
        String targetPath,
        Map<String, String> headers
) {}

public record AuthenticatedUser(String userId, List<String> roles) {}

public final class UnauthorizedGatewayException extends RuntimeException {
    public UnauthorizedGatewayException(String message) {
        super(message);
    }
}

public final class RouteNotFoundException extends RuntimeException {
    public RouteNotFoundException(String message) {
        super(message);
    }
}

@FunctionalInterface
public interface TokenVerifier {
    AuthenticatedUser verify(String token);
}

public final class ApiGatewayRouter {

    private final List<Map.Entry<String, String>> orderedRoutes;
    private final TokenVerifier tokenVerifier;

    public ApiGatewayRouter(Map<String, String> routes, TokenVerifier tokenVerifier) {
        this.orderedRoutes = routes.entrySet().stream()
                .sorted(Comparator.<Map.Entry<String, String>>comparingInt(e -> e.getKey().length()).reversed())
                .toList();
        this.tokenVerifier = tokenVerifier;
    }

    public RoutedUpstreamRequest route(GatewayRequest request) {
        String authHeader = request.headers().entrySet().stream()
                .filter(e -> e.getKey().equalsIgnoreCase("Authorization"))
                .map(Map.Entry::getValue)
                .findFirst()
                .orElse("");

        if (!authHeader.startsWith("Bearer ")) {
            throw new UnauthorizedGatewayException("Липсва валиден Bearer токен.");
        }

        String rawToken = authHeader.substring("Bearer ".length()).trim();
        AuthenticatedUser user = tokenVerifier.verify(rawToken);

        for (var entry : orderedRoutes) {
            String prefix = entry.getKey();
            String upstreamService = entry.getValue();

            if (request.path().equals(prefix) || request.path().startsWith(prefix + "/")) {
                String strippedPath = request.path().substring(prefix.length());
                if (strippedPath.isEmpty()) {
                    strippedPath = "/";
                }

                // Изчистваме недоверени външни X-User-* хедъри и оригиналния Authorization
                Map<String, String> cleanHeaders = new LinkedHashMap<>();
                for (var h : request.headers().entrySet()) {
                    String lowerKey = h.getKey().toLowerCase();
                    if (!lowerKey.startsWith("x-user-") && !lowerKey.equals("authorization")) {
                        cleanHeaders.put(h.getKey(), h.getValue());
                    }
                }

                cleanHeaders.put("X-User-Id", user.userId());
                cleanHeaders.put("X-User-Roles", String.join(",", user.roles()));

                return new RoutedUpstreamRequest(upstreamService, strippedPath, Map.copyOf(cleanHeaders));
            }
        }

        throw new RouteNotFoundException("Няма конфигуриран маршрут за " + request.path());
    }

    public static String signDemoToken(String userId, List<String> roles, byte[] secret) {
        String payload = userId + ":" + String.join(",", roles);
        String sig = hmacSha256Hex(payload, secret);
        return payload + "." + sig;
    }

    public static AuthenticatedUser verifyDemoToken(String token, byte[] secret) {
        int dotIndex = token.lastIndexOf('.');
        if (dotIndex <= 0) {
            throw new UnauthorizedGatewayException("Невалиден формат на токена.");
        }

        String payload = token.substring(0, dotIndex);
        byte[] providedSig = token.substring(dotIndex + 1).getBytes(StandardCharsets.UTF_8);
        byte[] expectedSig = hmacSha256Hex(payload, secret).getBytes(StandardCharsets.UTF_8);

        if (!MessageDigest.isEqual(providedSig, expectedSig)) {
            throw new UnauthorizedGatewayException("Невалиден криптографски подпис.");
        }

        String[] parts = payload.split(":", 2);
        List<String> roles = parts.length > 1 && !parts[1].isEmpty()
                ? Arrays.asList(parts[1].split(","))
                : List.of();
        return new AuthenticatedUser(parts[0], roles);
    }

    private static String hmacSha256Hex(String data, byte[] secret) {
        try {
            Mac mac = Mac.getInstance("HmacSHA256");
            mac.init(new SecretKeySpec(secret, "HmacSHA256"));
            byte[] rawHmac = mac.doFinal(data.getBytes(StandardCharsets.UTF_8));
            return HexFormat.of().formatHex(rawHmac);
        } catch (GeneralSecurityException e) {
            throw new IllegalStateException("Грешка при HMAC-SHA256 подписване", e);
        }
    }
}
```

---

## 3. Backend for Frontend (BFF) — Паралелен Агрегатор с Virtual Threads

Използва **Java 21 Virtual Threads** (`Executors.newVirtualThreadPerTaskExecutor()`), за да изпълни паралелно три блокиращи/мрежови извиквания към вътрешни микроуслуги и да агрегира резултата в компактен DTO модел:

```java
package com.devlibrary.gateway;

import java.util.List;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;
import java.util.function.Function;

public record UserProfileDto(String id, String displayName) {}
public record OrderSummaryDto(String orderId, String status) {}
public record LoyaltyDto(int points) {}

public record MobileDashboardView(
        String userName,
        int activeOrdersCount,
        int loyaltyPoints
) {}

public final class MobileBffAggregator {

    private final Function<String, UserProfileDto> fetchProfile;
    private final Function<String, List<OrderSummaryDto>> fetchOrders;
    private final Function<String, LoyaltyDto> fetchLoyalty;

    public MobileBffAggregator(
            Function<String, UserProfileDto> fetchProfile,
            Function<String, List<OrderSummaryDto>> fetchOrders,
            Function<String, LoyaltyDto> fetchLoyalty) {
        this.fetchProfile = fetchProfile;
        this.fetchOrders = fetchOrders;
        this.fetchLoyalty = fetchLoyalty;
    }

    public MobileDashboardView getDashboard(String userId) throws Exception {
        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            Future<UserProfileDto> profileFuture = executor.submit(() -> fetchProfile.apply(userId));
            Future<List<OrderSummaryDto>> ordersFuture = executor.submit(() -> fetchOrders.apply(userId));
            Future<LoyaltyDto> loyaltyFuture = executor.submit(() -> fetchLoyalty.apply(userId));

            UserProfileDto profile = profileFuture.get();
            List<OrderSummaryDto> orders = ordersFuture.get();
            LoyaltyDto loyalty = loyaltyFuture.get();

            int activeOrdersCount = (int) orders.stream()
                    .filter(o -> !"DELIVERED".equalsIgnoreCase(o.status()))
                    .count();

            return new MobileDashboardView(
                    profile.displayName(),
                    activeOrdersCount,
                    loyalty.points()
            );
        } catch (ExecutionException e) {
            if (e.getCause() instanceof Exception ex) {
                throw ex;
            }
            throw e;
        }
    }
}
```
## 4. Продукционни Инструменти & Service Mesh в Java 21+

* **Spring Cloud Gateway (Server MVC / WebFlux):** Стандартният API Gateway в Spring екосистемата с поддръжка на `Virtual Threads` (в Spring Boot 3.2+), динамични маршрути, JWT валидация (Spring Security OAuth2 Resource Server) и Rate Limiting с Redis.
* **Bucket4j:** Водещата Java библиотека за Token Bucket Rate Limiting с поддръжка на разпределени хранилища (Redis, Hazelcast, PostgreSQL).
* **Service Mesh (Istio / Linkerd) с Java:**
  * При работа зад Envoy Sidecar делегирайте mTLS сертификатите и мрежовите Retry политики на Service Mesh слоя, за да избегнете двойно преизпращане (Resilience4j Retry + Envoy Retry).
  * Използвайте **Micrometer Tracing** (с OpenTelemetry bridge), за да гарантирате автоматичното прехвърляне на W3C `traceparent` хедъри през Virtual Threads и `RestClient` / `WebClient` заявките.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package com.devlibrary.gateway;

import org.junit.jupiter.api.Test;

import java.nio.charset.StandardCharsets;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneId;
import java.time.ZoneOffset;
import java.util.List;
import java.util.Map;

import static org.junit.jupiter.api.Assertions.*;

class GatewayAndBffTest {

    static final class MutableClock extends Clock {
        private Instant current;

        MutableClock(Instant initial) {
            this.current = initial;
        }

        void advance(Duration duration) {
            this.current = this.current.plus(duration);
        }

        @Override
        public ZoneId getZone() { return ZoneOffset.UTC; }

        @Override
        public Clock withZone(ZoneId zone) { return this; }

        @Override
        public Instant instant() { return current; }
    }

    @Test
    void tokenBucketAllowsBurstAndRefillsOverTime() {
        MutableClock clock = new MutableClock(Instant.parse("2026-01-01T10:00:00Z"));
        TokenBucketRateLimiter limiter = new TokenBucketRateLimiter(3, 1.0, clock);

        assertTrue(limiter.allowRequest("client-1"));
        assertTrue(limiter.allowRequest("client-1"));
        assertTrue(limiter.allowRequest("client-1"));
        assertFalse(limiter.allowRequest("client-1"));

        clock.advance(Duration.ofSeconds(2));
        assertTrue(limiter.allowRequest("client-1"));
        assertTrue(limiter.allowRequest("client-1"));
        assertFalse(limiter.allowRequest("client-1"));
    }

    @Test
    void apiGatewayRouterStripsSpoofedHeadersAndRoutesUpstream() {
        byte[] secret = "super-secret-signing-key".getBytes(StandardCharsets.UTF_8);
        String token = ApiGatewayRouter.signDemoToken("usr-42", List.of("CUSTOMER", "VIP"), secret);

        ApiGatewayRouter router = new ApiGatewayRouter(
                Map.of("/api/orders", "http://orders-service:8080"),
                t -> ApiGatewayRouter.verifyDemoToken(t, secret)
        );

        GatewayRequest incoming = new GatewayRequest(
                "GET",
                "/api/orders/123",
                Map.of(
                        "Authorization", "Bearer " + token,
                        "X-User-Id", "attacker-admin-spoof",
                        "Accept", "application/json"
                )
        );

        RoutedUpstreamRequest routed = router.route(incoming);

        assertEquals("http://orders-service:8080", routed.upstreamService());
        assertEquals("/123", routed.targetPath());
        assertEquals("usr-42", routed.headers().get("X-User-Id"));
        assertEquals("CUSTOMER,VIP", routed.headers().get("X-User-Roles"));
        assertFalse(routed.headers().containsKey("Authorization"));
    }

    @Test
    void mobileBffAggregatorAggregatesMicroservicesConcurrently() throws Exception {
        MobileBffAggregator bff = new MobileBffAggregator(
                uid -> new UserProfileDto(uid, "Elena"),
                uid -> List.of(
                        new OrderSummaryDto("O1", "SHIPPED"),
                        new OrderSummaryDto("O2", "DELIVERED")
                ),
                uid -> new LoyaltyDto(450)
        );

        MobileDashboardView dashboard = bff.getDashboard("usr-42");

        assertEquals("Elena", dashboard.userName());
        assertEquals(1, dashboard.activeOrdersCount());
        assertEquals(450, dashboard.loyaltyPoints());
    }
}
```

---

[⬅️ Предишна](06-03-API-Gateway-And-Service-Mesh-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-00-Distributed-Caching-And-Consistency.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
