[⬅️ Предишна](08-03-Rate-Limiting-And-Load-Shedding-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-00-Consensus-And-Distributed-Coordination.md)

---

# ☕ 08-04. Rate Limiting & Load Shedding — Java 21+

**Резюме:** Продукционна имплементация на шаблоните за контрол на трафика и самозащита на сървъри в **Java 21+**. Покрива потокобезопасен **Token Bucket Rate Limiter** с `java.time.Clock` и изчисляване на `Duration retryAfter`, **Sliding Window Counter** с $O(1)$ памет срещу Boundary Burst ефекта, **Priority-Based Adaptive Load Shedder (AIMD + Concurrency Limit)** за защита на JVM нишките (вкл. Virtual Threads) при претоварване, продукционни Java инструменти (**Bucket4j**, **Resilience4j**, **Netflix Concurrency Limits**) и изолирани **JUnit 5** тестове.

---

## 1. Token Bucket Rate Limiter (с Burst и `retryAfter`)

Позволява кратки пикове до `capacity`, докато дългосрочната скорост е ограничена до `refillRatePerSecond`. Използва `Clock` за детерминистично тестване:

```java
package com.devlibrary.trafficcontrol;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.Objects;
import java.util.concurrent.ConcurrentHashMap;

public final class TokenBucketLimiter {

    public record RateLimitDecision(boolean allowed, double remaining, Duration retryAfter) {}

    private record BucketState(double tokens, Instant lastRefill) {}

    private final double capacity;
    private final double refillRatePerSecond;
    private final Clock clock;
    private final ConcurrentHashMap<String, BucketState> buckets = new ConcurrentHashMap<>();
    private final Object syncLock = new Object();

    public TokenBucketLimiter(double capacity, double refillRatePerSecond, Clock clock) {
        if (capacity <= 0 || refillRatePerSecond <= 0) {
            throw new IllegalArgumentException("capacity и refillRatePerSecond трябва да са > 0.");
        }
        this.capacity = capacity;
        this.refillRatePerSecond = refillRatePerSecond;
        this.clock = Objects.requireNonNull(clock);
    }

    public TokenBucketLimiter(double capacity, double refillRatePerSecond) {
        this(capacity, refillRatePerSecond, Clock.systemUTC());
    }

    public RateLimitDecision allow(String key, double cost) {
        if (cost <= 0) {
            throw new IllegalArgumentException("cost трябва да е > 0.");
        }

        synchronized (syncLock) {
            Instant now = clock.instant();
            BucketState state = buckets.computeIfAbsent(key, _ -> new BucketState(capacity, now));

            double elapsedSeconds = Math.max(0.0, Duration.between(state.lastRefill(), now).toNanos() / 1_000_000_000.0);
            double tokens = Math.min(capacity, state.tokens() + elapsedSeconds * refillRatePerSecond);

            if (tokens >= cost) {
                tokens -= cost;
                buckets.put(key, new BucketState(tokens, now));
                return new RateLimitDecision(true, tokens, Duration.ZERO);
            }

            buckets.put(key, new BucketState(tokens, now));
            double deficit = cost - tokens;
            long retryMillis = (long) Math.ceil((deficit / refillRatePerSecond) * 1000.0);
            return new RateLimitDecision(false, tokens, Duration.ofMillis(retryMillis));
        }
    }

    public RateLimitDecision allow(String key) {
        return allow(key, 1.0);
    }
}
```

---

## 2. Sliding Window Counter ($O(1)$ Памет)

Избягва двойния пик на границата между два фиксирани прозореца (**Boundary Burst**), като комбинира брояча на предишния и текущия прозорец спрямо изминалото време:

```java
package com.devlibrary.trafficcontrol;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.Objects;
import java.util.concurrent.ConcurrentHashMap;

public final class SlidingWindowCounterLimiter {

    private record WindowState(long currentWindowId, int currentCount, long prevWindowId, int prevCount) {}

    private final int limit;
    private final Duration window;
    private final Clock clock;
    private final ConcurrentHashMap<String, WindowState> state = new ConcurrentHashMap<>();
    private final Object syncLock = new Object();

    public SlidingWindowCounterLimiter(int limit, Duration window, Clock clock) {
        if (limit <= 0 || window == null || window.isNegative() || window.isZero()) {
            throw new IllegalArgumentException("limit и window трябва да са > 0.");
        }
        this.limit = limit;
        this.window = window;
        this.clock = Objects.requireNonNull(clock);
    }

    public SlidingWindowCounterLimiter(int limit, Duration window) {
        this(limit, window, Clock.systemUTC());
    }

    public TokenBucketLimiter.RateLimitDecision allow(String key) {
        synchronized (syncLock) {
            Instant now = clock.instant();
            long windowMillis = window.toMillis();
            long nowMillis = now.toEpochMilli();

            long windowId = nowMillis / windowMillis;
            long elapsedMillis = nowMillis % windowMillis;
            double prevWeight = 1.0 - ((double) elapsedMillis / windowMillis);

            WindowState current = state.computeIfAbsent(
                    key, _ -> new WindowState(windowId, 0, windowId - 1, 0));

            long currId = current.currentWindowId();
            int currCount = current.currentCount();
            int prevCount = current.prevCount();

            if (currId != windowId) {
                prevCount = (currId == windowId - 1) ? currCount : 0;
                currId = windowId;
                currCount = 0;
            }

            double estimated = (prevCount * prevWeight) + currCount;
            if (estimated + 1.0 <= limit) {
                currCount++;
                state.put(key, new WindowState(currId, currCount, windowId - 1, prevCount));
                double remaining = Math.max(0.0, limit - (estimated + 1.0));
                return new TokenBucketLimiter.RateLimitDecision(true, remaining, Duration.ZERO);
            }

            state.put(key, new WindowState(currId, currCount, windowId - 1, prevCount));
            long retryMillis = Math.max(1L, windowMillis - elapsedMillis);
            return new TokenBucketLimiter.RateLimitDecision(false, 0.0, Duration.ofMillis(retryMillis));
        }
    }
}
```

