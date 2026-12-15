[⬅️ Предишна](18-01-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-03-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-JavaScript.md)

---

# 🔷 18-02. Edge Computing, IoT & Offline-First Architecture Patterns — C# / .NET 8+

**Резюме:** Продукционна имплементация на ключовите шаблони за **Edge Computing, IoT и Offline-First системи** в **C# / .NET 8+**. Покрива **Hybrid Logical Clock (HLC)** за причинно-следствена наредба без зависимост от синхронизирани часовници, **State-Based CRDTs (G-Counter, LWW-Register и Add-Wins OR-Set)** за автоматично сливане на офлайн промени без конфликти, **Bounded Edge Store-and-Forward Outbox Buffer** с приоритетно запазване при запълване и **Device Shadow (Digital Twin) Delta Engine**, продукционни .NET инструменти (**MQTTnet**, **Microsoft.Data.Sqlite (WAL Mode)**, **Azure IoT Hub Device SDK**, **System.Threading.Channels**) и изолирани **xUnit** тестове.

---

## 1. Hybrid Logical Clock (HLC) & State-Based CRDTs

Комбинира **Hybrid Logical Clock** `(PhysicalMs, Logical, NodeId)` за детерминистично подреждане на събития между офлайн възли и три фундаментални CRDT структури (**G-Counter**, **LWW-Register**, **OR-Set**):

```csharp
namespace DevLibrary.EdgeIoT.Patterns;

public sealed record HlcTimestamp(long PhysicalMs, int Logical, string NodeId) : IComparable<HlcTimestamp>
{
    public int CompareTo(HlcTimestamp? other)
    {
        if (other is null) return 1;
        int ptCmp = PhysicalMs.CompareTo(other.PhysicalMs);
        if (ptCmp != 0) return ptCmp;

        int logCmp = Logical.CompareTo(other.Logical);
        if (logCmp != 0) return logCmp;

        return string.Compare(NodeId, other.NodeId, StringComparison.Ordinal);
    }

    public static bool operator >(HlcTimestamp left, HlcTimestamp right) => left.CompareTo(right) > 0;
    public static bool operator <(HlcTimestamp left, HlcTimestamp right) => left.CompareTo(right) < 0;
}

public sealed class HybridLogicalClock
{
    private readonly string _nodeId;
    private long _lastPhysicalMs;
    private int _logical;

    public HybridLogicalClock(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
            throw new ArgumentException("nodeId не може да е празен.", nameof(nodeId));
        _nodeId = nodeId;
    }

    public HlcTimestamp Now(long currentWallMs)
    {
        if (currentWallMs > _lastPhysicalMs)
        {
            _lastPhysicalMs = currentWallMs;
            _logical = 0;
        }
        else
        {
            _logical++;
        }
        return new HlcTimestamp(_lastPhysicalMs, _logical, _nodeId);
    }

    public HlcTimestamp Update(HlcTimestamp remote, long currentWallMs)
    {
        long maxPt = Math.Max(_lastPhysicalMs, Math.Max(remote.PhysicalMs, currentWallMs));

        if (maxPt == _lastPhysicalMs && maxPt == remote.PhysicalMs)
            _logical = Math.Max(_logical, remote.Logical) + 1;
        else if (maxPt == _lastPhysicalMs)
            _logical++;
        else if (maxPt == remote.PhysicalMs)
            _logical = remote.Logical + 1;
        else
            _logical = 0;

        _lastPhysicalMs = maxPt;
        return new HlcTimestamp(_lastPhysicalMs, _logical, _nodeId);
    }
}

public sealed class GCounter
{
    private readonly Dictionary<string, long> _counts;

    public GCounter(IReadOnlyDictionary<string, long>? counts = null)
    {
        _counts = counts is not null
            ? new Dictionary<string, long>(counts, StringComparer.Ordinal)
            : new Dictionary<string, long>(StringComparer.Ordinal);
    }

    public void Increment(string nodeId, long amount = 1)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "G-Counter поддържа само неотрицателно нарастване.");
        _counts[nodeId] = _counts.GetValueOrDefault(nodeId) + amount;
    }

    public long Value => _counts.Values.Sum();

    public GCounter Merge(GCounter other)
    {
        var allNodes = _counts.Keys.Union(other._counts.Keys, StringComparer.Ordinal);
        var merged = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var node in allNodes)
        {
            merged[node] = Math.Max(_counts.GetValueOrDefault(node), other._counts.GetValueOrDefault(node));
        }
        return new GCounter(merged);
    }
}

public sealed record LwwRegister<T>(T Value, HlcTimestamp Timestamp)
{
    public LwwRegister<T> Write(T newValue, HlcTimestamp newTimestamp) =>
        newTimestamp > Timestamp ? new LwwRegister<T>(newValue, newTimestamp) : this;

    public LwwRegister<T> Merge(LwwRegister<T> other) =>
        other.Timestamp > Timestamp ? other : this;
}

public sealed class OrSet<T> where T : notnull
{
    private readonly Dictionary<T, HashSet<Guid>> _adds = new();
    private readonly HashSet<Guid> _removes = new();

    public Guid Add(T element)
    {
        var tag = Guid.NewGuid();
        if (!_adds.TryGetValue(element, out var tags))
        {
            tags = new HashSet<Guid>();
            _adds[element] = tags;
        }
        tags.Add(tag);
        return tag;
    }

    public void Remove(T element)
    {
        if (_adds.TryGetValue(element, out var observedTags))
        {
            _removes.UnionWith(observedTags);
        }
    }

    public IReadOnlySet<T> Elements() =>
        _adds
            .Where(kv => kv.Value.Except(_removes).Any())
            .Select(kv => kv.Key)
            .ToHashSet();

    public OrSet<T> Merge(OrSet<T> other)
    {
        var merged = new OrSet<T>();
        merged._removes.UnionWith(_removes);
        merged._removes.UnionWith(other._removes);

        foreach (var element in _adds.Keys.Union(other._adds.Keys))
        {
            var combined = new HashSet<Guid>();
            if (_adds.TryGetValue(element, out var leftTags)) combined.UnionWith(leftTags);
            if (other._adds.TryGetValue(element, out var rightTags)) combined.UnionWith(rightTags);

            combined.ExceptWith(merged._removes);
            if (combined.Count > 0)
            {
                merged._adds[element] = combined;
            }
        }

        return merged;
    }
}
```

