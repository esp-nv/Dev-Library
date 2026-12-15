[⬅️ Предишна](07-03-Distributed-Caching-And-Consistency-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-00-Rate-Limiting-And-Load-Shedding.md)

---

# ☕ 07-04. Distributed Caching & Consistency — Java 21+

**Резюме:** Продукционна имплементация на шаблоните за разпределено кеширане и съгласуваност в **Java 21+**. Покрива потокобезопасен **Cache-Aside с TTL Jitter** (защита от Cache Avalanche) и **Negative Caching** (защита от Cache Penetration) с `java.time.Clock`, асинхронен **Singleflight / Request Coalescing** (защита от Cache Stampede чрез `ConcurrentHashMap<String, CompletableFuture<T>>`), **Consistent Hashing Ring с Virtual Nodes** чрез `TreeMap<Long, String>`, продукционни Java инструменти (**Caffeine**, **Redisson**, **Lettuce**) и изолирани **JUnit 5** тестове.

---

## 1. Cache-Aside с TTL Jitter & Negative Caching

За да предотвратим **Cache Avalanche** (едновременно изтичане на хиляди ключове) и **Cache Penetration** (заявки за несъществуващи ID-та, които удрят директно БД), добавяме случаен **TTL Jitter** и специален маркер `NULL_SENTINEL` с кратък TTL:

```java
package com.devlibrary.caching;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.Objects;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ThreadLocalRandom;
import java.util.function.DoubleSupplier;
import java.util.function.Function;

public final class ResilientCacheAside<T> {
    private static final Object NULL_SENTINEL = new Object();

    private record CacheEntry(Object value, Instant expiresAt) {}

    private final Duration baseTtl;
    private final Duration jitterMax;
    private final Duration nullTtl;
    private final Clock clock;
    private final DoubleSupplier randomDouble;
    private final ConcurrentHashMap<String, CacheEntry> store = new ConcurrentHashMap<>();

    public ResilientCacheAside(
            Duration baseTtl,
            Duration jitterMax,
            Duration nullTtl,
            Clock clock,
            DoubleSupplier randomDouble) {
        this.baseTtl = Objects.requireNonNull(baseTtl);
        this.jitterMax = Objects.requireNonNull(jitterMax);
        this.nullTtl = Objects.requireNonNull(nullTtl);
        this.clock = Objects.requireNonNull(clock);
        this.randomDouble = Objects.requireNonNull(randomDouble);
    }

    public ResilientCacheAside() {
        this(
                Duration.ofSeconds(60),
                Duration.ofSeconds(10),
                Duration.ofSeconds(15),
                Clock.systemUTC(),
                () -> ThreadLocalRandom.current().nextDouble());
    }

    @SuppressWarnings("unchecked")
    public T getOrLoad(String key, Function<String, T> loader) {
        Instant now = clock.instant();
        CacheEntry entry = store.get(key);

        if (entry != null && entry.expiresAt().isAfter(now)) {
            return entry.value() == NULL_SENTINEL ? null : (T) entry.value();
        }

        // Cache Miss или изтекъл TTL -> зареждаме от БД
        T loaded = loader.apply(key);
        if (loaded == null) {
            // Negative Caching: предпазва БД от повторни заявки за липсващ ключ
            store.put(key, new CacheEntry(NULL_SENTINEL, now.plus(nullTtl)));
            return null;
        }

        long jitterMillis = (long) (randomDouble.getAsDouble() * jitterMax.toMillis());
        Duration effectiveTtl = baseTtl.plusMillis(jitterMillis);
        store.put(key, new CacheEntry(loaded, now.plus(effectiveTtl)));
        return loaded;
    }

    public void invalidate(String key) {
        store.remove(key);
    }
}
```

---

## 2. Singleflight / Request Coalescing (Защита от Cache Stampede)

Използва `ConcurrentHashMap<String, CompletableFuture<T>>`, за да гарантира, че при 500 паралелни нишки / Virtual Threads, търсещи един и същ горещ ключ, операцията `loader` се изпълнява **само веднъж**, а всички останали споделят същия `CompletableFuture<T>`:

```java
package com.devlibrary.caching;

import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ConcurrentHashMap;
import java.util.function.Supplier;

public final class AsyncSingleflight<T> {
    private final ConcurrentHashMap<String, CompletableFuture<T>> inFlight = new ConcurrentHashMap<>();

    public CompletableFuture<T> execute(String key, Supplier<CompletableFuture<T>> loader) {
        CompletableFuture<T> existing = inFlight.get(key);
        if (existing != null) {
            return existing;
        }

        CompletableFuture<T> promise = new CompletableFuture<>();
        CompletableFuture<T> raced = inFlight.putIfAbsent(key, promise);
        if (raced != null) {
            return raced;
        }

        try {
            loader.get().whenComplete((result, error) -> {
                try {
                    if (error != null) {
                        promise.completeExceptionally(error);
                    } else {
                        promise.complete(result);
                    }
                } finally {
                    inFlight.remove(key, promise);
                }
            });
        } catch (Throwable ex) {
            inFlight.remove(key, promise);
            promise.completeExceptionally(ex);
        }

        return promise;
    }
}
```

---

## 3. Consistent Hashing Ring с Virtual Nodes (`TreeMap`)

В Java `TreeMap<Long, String>` предоставя вграден метод `ceilingEntry(keyHash)` за $O(\log(V \cdot N))$ търсене по часовниковата стрелка върху 32-битов логически пръстен:

```java
package com.devlibrary.caching;

import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.Map;
import java.util.NoSuchElementException;
import java.util.TreeMap;
import java.util.concurrent.locks.ReadWriteLock;
import java.util.concurrent.locks.ReentrantReadWriteLock;

public final class ConsistentHashRing {
    private final int virtualNodes;
    private final TreeMap<Long, String> ring = new TreeMap<>();
    private final ReadWriteLock lock = new ReentrantReadWriteLock();

    public ConsistentHashRing(int virtualNodes) {
        if (virtualNodes <= 0) {
            throw new IllegalArgumentException("virtualNodes трябва да е > 0.");
        }
        this.virtualNodes = virtualNodes;
    }

    private static long computeHash(String value) {
        try {
            MessageDigest md = MessageDigest.getInstance("MD5");
            byte digest = md.digest(value.getBytes(StandardCharsets.UTF_8));
            return Integer.toUnsignedLong(ByteBuffer.wrap(digest).getInt());
        } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException("MD5 алгоритъмът не е наличен.", e);
        }
    }

    public void addNode(String node) {
        lock.writeLock().lock();
        try {
            for (int i = 0; i < virtualNodes; i++) {
                long hash = computeHash(node + "#vn" + i);
                ring.putIfAbsent(hash, node);
            }
        } finally {
            lock.writeLock().unlock();
        }
    }

    public void removeNode(String node) {
        lock.writeLock().lock();
        try {
            ring.entrySet().removeIf(entry -> entry.getValue().equals(node));
        } finally {
            lock.writeLock().unlock();
        }
    }

    public String getNode(String key) {
        lock.readLock().lock();
        try {
            if (ring.isEmpty()) {
                throw new NoSuchElementException("Няма налични възли в пръстена.");
            }
            long keyHash = computeHash(key);
            Map.Entry<Long, String> entry = ring.ceilingEntry(keyHash);
            return (entry != null) ? entry.getValue() : ring.firstEntry().getValue();
        } finally {
            lock.readLock().unlock();
        }
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **Caffeine:** Златният стандарт за L1 in-memory кеширане в Java (използва алгоритъма **W-TinyLFU** за почти оптимален Hit Ratio), вграден **Request Coalescing** (`AsyncLoadingCache`) и `refreshAfterWrite` за фоново обновяване без латентност за потребителя.
* **Redisson:** Високонивова Java библиотека върху Redis/Valkey с разпределени структури (`RMapCache`, `RLock` за разпределено заключване, `NearCache` за L1+L2 синхронизация чрез Redis Pub/Sub).
* **Lettuce:** Асинхронен, неблокиращ (Netty-базиран) Java клиент за Redis/Valkey, използван по подразбиране в **Spring Data Redis** с пълна поддръжка на Redis Cluster и RESP3 Client-Side Caching.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package com.devlibrary.caching;

import static org.junit.jupiter.api.Assertions.*;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneId;
import java.time.ZoneOffset;
import java.util.List;
import java.util.Map;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.atomic.AtomicInteger;
import java.util.function.Function;
import java.util.stream.Collectors;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

final class DistributedCachingTest {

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
    void cacheAsideAppliesJitterAndNegativeCaching() {
        var clock = new MutableClock(Instant.parse("2026-01-01T12:00:00Z"));
        var dbCalls = new AtomicInteger(0);

        Function<String, String> fakeDb = key -> {
            dbCalls.incrementAndGet();
            return "user:1".equals(key) ? "user-profile-data" : null;
        };

        var cache = new ResilientCacheAside<String>(
                Duration.ofSeconds(60),
                Duration.ofSeconds(10),
                Duration.ofSeconds(15),
                clock,
                () -> 0.5); // Детерминистичен jitter +5s -> общ TTL = 65s

        // 1. Съществуващ ключ -> зарежда се веднъж и важи 65 секунди
        assertEquals("user-profile-data", cache.getOrLoad("user:1", fakeDb));
        assertEquals("user-profile-data", cache.getOrLoad("user:1", fakeDb));
        assertEquals(1, dbCalls.get());

        clock.advance(Duration.ofSeconds(61)); // Все още валиден заради +5s jitter
        assertEquals("user-profile-data", cache.getOrLoad("user:1", fakeDb));
        assertEquals(1, dbCalls.get());

        clock.advance(Duration.ofSeconds(5)); // Изтекъл (66s > 65s)
        assertEquals("user-profile-data", cache.getOrLoad("user:1", fakeDb));
        assertEquals(2, dbCalls.get());

        // 2. Несъществуващ ключ -> Negative Caching за 15 секунди
        assertNull(cache.getOrLoad("user:999", fakeDb));
        assertNull(cache.getOrLoad("user:999", fakeDb));
        assertEquals(3, dbCalls.get());
    }

    @Test
    void singleflightCoalescesConcurrentRequests() throws Exception {
        var sf = new AsyncSingleflight<String>();
        var dbLoads = new AtomicInteger(0);

        var futures = IntStream.range(0, 20)
                .mapToObj(i -> sf.execute("hot-key", () -> CompletableFuture.supplyAsync(() -> {
                    dbLoads.incrementAndGet();
                    try {
                        Thread.sleep(25);
                    } catch (InterruptedException e) {
                        Thread.currentThread().interrupt();
                    }
                    return "computed-value";
                })))
                .toList();

        List<String> results = futures.stream().map(CompletableFuture::join).toList();

        assertEquals(1, dbLoads.get());
        assertTrue(results.stream().allMatch("computed-value"::equals));
    }

    @Test
    void consistentHashingMinimizesKeyRemapping() {
        var ring = new ConsistentHashRing(150);
        ring.addNode("redis-node-1");
        ring.addNode("redis-node-2");
        ring.addNode("redis-node-3");

        List<String> keys = IntStream.range(0, 1000).mapToObj(i -> "session:" + i).toList();
        Map<String, String> before = keys.stream().collect(Collectors.toMap(k -> k, ring::getNode));

        // Добавяме 4-ти възел -> очакваме ~25% преразпределени ключове
        ring.addNode("redis-node-4");
        long moved = keys.stream().filter(k -> !before.get(k).equals(ring.getNode(k))).count();

        assertTrue(moved >= 150 && moved <= 350, "Преместени ключове: " + moved);
    }
}
```

---

[⬅️ Предишна](07-03-Distributed-Caching-And-Consistency-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-00-Rate-Limiting-And-Load-Shedding.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
