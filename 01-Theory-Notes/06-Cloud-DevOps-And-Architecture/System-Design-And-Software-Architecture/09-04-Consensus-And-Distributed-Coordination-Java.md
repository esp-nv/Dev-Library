[⬅️ Предишна](09-03-Consensus-And-Distributed-Coordination-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-00-Observability-And-Distributed-Tracing.md)

---

# ☕ 09-04. Consensus & Distributed Coordination — Java 21+

**Резюме:** Продукционна имплементация на шаблоните за разпределена координация и консенсус в **Java 21+**. Покрива потокобезопасен **Distributed Lock Manager с Fencing Tokens** и **Fenced Storage Guard** (защита срещу Split-Brain при Stop-the-World GC паузи чрез `java.time.Clock`), неизменяем **VectorClock** с детекция на конкурентни конфликти ($V_A \parallel V_B$), конкурентен **Quorum Coordinator ($R + W > N$)** с **Java 21 Virtual Threads** и отмяна на бавните реплики, продукционни Java инструменти (**Apache Curator**, **`jetcd`**, **Apache Ratis**) и изолирани **JUnit 5** тестове.

---

## 1. Distributed Lock с Fencing Tokens & Fenced Storage

Предотвратява повреда на данни при **Stop-the-World GC паузи**: координаторът издава монотонно нарастващ **Fencing Token** при всяко придобиване на Lease, а хранилището (`FencedKeyValueStore`) отхвърля всеки запис със стар токен (`fencingToken < lastSeenToken`):

```java
package com.devlibrary.consensus;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.Objects;
import java.util.Optional;
import java.util.concurrent.ConcurrentHashMap;

public final class FencedLockCoordinator {

    public record Lease(String resource, String owner, long fencingToken, Instant expiresAt) {}

    public static final class StaleFencingTokenException extends RuntimeException {
        public StaleFencingTokenException(String message) {
            super(message);
        }
    }

    private final Clock clock;
    private final ConcurrentHashMap<String, Lease> leases = new ConcurrentHashMap<>();
    private final Object syncLock = new Object();
    private long tokenSequence = 0L;

    public FencedLockCoordinator(Clock clock) {
        this.clock = Objects.requireNonNull(clock);
    }

    public FencedLockCoordinator() {
        this(Clock.systemUTC());
    }

    public Optional<Lease> tryAcquire(String resource, String owner, Duration ttl) {
        if (ttl == null || ttl.isNegative() || ttl.isZero()) {
            throw new IllegalArgumentException("TTL трябва да е > 0.");
        }

        synchronized (syncLock) {
            Instant now = clock.instant();
            Lease current = leases.get(resource);
            if (current != null && current.expiresAt().isAfter(now) && !current.owner().equals(owner)) {
                return Optional.empty();
            }

            long token = ++tokenSequence;
            Lease lease = new Lease(resource, owner, token, now.plus(ttl));
            leases.put(resource, lease);
            return Optional.of(lease);
        }
    }

    public boolean release(Lease lease) {
        synchronized (syncLock) {
            Lease current = leases.get(lease.resource());
            if (current != null && current.fencingToken() == lease.fencingToken()) {
                return leases.remove(lease.resource()) != null;
            }
            return false;
        }
    }

    public static final class FencedKeyValueStore<T> {
        private final ConcurrentHashMap<String, T> data = new ConcurrentHashMap<>();
        private final ConcurrentHashMap<String, Long> highestToken = new ConcurrentHashMap<>();
        private final Object writeLock = new Object();

        public void write(String key, T value, long fencingToken) {
            synchronized (writeLock) {
                long lastToken = highestToken.getOrDefault(key, 0L);
                if (fencingToken < lastToken) {
                    throw new StaleFencingTokenException(
                            "Отхвърлен запис за '" + key + "': token " + fencingToken + " < lastSeen " + lastToken);
                }
                highestToken.put(key, fencingToken);
                data.put(key, value);
            }
        }

        public T read(String key) {
            return data.get(key);
        }
    }
}
```

---

## 2. Vector Clock (Логически Часовник и Детекция на Конфликти)

Неизменяем логически часовник за откриване на причинно-следствени връзки (**Happens-Before**) и конкурентни конфликтни записи ($V_A \parallel V_B$):