---

## 2. Bounded Edge Store-and-Forward Outbox Buffer

Осигурява локално буфериране на телеметрия и команди при загуба на мрежова свързаност с фиксиран капацитет (`maxItems`), приоритетно изхвърляне на най-старите нископриоритетни съобщения (`Priority == 0`) и идемпотентно източване (drain) при възстановяване на връзката:

```csharp
namespace DevLibrary.EdgeIoT.Patterns;

public sealed record EdgeOutboxMessage(
    string MessageId,
    string Topic,
    IReadOnlyDictionary<string, object> Payload,
    int Priority = 1); // 0 = нормална телеметрия, 1 = критична аларма / бизнес мутация

public sealed class BoundedStoreAndForwardBuffer
{
    private readonly int _maxItems;
    private readonly List<EdgeOutboxMessage> _queue = new();

    public BoundedStoreAndForwardBuffer(int maxItems)
    {
        if (maxItems <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxItems), "maxItems трябва да е положително число.");
        _maxItems = maxItems;
    }

    public int Size => _queue.Count;
    public int DroppedCount { get; private set; }

    public void Enqueue(EdgeOutboxMessage message)
    {
        if (_queue.Count >= _maxItems)
        {
            // Първо освобождаваме място от най-старото нископриоритетно съобщение (Priority == 0)
            int lowPriorityIdx = _queue.FindIndex(m => m.Priority == 0);
            if (lowPriorityIdx >= 0)
                _queue.RemoveAt(lowPriorityIdx);
            else
                _queue.RemoveAt(0); // Всички са критични -> FIFO ring-buffer поведение

            DroppedCount++;
        }

        _queue.Add(message);
    }

    public IReadOnlyList<EdgeOutboxMessage> PeekBatch(int batchSize) =>
        _queue.Take(batchSize).ToList();

    public int AckBatch(IReadOnlySet<string> ackedIds)
    {
        int removed = _queue.RemoveAll(m => ackedIds.Contains(m.MessageId));
        return removed;
    }
}
```

---

## 3. Device Shadow (Digital Twin) Delta Engine

Синхронизира желаното състояние от облака (`Desired`) и докладваното състояние от устройството (`Reported`), като изчислява минималния `delta` пакет при повторно свързване:

```csharp
namespace DevLibrary.EdgeIoT.Patterns;

public sealed class DeviceShadow
{
    private readonly Dictionary<string, object?> _desired = new(StringComparer.Ordinal);
    private readonly Dictionary<string, object?> _reported = new(StringComparer.Ordinal);

    public DeviceShadow(string deviceId)
    {
        DeviceId = deviceId;
    }

    public string DeviceId { get; }
    public long Version { get; private set; }

    public IReadOnlyDictionary<string, object?> UpdateDesired(IReadOnlyDictionary<string, object?> patch)
    {
        foreach (var (key, value) in patch)
            _desired[key] = value;

        Version++;
        return ComputeDelta();
    }

    public IReadOnlyDictionary<string, object?> UpdateReported(IReadOnlyDictionary<string, object?> patch)
    {
        foreach (var (key, value) in patch)
            _reported[key] = value;

        Version++;
        return ComputeDelta();
    }

    public IReadOnlyDictionary<string, object?> ComputeDelta()
    {
        var delta = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (key, desiredVal) in _desired)
        {
            if (!_reported.TryGetValue(key, out var reportedVal) || !Equals(reportedVal, desiredVal))
            {
                delta[key] = desiredVal;
            }
        }
        return delta;
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **MQTTnet (`MQTTnet.Extensions.ManagedClient`):** Индустриалният .NET клиент/брокер за MQTT 3.1.1 и 5.0 с вграден персистентен Store-and-Forward, автоматично пресвързване, TLS 1.3 с X.509 клиентски сертификати и Last Will.
* **Microsoft.Data.Sqlite (`PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL;`):** Вградена ACID база данни за локално съхранение върху Edge шлюзове (Linux ARM64 / Windows IoT) и MAUI мобилни приложения.
* **`System.Threading.Channels` (`BoundedChannelOptions`):** Високопроизводителни in-memory тръбопроводи с `BoundedChannelFullMode.DropOldest` за обработка на сензорни потоци с контролиран Backpressure.
* **Azure IoT Device Client (`Microsoft.Azure.Devices.Client`):** Официалният .NET SDK за работа с Azure IoT Hub, Device Twins (`Desired` / `Reported` properties), Direct Methods и Device Provisioning Service (DPS).

---

## 5. Unit Тестове (`xUnit`)

```csharp
using Xunit;

