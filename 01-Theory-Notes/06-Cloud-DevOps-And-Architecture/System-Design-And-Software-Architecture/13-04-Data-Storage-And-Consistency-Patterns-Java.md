[⬅️ Предишна](13-03-Data-Storage-And-Consistency-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-00-Observability-Distributed-Tracing-And-Telemetry.md)

---

# ☕ 13-04. Data Storage & Consistency Patterns — Java 21+

**Резюме:** Продукционна имплементация на ключовите шаблони за съхранение на данни, мащабиране и консистентност в **Java 21+**. Покрива **Optimistic Concurrency Control (OCC)** с версиониране и автоматичен retry при конфликт, **Consistent Hashing Ring с Virtual Nodes** (минимално преразпределение на ключове при добавяне/премахване на шард), **Orchestration Saga Engine с Compensating Actions** (устойчиви разпределени транзакции с обратно възстановяване при отказ), **Read-Your-Writes Replica Router** (базиран на LSN — Log Sequence Number), продукционни Java инструменти (**Spring Data JPA `@Version`**, **Spring Retry**, **Temporal Java SDK**, **HikariCP + PostgreSQL JDBC**) и изолирани **JUnit 5** тестове.

---

## 1. Optimistic Locking Store & Automatic Retry

Предотвратява загубени обновявания (**Lost Updates**) при паралелни модификации без тежки заключвания в базата данни, като проверява монотонно нарастващ `version` номер:

```java
package io.devlibrary.dataconsistency;

import java.util.HashMap;
import java.util.Map;
import java.util.NoSuchElementException;
import java.util.Objects;
import java.util.function.IntConsumer;
import java.util.function.UnaryOperator;

public final class OptimisticAccountStore {

    public static final class OptimisticLockException extends RuntimeException {
        public OptimisticLockException(String message) {
            super(message);
        }
    }

    public record AccountRecord(String accountId, long balanceCents, int version) {}

    private final Map<String, AccountRecord> records = new HashMap<>();
    private final Object lock = new Object();
    private UnaryOperator<String> readInterceptor;

    public void setReadInterceptor(UnaryOperator<String> readInterceptor) {
        this.readInterceptor = readInterceptor;
    }

    public AccountRecord createAccount(String accountId, long initialBalanceCents) {
        synchronized (lock) {
            if (records.containsKey(accountId)) {
                throw new IllegalStateException("Сметка " + accountId + " вече съществува.");
            }
            var record = new AccountRecord(accountId, initialBalanceCents, 1);
            records.put(accountId, record);
            return record;
        }
    }

    public AccountRecord get(String accountId) {
        if (readInterceptor != null) {
            readInterceptor.apply(accountId);
        }
        return getInternal(accountId);
    }

    public AccountRecord getInternal(String accountId) {
        synchronized (lock) {
            AccountRecord rec = records.get(accountId);
            if (rec == null) {
                throw new NoSuchElementException("Сметка " + accountId + " не е намерена.");
            }
            return rec;
        }
    }

    public AccountRecord compareAndSwapBalance(String accountId, int expectedVersion, long newBalanceCents) {
        synchronized (lock) {
            AccountRecord current = records.get(accountId);
            if (current == null) {
                throw new NoSuchElementException("Сметка " + accountId + " не е намерена.");
            }
            if (current.version() != expectedVersion) {
                throw new OptimisticLockException(String.format(
                        "Конфликт на версии за %s: очаквана %d, текуща %d.",
                        accountId, expectedVersion, current.version()));
            }
            var updated = new AccountRecord(accountId, newBalanceCents, current.version() + 1);
            records.put(accountId, updated);
            return updated;
        }
    }

    public AccountRecord withdrawWithRetry(
            String accountId,
            long amountCents,
            int maxRetries,
            IntConsumer onConflict) {
        if (amountCents <= 0) {
            throw new IllegalArgumentException("Сумата трябва да е положителна.");
        }

        for (int attempt = 1; attempt <= maxRetries; attempt++) {
            AccountRecord snapshot = get(accountId);
            if (snapshot.balanceCents() < amountCents) {
                throw new IllegalStateException("Недостатъчна наличност.");
            }
            try {
                return compareAndSwapBalance(
                        accountId,
                        snapshot.version(),
                        snapshot.balanceCents() - amountCents);
            } catch (OptimisticLockException ex) {
                if (onConflict != null) {
                    onConflict.accept(attempt);
                }
                if (attempt == maxRetries) {
                    throw ex;
                }
            }
        }
        throw new OptimisticLockException("Превишен максимален брой опити при Optimistic Locking.");
    }
}
```

---

## 2. Consistent Hashing Ring с Virtual Nodes

Разпределя ключовете върху 32-битов хеш пръстен (`TreeMap<Long, String>`) с виртуални възли (`vnodes`), гарантирайки равномерно натоварване и минимално преместване на данни при скалиране на шардовете:

```java
package io.devlibrary.dataconsistency;

import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HashSet;
import java.util.Map;
import java.util.Set;
import java.util.TreeMap;

public final class ConsistentHashRing {

    private final int virtualNodesPerShard;
    private final TreeMap<Long, String> ring = new TreeMap<>();
    private final Set<String> shards = new HashSet<>();

    public ConsistentHashRing(int virtualNodesPerShard) {
        if (virtualNodesPerShard <= 0) {
            throw new IllegalArgumentException("Броят виртуални възли трябва да е > 0.");
        }
        this.virtualNodesPerShard = virtualNodesPerShard;
    }

    private static long hash32Unsigned(String value) {
        try {
            MessageDigest md = MessageDigest.getInstance("SHA-256");
            byte[] digest = md.digest(value.getBytes(StandardCharsets.UTF_8));
            int raw = ByteBuffer.wrap(digest, 0, 4).getInt();
            return Integer.toUnsignedLong(raw);
        } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException("SHA-256 не е наличен.", e);
        }
    }

    public void addShard(String shardId) {
        if (!shards.add(shardId)) {
            return;
        }
        for (int v = 0; v < virtualNodesPerShard; v++) {
            long h = hash32Unsigned(shardId + "#vnode-" + v);
            ring.putIfAbsent(h, shardId);
        }
    }

    public void removeShard(String shardId) {
        if (!shards.remove(shardId)) {
            return;
        }
        for (int v = 0; v < virtualNodesPerShard; v++) {
            long h = hash32Unsigned(shardId + "#vnode-" + v);
            if (shardId.equals(ring.get(h))) {
                ring.remove(h);
            }
        }
    }

    public String getShard(String key) {
        if (ring.isEmpty()) {
            throw new IllegalStateException("Hash Ring е празен — няма регистрирани шардове.");
        }
        long h = hash32Unsigned(key);
        Map.Entry<Long, String> entry = ring.ceilingEntry(h);
        if (entry == null) {
            entry = ring.firstEntry();
        }
        return entry.getValue();
    }
}
```

---

## 3. Orchestration Saga Engine & Read-Your-Writes Replica Router

### 3.1. Orchestration Saga с Compensating Actions
Изпълнява поредица от локални стъпки; при отказ на стъпка $k$ автоматично стартира компенсиращите действия $k-1 \dots 1$ в обратен ред:

```java
package io.devlibrary.dataconsistency;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.function.Consumer;

public final class SagaOrchestrator {

    public record SagaStep(
            String name,
            Consumer<Map<String, Object>> action,
            Consumer<Map<String, Object>> compensate) {}

    public record SagaExecutionResult(
            boolean succeeded,
            String failedStep,
            String errorMessage,
            List<String> compensatedSteps) {}

    private final List<SagaStep> steps;

    public SagaOrchestrator(List<SagaStep> steps) {
        this.steps = List.copyOf(Objects.requireNonNull(steps));
    }

    public SagaExecutionResult execute(Map<String, Object> context) {
        List<SagaStep> completed = new ArrayList<>();
        for (SagaStep step : steps) {
            try {
                step.action().accept(context);
                completed.add(step);
            } catch (RuntimeException ex) {
                List<String> compensated = new ArrayList<>();
                for (int i = completed.size() - 1; i >= 0; i--) {
                    SagaStep done = completed.get(i);
                    done.compensate().accept(context);
                    compensated.add(done.name());
                }
                return new SagaExecutionResult(false, step.name(), ex.getMessage(), List.copyOf(compensated));
            }
        }
        return new SagaExecutionResult(true, null, null, List.of());
    }
}
```

### 3.2. Read-Your-Writes Replica Router (LSN Tracking)
Избира само реплики, чийто `replayLsn >= minRequiredLsn`, а при изоставане на всички реплики пренасочва заявката към Primary възела:

```java
package io.devlibrary.dataconsistency;

import java.util.List;
import java.util.Objects;
import java.util.concurrent.atomic.AtomicInteger;

public final class ReadYourWritesRouter {

    public record DatabaseNode(String nodeId, boolean isPrimary, long replayLsn) {}

    private final DatabaseNode primary;
    private final List<DatabaseNode> replicas;
    private final AtomicInteger rrIndex = new AtomicInteger(0);

    public ReadYourWritesRouter(DatabaseNode primary, List<DatabaseNode> replicas) {
        this.primary = Objects.requireNonNull(primary);
        this.replicas = List.copyOf(Objects.requireNonNull(replicas));
    }

    public DatabaseNode routeRead(long minRequiredLsn) {
        List<DatabaseNode> eligible = replicas.stream()
                .filter(r -> r.replayLsn() >= minRequiredLsn)
                .toList();
        if (eligible.isEmpty()) {
            return primary;
        }
        int idx = Math.floorMod(rrIndex.getAndIncrement(), eligible.size());
        return eligible.get(idx);
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **Spring Data JPA (`@Version`) + Spring Retry (`@Retryable`):** Декларативен **Optimistic Locking** директно върху JPA entity класове, хвърлящ `ObjectOptimisticLockingFailureException`, комбиниран с `@Retryable(retryFor = ObjectOptimisticLockingFailureException.class)`.
* **Temporal Java SDK (`io.temporal`):** Индустриален стандарт за **Durable Execution & Saga Orchestration** (`io.temporal.workflow.Saga`) с вградено компенсиране и устойчивост при рестарти.
* **PostgreSQL JDBC (`org.postgresql.replication.LogSequenceNumber`):** Нативно парсване и сравнение на WAL позиции (`pg_current_wal_lsn()` / `pg_last_wal_replay_lsn()`) за изграждане на **Read-Your-Writes** рутери в Java.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package io.devlibrary.dataconsistency;

import static org.junit.jupiter.api.Assertions.*;

import io.devlibrary.dataconsistency.OptimisticAccountStore.OptimisticLockException;
import io.devlibrary.dataconsistency.ReadYourWritesRouter.DatabaseNode;
import io.devlibrary.dataconsistency.SagaOrchestrator.SagaStep;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.atomic.AtomicBoolean;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

final class DataConsistencyPatternsTest {

    @Test
    void optimisticLockingDetectsStaleVersionAndRetries() {
        var store = new OptimisticAccountStore();
        store.createAccount("acc-1", 10_000L);

        assertThrows(OptimisticLockException.class,
                () -> store.compareAndSwapBalance("acc-1", 99, 5_000L));

        List<Integer> conflicts = new ArrayList<>();
        var raceInjected = new AtomicBoolean(false);
        store.setReadInterceptor(id -> {
            if (raceInjected.compareAndSet(false, true)) {
                var snap = store.getInternal(id);
                store.compareAndSwapBalance(id, snap.version(), snap.balanceCents() - 1_000L);
            }
            return id;
        });

        var finalRecord = store.withdrawWithRetry("acc-1", 2_500L, 5, conflicts::add);

        assertEquals(List.of(1), conflicts);
        assertEquals(6_500L, finalRecord.balanceCents());
        assertEquals(3, finalRecord.version());
    }

    @Test
    void consistentHashRingMinimizesKeyMovementOnScaleOut() {
        var ring = new ConsistentHashRing(150);
        ring.addShard("shard-a");
        ring.addShard("shard-b");
        ring.addShard("shard-c");

        List<String> keys = IntStream.range(0, 1_000).mapToObj(i -> "user:" + i).toList();
        Map<String, String> before = new HashMap<>();
        for (String k : keys) {
            before.put(k, ring.getShard(k));
        }

        ring.addShard("shard-d");
        long moved = keys.stream().filter(k -> !before.get(k).equals(ring.getShard(k))).count();

        assertTrue(moved >= 150 && moved <= 350, "Очаквани 150..350 преместени ключа, получени: " + moved);
    }

    @Test
    void sagaOrchestratorCompensatesInReverseOrderOnFailure() {
        List<String> log = new ArrayList<>();
        var steps = List.of(
                new SagaStep("CreateOrder",
                        ctx -> log.add("T1:CreateOrder"),
                        ctx -> log.add("C1:CancelOrder")),
                new SagaStep("ReserveInventory",
                        ctx -> log.add("T2:ReserveInventory"),
                        ctx -> log.add("C2:ReleaseInventory")),
                new SagaStep("ChargePayment",
                        ctx -> { throw new RuntimeException("Insufficient funds"); },
                        ctx -> log.add("C3:RefundPayment")));

        var result = new SagaOrchestrator(steps).execute(new HashMap<>());

        assertFalse(result.succeeded());
        assertEquals("ChargePayment", result.failedStep());
        assertEquals(List.of("ReserveInventory", "CreateOrder"), result.compensatedSteps());
        assertEquals(List.of("T1:CreateOrder", "T2:ReserveInventory", "C2:ReleaseInventory", "C1:CancelOrder"), log);
    }

    @Test
    void readYourWritesRouterFallsBackToPrimaryWhenReplicasLag() {
        var primary = new DatabaseNode("pg-primary", true, 500L);
        var rep1 = new DatabaseNode("pg-rep-1", false, 480L);
        var rep2 = new DatabaseNode("pg-rep-2", false, 500L);

        var router = new ReadYourWritesRouter(primary, List.of(rep1, rep2));

        assertEquals("pg-rep-2", router.routeRead(495L).nodeId());
        assertEquals("pg-primary", router.routeRead(505L).nodeId());
    }
}
```

---

[⬅️ Предишна](13-03-Data-Storage-And-Consistency-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-00-Observability-Distributed-Tracing-And-Telemetry.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