---

## 3. Priority-Based Adaptive Load Shedder (Concurrency + AIMD)

Защитава Java услугата (включително при използване на Java 21 **Virtual Threads**, където неограничената паралелност може да изчерпи връзките към БД) чрез **AIMD Concurrency Limiting** и **Priority Shedding** (`CRITICAL`, `NORMAL`, `LOW`):

```java
package com.devlibrary.trafficcontrol;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.Objects;
import java.util.concurrent.Callable;

public final class AdaptiveLoadShedder {

    public enum RequestPriority {
        CRITICAL(1), // Плащания, автентикация
        NORMAL(2),   // Стандартен потребителски трафик
        LOW(3);      // Аналитика, фонови синхронизации

        private final int rank;

        RequestPriority(int rank) {
            this.rank = rank;
        }

        public int rank() {
            return rank;
        }
    }

    public static final class LoadSheddingException extends RuntimeException {
        public LoadSheddingException(String message) {
            super(message);
        }
    }

    private double limit;
    private final double minLimit;
    private final double maxLimit;
    private final Duration targetLatency;
    private final Clock clock;
    private final Object syncLock = new Object();
    private int inFlight = 0;

    public AdaptiveLoadShedder(
            int initialLimit,
            int minLimit,
            int maxLimit,
            Duration targetLatency,
            Clock clock) {
        this.limit = initialLimit;
        this.minLimit = minLimit;
        this.maxLimit = maxLimit;
        this.targetLatency = Objects.requireNonNull(targetLatency);
        this.clock = Objects.requireNonNull(clock);
    }

    public AdaptiveLoadShedder() {
        this(20, 4, 200, Duration.ofMillis(150), Clock.systemUTC());
    }

    public int getCurrentLimit() {
        synchronized (syncLock) {
            return (int) limit;
        }
    }

    public int getInFlight() {
        synchronized (syncLock) {
            return inFlight;
        }
    }

    public <T> T execute(Callable<T> action, RequestPriority priority) throws Exception {
        synchronized (syncLock) {
            int currentCap = (int) limit;
            if (inFlight >= currentCap) {
                throw new LoadSheddingException(
                        "Сървърът е претоварен (inFlight=" + inFlight + ", limit=" + currentCap + ").");
            }

            double utilization = (double) inFlight / Math.max(1, currentCap);
            if (priority == RequestPriority.LOW && utilization >= 0.70) {
                throw new LoadSheddingException("Отхвърлена LOW заявка при високо натоварване.");
            }
            if (priority == RequestPriority.NORMAL && utilization >= 0.90) {
                throw new LoadSheddingException("Отхвърлена NORMAL заявка при критично натоварване.");
            }

            inFlight++;
        }

        Instant start = clock.instant();
        boolean failed = false;
        try {
            return action.call();
        } catch (Throwable ex) {
            failed = true;
            throw ex;
        } finally {
            Duration elapsed = Duration.between(start, clock.instant());
            synchronized (syncLock) {
                inFlight--;
                if (failed || elapsed.compareTo(targetLatency) > 0) {
                    // Multiplicative Decrease
                    limit = Math.max(minLimit, limit * 0.75);
                } else {
                    // Additive Increase
                    limit = Math.min(maxLimit, limit + 1.0);
                }
            }
        }
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **Bucket4j:** Най-популярната Java библиотека базирана на алгоритъма **Token Bucket** с поддръжка на локални и разпределени бекенди (**Redis** чрез Lettuce/Redisson, **Hazelcast**, **Apache Ignite**, **PostgreSQL**) и готови интеграции със **Spring Boot / Spring Cloud Gateway**.
* **Resilience4j (`RateLimiter` & `Bulkhead`):** Лека библиотека за отказоустойчивост в Java, която комбинира Rate Limiting с `SemaphoreBulkhead` / `ThreadPoolBulkhead` (изолация на ресурси и Load Shedding).
* **Netflix Concurrency Limits:** Оригиналната Java библиотека за **Adaptive Concurrency Control** (алгоритми **AIMD**, **Vegas**, **Gradient**), която динамично изчислява максималния брой паралелни заявки въз основа на измерваната латентност.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package com.devlibrary.trafficcontrol;

import static org.junit.jupiter.api.Assertions.*;

import com.devlibrary.trafficcontrol.AdaptiveLoadShedder.LoadSheddingException;
import com.devlibrary.trafficcontrol.AdaptiveLoadShedder.RequestPriority;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneId;
import java.time.ZoneOffset;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.Executors;
import java.util.concurrent.TimeUnit;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

final class RateLimitingAndLoadSheddingTest {

    private static final class MutableClock extends Clock {
        private Instant current;

        MutableClock(Instant start) {
            this.current = start;
        }

        void advance(Duration duration) {
            this.current = this.current.plus(duration);
        }

        @Override
        public ZoneId getZone() {
            return ZoneOffset.UTC;
        }

        @Override
        public Clock withZone(ZoneId zone) {
            return this;
        }

        @Override
        public Instant instant() {
            return current;
        }
    }

    @Test
    void tokenBucketAllowsBurstAndCalculatesRetryAfter() {
        var clock = new MutableClock(Instant.parse("2026-01-01T12:00:00Z"));
        var limiter = new TokenBucketLimiter(5.0, 2.0, clock);

        // 1. Изразходваме целия burst от 5 жетона
        for (int i = 0; i < 5; i++) {
            assertTrue(limiter.allow("client:42").allowed());
        }

        // 2. 6-тата заявка е отхвърлена; при 2 жетона/сек чакаме 500ms за 1 жетон
        var denied = limiter.allow("client:42");
        assertFalse(denied.allowed());
        assertEquals(Duration.ofMillis(500), denied.retryAfter());

        // 3. След 1 секунда се възстановяват 2 жетона
        clock.advance(Duration.ofSeconds(1));
        assertTrue(limiter.allow("client:42").allowed());
        assertTrue(limiter.allow("client:42").allowed());
        assertFalse(limiter.allow("client:42").allowed());
    }

    @Test
    void slidingWindowPreventsBoundaryBurst() {
        var clock = new MutableClock(Instant.parse("2026-01-01T12:00:00Z"));
        var limiter = new SlidingWindowCounterLimiter(10, Duration.ofSeconds(10), clock);

        // Изпращаме 10 заявки в края на първия прозорец (t = 9s)
        clock.advance(Duration.ofSeconds(9));
        for (int i = 0; i < 10; i++) {
            assertTrue(limiter.allow("ip:1.2.3.4").allowed());
        }

        // Преминаваме в следващия прозорец (t = 11s -> 90% тегло от стария прозорец)
        // Оценен брой = 10 * 0.9 + 0 = 9.0 -> позволена е само 1 нова заявка вместо 10!
        clock.advance(Duration.ofSeconds(2));
        assertTrue(limiter.allow("ip:1.2.3.4").allowed());
        assertFalse(limiter.allow("ip:1.2.3.4").allowed());
    }

    @Test
    void adaptiveLoadShedderPrioritizesCriticalAndAdaptsAimd() throws Exception {
        var clock = new MutableClock(Instant.parse("2026-01-01T12:00:00Z"));
        var shedder = new AdaptiveLoadShedder(10, 4, 50, Duration.ofMillis(100), clock);

        var enteredLatch = new CountDownLatch(7);
        var releaseLatch = new CountDownLatch(1);

        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            var workers = IntStream.range(0, 7)
                    .mapToObj(i -> CompletableFuture.runAsync(() -> {
                        try {
                            shedder.execute(() -> {
                                enteredLatch.countDown();
                                releaseLatch.await(5, TimeUnit.SECONDS);
                                return true;
                            }, RequestPriority.CRITICAL);
                        } catch (Exception e) {
                            throw new RuntimeException(e);
                        }
                    }, executor))
                    .toList();

            assertTrue(enteredLatch.await(5, TimeUnit.SECONDS));

            // При 70% натоварване LOW се отхвърля, но NORMAL минава
            assertThrows(LoadSheddingException.class, () ->
                    shedder.execute(() -> 1, RequestPriority.LOW));

            int ok = shedder.execute(() -> 42, RequestPriority.NORMAL);
            assertEquals(42, ok);

            // Симулираме висока латентност (500ms > 100ms) -> AIMD намалява лимита (10 * 0.75 = 7)
            clock.advance(Duration.ofMillis(500));
            releaseLatch.countDown();
            workers.forEach(CompletableFuture::join);

            assertTrue(shedder.getCurrentLimit() < 10);
        }
    }
}
```

---

[⬅️ Предишна](08-03-Rate-Limiting-And-Load-Shedding-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-00-Consensus-And-Distributed-Coordination.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