namespace DevLibrary.EdgeIoT.Patterns.Tests;

public sealed class EdgeIoTPatternsTests
{
    [Fact]
    public void HlcAndCrdts_MergeConcurrentOfflineUpdates_Deterministically()
    {
        var clockEdge1 = new HybridLogicalClock("edge-1");
        var clockEdge2 = new HybridLogicalClock("edge-2");

        // 1. LWW-Register: edge-2 записва по-късно (по HLC), сливането е комутативно
        var ts1 = clockEdge1.Now(currentWallMs: 1_000);
        var ts2 = clockEdge2.Now(currentWallMs: 1_005);

        var regA = new LwwRegister<string>("STANDBY", ts1);
        var regB = new LwwRegister<string>("ACTIVE", ts2);

        Assert.Equal("ACTIVE", regA.Merge(regB).Value);
        Assert.Equal("ACTIVE", regB.Merge(regA).Value);

        // 2. G-Counter: независимо броене на две офлайн устройства
        var c1 = new GCounter();
        c1.Increment("edge-1", 4);
        var c2 = new GCounter();
        c2.Increment("edge-2", 7);

        var mergedCounter = c1.Merge(c2);
        Assert.Equal(11, mergedCounter.Value);
        Assert.Equal(11, mergedCounter.Merge(c2).Value); // Идемпотентност

        // 3. OR-Set (Add-Wins): edge-1 трие стария елемент, edge-2 го добавя наново офлайн
        var set1 = new OrSet<string>();
        set1.Add("sensor-temp-01");
        var set2 = set1.Merge(new OrSet<string>());

        set1.Remove("sensor-temp-01");
        set2.Add("sensor-temp-01");

        var finalSet = set1.Merge(set2);
        Assert.Contains("sensor-temp-01", finalSet.Elements());
    }

    [Fact]
    public void BoundedStoreAndForwardBuffer_PrioritizesCriticalMessages()
    {
        var buf = new BoundedStoreAndForwardBuffer(maxItems: 3);

        buf.Enqueue(new EdgeOutboxMessage("m-1", "telemetry/temp", new Dictionary<string, object> { ["c"] = 22.1 }, Priority: 0));
        buf.Enqueue(new EdgeOutboxMessage("m-2", "alarms/overheat", new Dictionary<string, object> { ["c"] = 95.0 }, Priority: 1));
        buf.Enqueue(new EdgeOutboxMessage("m-3", "telemetry/temp", new Dictionary<string, object> { ["c"] = 22.3 }, Priority: 0));

        // При 4-то съобщение буферът е пълен -> изхвърля "m-1" (Priority 0), запазвайки алармата "m-2"
        buf.Enqueue(new EdgeOutboxMessage("m-4", "telemetry/temp", new Dictionary<string, object> { ["c"] = 22.5 }, Priority: 0));

        Assert.Equal(3, buf.Size);
        Assert.Equal(1, buf.DroppedCount);
        Assert.Equal(["m-2", "m-3", "m-4"], buf.PeekBatch(10).Select(m => m.MessageId).ToArray());

        // Потвърждаване (ACK) след възстановяване на връзката
        int acked = buf.AckBatch(new HashSet<string> { "m-2", "m-3" });
        Assert.Equal(2, acked);
        Assert.Equal(["m-4"], buf.PeekBatch(10).Select(m => m.MessageId).ToArray());
    }

    [Fact]
    public void DeviceShadow_ComputesAndClearsDelta()
    {
        var shadow = new DeviceShadow("hvac-room-101");

        var delta = shadow.UpdateDesired(new Dictionary<string, object?>
        {
            ["targetTemp"] = 21.5,
            ["fanMode"] = "AUTO"
        });
        Assert.Equal(21.5, delta["targetTemp"]);
        Assert.Equal("AUTO", delta["fanMode"]);

        var remaining = shadow.UpdateReported(new Dictionary<string, object?>
        {
            ["targetTemp"] = 21.5,
            ["fanMode"] = "AUTO"
        });
        Assert.Empty(remaining);
    }
}
```

---

[⬅️ Предишна](18-01-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-03-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

---