```java
package com.devlibrary.consensus;

import java.util.Collections;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Set;

public final class VectorClock {

    public enum CausalRelation {
        EQUAL,
        BEFORE,     // this -> other
        AFTER,      // other -> this
        CONCURRENT  // Конфликт: нито един не доминира
    }

    private final Map<String, Long> versions;

    public VectorClock() {
        this.versions = Map.of();
    }

    public VectorClock(Map<String, Long> versions) {
        this.versions = Collections.unmodifiableMap(new HashMap<>(versions));
    }

    public VectorClock tick(String nodeId) {
        var next = new HashMap<>(versions);
        next.put(nodeId, next.getOrDefault(nodeId, 0L) + 1L);
        return new VectorClock(next);
    }

    public VectorClock merge(VectorClock other) {
        var merged = new HashMap<>(versions);
        for (var entry : other.versions.entrySet()) {
            merged.merge(entry.getKey(), entry.getValue(), Math::max);
        }
        return new VectorClock(merged);
    }

    public CausalRelation compare(VectorClock other) {
        Set<String> allNodes = new HashSet<>(versions.keySet());
        allNodes.addAll(other.versions.keySet());

        boolean less = false;
        boolean greater = false;

        for (String node : allNodes) {
            long v1 = versions.getOrDefault(node, 0L);
            long v2 = other.versions.getOrDefault(node, 0L);
            if (v1 < v2) {
                less = true;
            } else if (v1 > v2) {
                greater = true;
            }
        }

        if (!less && !greater) return CausalRelation.EQUAL;
        if (less && !greater) return CausalRelation.BEFORE;
        if (greater && !less) return CausalRelation.AFTER;
        return CausalRelation.CONCURRENT;
    }

    public Map<String, Long> versions() {
        return versions;
    }
}
```

---

## 3. Конкурентен Quorum Coordinator ($R + W > N$) с Virtual Threads

Изпраща заявки паралелно към всички $N$ реплики чрез **Virtual Threads** и приключва веднага щом събере $W$ (за запис) или $R$ (за четене) успешни отговора, като прекратява висящите заявки към бавните реплики чрез `Future.cancel(true)`:

```java
package com.devlibrary.consensus;

import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;
import java.util.Objects;
import java.util.Optional;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.ExecutorCompletionService;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;

public final class QuorumCoordinator<T> {

    public record VersionedValue<T>(T value, long version) {}

    public static final class QuorumException extends RuntimeException {
        public QuorumException(String message) {
            super(message);
        }
    }

    @FunctionalInterface
    public interface ReplicaWriter<T> {
        boolean write(String replica, String key, VersionedValue<T> payload) throws Exception;
    }

    @FunctionalInterface
    public interface ReplicaReader<T> {
        VersionedValue<T> read(String replica, String key) throws Exception;
    }

    private final List<String> replicas;
    private final int readQuorum;
    private final int writeQuorum;

    public QuorumCoordinator(List<String> replicas, int readQuorum, int writeQuorum) {
        this.replicas = List.copyOf(Objects.requireNonNull(replicas));
        int n = this.replicas.size();
        if (n == 0 || readQuorum <= 0 || writeQuorum <= 0) {
            throw new IllegalArgumentException("Репликите и кворумите трябва да са > 0.");
        }
        if (readQuorum > n || writeQuorum > n) {
            throw new IllegalArgumentException("Кворумът не може да надвишава N.");
        }
        this.readQuorum = readQuorum;
        this.writeQuorum = writeQuorum;
    }

    public int write(String key, T value, long version, ReplicaWriter<T> writer) {
        var payload = new VersionedValue<>(value, version);

        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            var completionService = new ExecutorCompletionService<Boolean>(executor);
            List<Future<Boolean>> futures = new ArrayList<>(replicas.size());

            for (String replica : replicas) {
                futures.add(completionService.submit(() -> writer.write(replica, key, payload)));
            }

            int acks = 0;
            for (int i = 0; i < replicas.size(); i++) {
                try {
                    if (Boolean.TRUE.equals(completionService.take().get())) {
                        acks++;
                        if (acks >= writeQuorum) {
                            futures.forEach(f -> f.cancel(true));
                            return acks;
                        }
                    }
                } catch (InterruptedException ie) {
                    Thread.currentThread().interrupt();
                    break;
                } catch (ExecutionException ignored) {
                    // Единичен срив на реплика не спира кворума
                }
            }

            throw new QuorumException("Неуспешен Write Quorum: получени " + acks + " от нужни " + writeQuorum);
        }
    }

    public Optional<VersionedValue<T>> read(String key, ReplicaReader<T> reader) {
        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            var completionService = new ExecutorCompletionService<VersionedValue<T>>(executor);
            List<Future<VersionedValue<T>>> futures = new ArrayList<>(replicas.size());

            for (String replica : replicas) {
                futures.add(completionService.submit(() -> reader.read(replica, key)));
            }

            List<VersionedValue<T>> responses = new ArrayList<>();
            for (int i = 0; i < replicas.size(); i++) {
                try {
                    VersionedValue<T> res = completionService.take().get();
                    responses.add(res);
                    if (responses.size() >= readQuorum) {
                        futures.forEach(f -> f.cancel(true));
                        return responses.stream()
                                .filter(Objects::nonNull)
                                .max(Comparator.comparingLong(VersionedValue::version));
                    }
                } catch (InterruptedException ie) {
                    Thread.currentThread().interrupt();
                    break;
                } catch (ExecutionException ignored) {
                    // Игнорираме грешка от отделна реплика
                }
            }

            throw new QuorumException("Неуспешен Read Quorum: получени " + responses.size() + " от нужни " + readQuorum);
        }
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **Apache Curator (`curator-recipes`):** Индустриалният стандарт върху **Apache ZooKeeper** (ZAB протокол), предоставящ готови, тествани в продукция рецепти за **Leader Election (`LeaderLatch`, `LeaderSelector`)**, **Distributed Locks (`InterProcessMutex`)**, **Distributed Barriers** и **Service Discovery**.
* **`jetcd`:** Официалният Java клиент за **etcd v3** (Raft консенсус) с поддръжка на Leases, `Lock` клиент, `Election` клиент, атомарни `Txn` операции и реактивни Watch потоци.
* **Apache Ratis:** Високопроизводителна, вградима Java имплементация на протокола **Raft** (използвана в **Apache Ozone**, **Apache IoTDB** и **Alluxio**), оптимизирана за висок throughput и zero-copy репликация.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package com.devlibrary.consensus;

import static org.junit.jupiter.api.Assertions.*;

import com.devlibrary.consensus.FencedLockCoordinator.FencedKeyValueStore;
import com.devlibrary.consensus.FencedLockCoordinator.StaleFencingTokenException;
import com.devlibrary.consensus.QuorumCoordinator.VersionedValue;
import com.devlibrary.consensus.VectorClock.CausalRelation;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneId;
import java.time.ZoneOffset;
import java.util.List;
import java.util.concurrent.ConcurrentHashMap;
import org.junit.jupiter.api.Test;

final class ConsensusAndCoordinationTest {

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
    void fencingTokenPreventsSplitBrainAfterGcPause() {
        var clock = new MutableClock(Instant.parse("2026-01-01T12:00:00Z"));
        var coordinator = new FencedLockCoordinator(clock);
        var storage = new FencedKeyValueStore<String>();

        // 1. Клиент А придобива lease за 10s и получава fencingToken = 1
        var leaseA = coordinator.tryAcquire("account:99", "worker-A", Duration.ofSeconds(10)).orElseThrow();
        assertEquals(1L, leaseA.fencingToken());

        // 2. Клиент А попада в 15s GC пауза -> lease изтича
        clock.advance(Duration.ofSeconds(15));

        // 3. Клиент Б придобива нов lease и получава fencingToken = 2
        var leaseB = coordinator.tryAcquire("account:99", "worker-B", Duration.ofSeconds(10)).orElseThrow();
        assertEquals(2L, leaseB.fencingToken());

        // 4. Клиент Б записва успешно с token = 2
        storage.write("account:99", "balance=500", leaseB.fencingToken());
        assertEquals("balance=500", storage.read("account:99"));

        // 5. Клиент А се събужда и опитва да презапише със стария token = 1 -> отхвърлен!
        assertThrows(StaleFencingTokenException.class, () ->
                storage.write("account:99", "balance=0", leaseA.fencingToken()));

        assertEquals("balance=500", storage.read("account:99"));
    }

    @Test
    void vectorClockDetectsCausalityAndConcurrentConflicts() {
        var vcA = new VectorClock().tick("node-1");
        var vcB = vcA.tick("node-2");

        assertEquals(CausalRelation.BEFORE, vcA.compare(vcB));
        assertEquals(CausalRelation.AFTER, vcB.compare(vcA));

        // Два независими записа от vcA -> конкурентен конфликт!
        var branch1 = vcA.tick("node-1"); // {node-1: 2}
        var branch2 = vcA.tick("node-3"); // {node-1: 1, node-3: 1}

        assertEquals(CausalRelation.CONCURRENT, branch1.compare(branch2));
        var merged = branch1.merge(branch2).tick("node-1");
        assertEquals(3L, merged.versions().get("node-1"));
        assertEquals(1L, merged.versions().get("node-3"));
    }

    @Test
    void quorumCoordinatorSucceedsDespiteSlowOrFailedReplica() {
        var replicas = List.of("replica-1", "replica-2", "replica-3");
        var quorum = new QuorumCoordinator<String>(replicas, 2, 2);
        var data = new ConcurrentHashMap<String, VersionedValue<String>>();

        int acks = quorum.write("order:1", "PAID", 5L, (replica, key, payload) -> {
            if ("replica-3".equals(replica)) {
                throw new IllegalStateException("Replica 3 е недостъпна.");
            }
            data.put(replica + ":" + key, payload);
            return true;
        });
        assertEquals(2, acks);

        // replica-1 има стара версия (v=3), а replica-2 има новата (v=5)
        data.put("replica-1:order:1", new VersionedValue<>("PENDING", 3L));

        var result = quorum.read("order:1", (replica, key) -> {
            if ("replica-3".equals(replica)) {
                Thread.sleep(Duration.ofSeconds(10)); // Бавна реплика, отменя се при събран кворум
            }
            return data.get(replica + ":" + key);
        }).orElseThrow();

        assertEquals("PAID", result.value());
        assertEquals(5L, result.version());
    }
}
```

---

[⬅️ Предишна](09-03-Consensus-And-Distributed-Coordination-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-00-Observability-And-Distributed-Tracing.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
