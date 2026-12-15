[⬅️ Предишна](18-03-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 18-04. Edge Computing, IoT & Offline-First Architecture Patterns — Java 21+

**Резюме:** Продукционна имплементация на ключовите шаблони за **Edge Computing, IoT и Offline-First системи** в **Java 21+**. Покрива **Hybrid Logical Clock (HLC)** за причинно-следствена наредба без зависимост от синхронизирани часовници, **State-Based CRDTs (G-Counter, LWW-Register и Add-Wins OR-Set)** за автоматично сливане на офлайн промени без конфликти, **Bounded Edge Store-and-Forward Outbox Buffer** с приоритетно запазване при запълване и **Device Shadow (Digital Twin) Delta Engine**, продукционни Java инструменти (**Eclipse Paho / HiveMQ MQTT Client**, **SQLite JDBC (`WAL` Mode)**, **AWS IoT Device SDK v2 / Azure IoT Device Client**, **Project Loom Virtual Threads**) и изолирани **JUnit 5** тестове.

---

## 1. Hybrid Logical Clock (HLC) & State-Based CRDTs

Комбинира **Hybrid Logical Clock** `(physicalMs, logical, nodeId)` за детерминистично подреждане на събития между офлайн възли и три фундаментални CRDT структури (**G-Counter**, **LWW-Register**, **OR-Set**):

```java
package io.devlibrary.edgeiot.patterns;

import java.util.Comparator;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Objects;
import java.util.Set;
import java.util.UUID;

public record HlcTimestamp(long physicalMs, int logical, String nodeId)
    implements Comparable<HlcTimestamp> {

    private static final Comparator<HlcTimestamp> COMPARATOR = Comparator
        .comparingLong(HlcTimestamp::physicalMs)
        .thenComparingInt(HlcTimestamp::logical)
        .thenComparing(HlcTimestamp::nodeId);

    public HlcTimestamp {
        Objects.requireNonNull(nodeId, "nodeId");
    }

    @Override
    public int compareTo(HlcTimestamp other) {
        return COMPARATOR.compare(this, Objects.requireNonNull(other));
    }

    public boolean isAfter(HlcTimestamp other) {
        return compareTo(other) > 0;
    }
}

public final class HybridLogicalClock {
    private final String nodeId;
    private long lastPhysicalMs;
    private int logical;

    public HybridLogicalClock(String nodeId) {
        if (nodeId == null || nodeId.isBlank()) {
            throw new IllegalArgumentException("nodeId не може да е празен.");
        }
        this.nodeId = nodeId;
    }

    public HlcTimestamp now(long currentWallMs) {
        if (currentWallMs > lastPhysicalMs) {
            lastPhysicalMs = currentWallMs;
            logical = 0;
        } else {
            logical++;
        }
        return new HlcTimestamp(lastPhysicalMs, logical, nodeId);
    }

    public HlcTimestamp update(HlcTimestamp remote, long currentWallMs) {
        long maxPt = Math.max(lastPhysicalMs, Math.max(remote.physicalMs(), currentWallMs));

        if (maxPt == lastPhysicalMs && maxPt == remote.physicalMs()) {
            logical = Math.max(logical, remote.logical()) + 1;
        } else if (maxPt == lastPhysicalMs) {
            logical++;
        } else if (maxPt == remote.physicalMs()) {
            logical = remote.logical() + 1;
        } else {
            logical = 0;
        }

        lastPhysicalMs = maxPt;
        return new HlcTimestamp(lastPhysicalMs, logical, nodeId);
    }
}

public final class GCounter {
    private final Map<String, Long> counts;

    public GCounter() {
        this.counts = new HashMap<>();
    }

    private GCounter(Map<String, Long> counts) {
        this.counts = new HashMap<>(counts);
    }

    public void increment(String nodeId, long amount) {
        if (amount < 0) {
            throw new IllegalArgumentException("G-Counter поддържа само неотрицателно нарастване.");
        }
        counts.merge(Objects.requireNonNull(nodeId), amount, Long::sum);
    }

    public long value() {
        return counts.values().stream().mapToLong(Long::longValue).sum();
    }

    public GCounter merge(GCounter other) {
        Set<String> allNodes = new HashSet<>(counts.keySet());
        allNodes.addAll(other.counts.keySet());

        Map<String, Long> merged = new HashMap<>();
        for (String node : allNodes) {
            merged.put(
                node,
                Math.max(counts.getOrDefault(node, 0L), other.counts.getOrDefault(node, 0L))
            );
        }
        return new GCounter(merged);
    }
}

public record LwwRegister<T>(T value, HlcTimestamp timestamp) {
    public LwwRegister {
        Objects.requireNonNull(timestamp, "timestamp");
    }

    public LwwRegister<T> write(T newValue, HlcTimestamp newTimestamp) {
        return newTimestamp.isAfter(timestamp)
            ? new LwwRegister<>(newValue, newTimestamp)
            : this;
    }

    public LwwRegister<T> merge(LwwRegister<T> other) {
        return other.timestamp.isAfter(timestamp) ? other : this;
    }
}

public final class OrSet<T> {
    private final Map<T, Set<UUID>> adds = new HashMap<>();
    private final Set<UUID> removes = new HashSet<>();

    public UUID add(T element) {
        UUID tag = UUID.randomUUID();
        adds.computeIfAbsent(Objects.requireNonNull(element), _ -> new HashSet<>()).add(tag);
        return tag;
    }

    public void remove(T element) {
        Set<UUID> observedTags = adds.get(element);
        if (observedTags != null) {
            removes.addAll(observedTags);
        }
    }

    public Set<T> elements() {
        Set<T> result = new HashSet<>();
        for (Map.Entry<T, Set<UUID>> entry : adds.entrySet()) {
            for (UUID tag : entry.getValue()) {
                if (!removes.contains(tag)) {
                    result.add(entry.getKey());
                    break;
                }
            }
        }
        return Set.copyOf(result);
    }

    public OrSet<T> merge(OrSet<T> other) {
        OrSet<T> merged = new OrSet<>();
        merged.removes.addAll(removes);
        merged.removes.addAll(other.removes);

        Set<T> allElements = new HashSet<>(adds.keySet());
        allElements.addAll(other.adds.keySet());

        for (T element : allElements) {
            Set<UUID> combined = new HashSet<>();
            if (adds.containsKey(element)) {
                combined.addAll(adds.get(element));
            }
            if (other.adds.containsKey(element)) {
                combined.addAll(other.adds.get(element));
            }
            combined.removeAll(merged.removes);
            if (!combined.isEmpty()) {
                merged.adds.put(element, combined);
            }
        }
        return merged;
    }
}
```

---

## 2. Bounded Edge Store-and-Forward Outbox Buffer

Осигурява локално буфериране на телеметрия и команди при загуба на мрежова свързаност с фиксиран капацитет (`maxItems`), приоритетно изхвърляне на най-старите нископриоритетни съобщения (`priority == 0`) и идемпотентно източване (drain) при възстановяване на връзката:

```java
package io.devlibrary.edgeiot.patterns;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.Set;

public record EdgeOutboxMessage(
    String messageId,
    String topic,
    Map<String, Object> payload,
    int priority // 0 = нормална телеметрия, 1 = критична аларма / бизнес мутация
) {
    public EdgeOutboxMessage {
        Objects.requireNonNull(messageId, "messageId");
        Objects.requireNonNull(topic, "topic");
        payload = payload != null ? Map.copyOf(payload) : Map.of();
    }
}

public final class BoundedStoreAndForwardBuffer {
    private final int maxItems;
    private final List<EdgeOutboxMessage> queue = new ArrayList<>();
    private int droppedCount;

    public BoundedStoreAndForwardBuffer(int maxItems) {
        if (maxItems <= 0) {
            throw new IllegalArgumentException("maxItems трябва да е положително число.");
        }
        this.maxItems = maxItems;
    }

    public void enqueue(EdgeOutboxMessage message) {
        if (queue.size() >= maxItems) {
            // Първо освобождаваме място от най-старото нископриоритетно съобщение (priority == 0)
            int lowPriorityIdx = -1;
            for (int i = 0; i < queue.size(); i++) {
                if (queue.get(i).priority() == 0) {
                    lowPriorityIdx = i;
                    break;
                }
            }

            if (lowPriorityIdx >= 0) {
                queue.remove(lowPriorityIdx);
            } else {
                queue.removeFirst(); // Всички са критични -> FIFO ring-buffer поведение
            }
            droppedCount++;
        }

        queue.add(Objects.requireNonNull(message));
    }

    public List<EdgeOutboxMessage> peekBatch(int batchSize) {
        return List.copyOf(queue.subList(0, Math.min(batchSize, queue.size())));
    }

    public int ackBatch(Set<String> ackedIds) {
        int before = queue.size();
        queue.removeIf(m -> ackedIds.contains(m.messageId()));
        return before - queue.size();
    }

    public int size() {
        return queue.size();
    }

    public int droppedCount() {
        return droppedCount;
    }
}
```

---

## 3. Device Shadow (Digital Twin) Delta Engine

Синхронизира желаното състояние от облака (`desired`) и докладваното състояние от устройството (`reported`), като изчислява минималния `delta` пакет при повторно свързване:

```java
package io.devlibrary.edgeiot.patterns;

import java.util.HashMap;
import java.util.Map;
import java.util.Objects;

public final class DeviceShadow {
    private final String deviceId;
    private final Map<String, Object> desired = new HashMap<>();
    private final Map<String, Object> reported = new HashMap<>();
    private long version;

    public DeviceShadow(String deviceId) {
        this.deviceId = Objects.requireNonNull(deviceId);
    }

    public String deviceId() {
        return deviceId;
    }

    public long version() {
        return version;
    }

    public Map<String, Object> updateDesired(Map<String, Object> patch) {
        desired.putAll(Objects.requireNonNull(patch));
        version++;
        return computeDelta();
    }

    public Map<String, Object> updateReported(Map<String, Object> patch) {
        reported.putAll(Objects.requireNonNull(patch));
        version++;
        return computeDelta();
    }

    public Map<String, Object> computeDelta() {
        Map<String, Object> delta = new HashMap<>();
        for (Map.Entry<String, Object> entry : desired.entrySet()) {
            String key = entry.getKey();
            Object desiredVal = entry.getValue();
            if (!reported.containsKey(key) || !Objects.equals(reported.get(key), desiredVal)) {
                delta.put(key, desiredVal);
            }
        }
        return Map.copyOf(delta);
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **HiveMQ MQTT Client (`com.hivemq:hivemq-mqtt-client`):** Модерен реактивен/асинхронен Java клиент за MQTT 3.1.1 и 5.0 с Backpressure поддръжка, автоматично пресвързване и X.509 mTLS автентикация.
* **SQLite JDBC (`org.xerial:sqlite-jdbc`) с `WAL` режим:** Локално ACID персистентно хранилище за индустриални Java Edge шлюзове (Eclipse Kura / Raspberry Pi / ARM64 сървъри).
* **AWS IoT Device SDK v2 for Java (`software.amazon.awssdk.iotdevicesdk`) & Azure IoT Device Client:** Официални библиотеки за Device Shadows / Device Twins, MQTT over TLS 1.3 и отдалечени команди (Jobs / Direct Methods).
* **Java 21+ Virtual Threads (`Executors.newVirtualThreadPerTaskExecutor()`):** Ефективно обслужване на хиляди паралелни IoT сензорни връзки с минимален разход на памет на Edge Gateway ниво.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package io.devlibrary.edgeiot.patterns;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import java.util.Map;
import java.util.Set;
import org.junit.jupiter.api.Test;

class EdgeIoTPatternsTest {

    @Test
    void hlcAndCrdtsMergeConcurrentOfflineUpdatesDeterministically() {
        var clockEdge1 = new HybridLogicalClock("edge-1");
        var clockEdge2 = new HybridLogicalClock("edge-2");

        // 1. LWW-Register: edge-2 записва по-късно (по HLC), сливането е комутативно
        HlcTimestamp ts1 = clockEdge1.now(1_000L);
        HlcTimestamp ts2 = clockEdge2.now(1_005L);

        var regA = new LwwRegister<>("STANDBY", ts1);
        var regB = new LwwRegister<>("ACTIVE", ts2);

        assertEquals("ACTIVE", regA.merge(regB).value());
        assertEquals("ACTIVE", regB.merge(regA).value());

        // 2. G-Counter: независимо броене на две офлайн устройства
        var c1 = new GCounter();
        c1.increment("edge-1", 4);
        var c2 = new GCounter();
        c2.increment("edge-2", 7);

        GCounter mergedCounter = c1.merge(c2);
        assertEquals(11L, mergedCounter.value());
        assertEquals(11L, mergedCounter.merge(c2).value()); // Идемпотентност

        // 3. OR-Set (Add-Wins): edge-1 трие стария елемент, edge-2 го добавя наново офлайн
        var set1 = new OrSet<String>();
        set1.add("sensor-temp-01");
        OrSet<String> set2 = set1.merge(new OrSet<>());

        set1.remove("sensor-temp-01");
        set2.add("sensor-temp-01");

        OrSet<String> finalSet = set1.merge(set2);
        assertTrue(finalSet.elements().contains("sensor-temp-01"));
    }

    @Test
    void boundedStoreAndForwardBufferPrioritizesCriticalMessages() {
        var buf = new BoundedStoreAndForwardBuffer(3);

        buf.enqueue(new EdgeOutboxMessage("m-1", "telemetry/temp", Map.of("c", 22.1), 0));
        buf.enqueue(new EdgeOutboxMessage("m-2", "alarms/overheat", Map.of("c", 95.0), 1));
        buf.enqueue(new EdgeOutboxMessage("m-3", "telemetry/temp", Map.of("c", 22.3), 0));

        // При 4-то съобщение буферът е пълен -> изхвърля "m-1" (priority 0), запазвайки алармата "m-2"
        buf.enqueue(new EdgeOutboxMessage("m-4", "telemetry/temp", Map.of("c", 22.5), 0));

        assertEquals(3, buf.size());
        assertEquals(1, buf.droppedCount());
        assertEquals(
            List.of("m-2", "m-3", "m-4"),
            buf.peekBatch(10).stream().map(EdgeOutboxMessage::messageId).toList()
        );

        // Потвърждаване (ACK) след възстановяване на връзката
        int acked = buf.ackBatch(Set.of("m-2", "m-3"));
        assertEquals(2, acked);
        assertEquals(
            List.of("m-4"),
            buf.peekBatch(10).stream().map(EdgeOutboxMessage::messageId).toList()
        );
    }

    @Test
    void deviceShadowComputesAndClearsDelta() {
        var shadow = new DeviceShadow("hvac-room-101");

        Map<String, Object> delta = shadow.updateDesired(Map.of(
            "targetTemp", 21.5,
            "fanMode", "AUTO"
        ));
        assertEquals(Map.of("targetTemp", 21.5, "fanMode", "AUTO"), delta);

        Map<String, Object> remaining = shadow.updateReported(Map.of(
            "targetTemp", 21.5,
            "fanMode", "AUTO"
        ));
        assertTrue(remaining.isEmpty());
    }
}
```

---

[⬅️ Предишна](18-03-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

