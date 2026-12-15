[⬅️ Предишна](09-01-Consensus-And-Distributed-Coordination-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-03-Consensus-And-Distributed-Coordination-JavaScript.md)

---

# 🔷 09-02. Consensus & Distributed Coordination — C# (.NET 8+)

**Резюме:** Продукционна имплементация на шаблоните за разпределена координация и консенсус в **C# / .NET 8+**. Покрива потокобезопасен **Distributed Lock Manager с Fencing Tokens** и **Fenced Storage Guard** (защита срещу Split-Brain при GC паузи чрез `TimeProvider`), неизменяем **VectorClock** с детекция на конкурентни конфликти ($V_A \parallel V_B$), асинхронен **Quorum Coordinator ($R + W > N$)** с автоматично прекратяване на бавните реплики чрез `CancellationTokenSource`, продукционни .NET инструменти (**`dotnet-etcd`**, **`DistributedLock` (Madelson)**, **`DotNext.Net.Cluster` (Raft)**) и изолирани **xUnit** тестове.

---

## 1. Distributed Lock с Fencing Tokens & Fenced Storage

Предотвратява повреда на данни при **Stop-the-World GC паузи**: координаторът издава монотонно нарастващ **Fencing Token** при всяко придобиване на Lease, а хранилището (`FencedKeyValueStore`) отхвърля всеки запис със стар токен (`FencingToken < LastSeenToken`):

```csharp
using System;
using System.Collections.Concurrent;

namespace DevLibrary.Consensus;

public sealed record Lease(string Resource, string Owner, long FencingToken, DateTimeOffset ExpiresAt);

public sealed class StaleFencingTokenException(string message) : Exception(message);

public sealed class FencedLockCoordinator
{
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, Lease> _leases = new();
    private readonly object _syncLock = new();
    private long _tokenSequence;

    public FencedLockCoordinator(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Lease? TryAcquire(string resource, string owner, TimeSpan ttl)
    {
        if (ttl <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(ttl), "TTL трябва да е > 0.");

        lock (_syncLock)
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            if (_leases.TryGetValue(resource, out var current) &&
                current.ExpiresAt > now &&
                current.Owner != owner)
            {
                return null;
            }

            long token = ++_tokenSequence;
            var lease = new Lease(resource, owner, token, now + ttl);
            _leases[resource] = lease;
            return lease;
        }
    }

    public bool Release(Lease lease)
    {
        lock (_syncLock)
        {
            if (_leases.TryGetValue(lease.Resource, out var current) &&
                current.FencingToken == lease.FencingToken)
            {
                return _leases.TryRemove(lease.Resource, out _);
            }
            return false;
        }
    }
}

public sealed class FencedKeyValueStore<T>
{
    private readonly ConcurrentDictionary<string, T> _data = new();
    private readonly ConcurrentDictionary<string, long> _highestToken = new();
    private readonly object _writeLock = new();

    public void Write(string key, T value, long fencingToken)
    {
        lock (_writeLock)
        {
            long lastToken = _highestToken.GetValueOrDefault(key, 0L);
            if (fencingToken < lastToken)
            {
                throw new StaleFencingTokenException(
                    $"Отхвърлен запис за '{key}': token {fencingToken} < lastSeen {lastToken}.");
            }

            _highestToken[key] = fencingToken;
            _data[key] = value;
        }
    }

    public T? Read(string key) => _data.GetValueOrDefault(key);
}
```

---

## 2. Vector Clock (Логически Часовник и Детекция на Конфликти)

Неизменяем (`immutable`) логически часовник за откриване на причинно-следствени връзки (**Happens-Before**) и конкурентни конфликтни записи ($V_A \parallel V_B$):

```csharp
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace DevLibrary.Consensus;

public enum CausalRelation
{
    Equal,
    Before,     // this -> other
    After,      // other -> this
    Concurrent  // Конфликт: нито един не доминира
}

public sealed class VectorClock
{
    private readonly ImmutableDictionary<string, long> _versions;

    public VectorClock(IDictionary<string, long>? versions = null)
    {
        _versions = versions is null
            ? ImmutableDictionary<string, long>.Empty
            : versions.ToImmutableDictionary();
    }

    public VectorClock Tick(string nodeId)
    {
        long next = _versions.GetValueOrDefault(nodeId, 0L) + 1L;
        return new VectorClock(_versions.SetItem(nodeId, next));
    }

    public VectorClock Merge(VectorClock other)
    {
        var builder = _versions.ToBuilder();
        foreach (var (node, ver) in other._versions)
        {
            long existing = builder.GetValueOrDefault(node, 0L);
            if (ver > existing)
            {
                builder[node] = ver;
            }
        }
        return new VectorClock(builder.ToImmutable());
    }

    public CausalRelation Compare(VectorClock other)
    {
        var allNodes = _versions.Keys.Union(other._versions.Keys);
        bool less = false;
        bool greater = false;

        foreach (string node in allNodes)
        {
            long v1 = _versions.GetValueOrDefault(node, 0L);
            long v2 = other._versions.GetValueOrDefault(node, 0L);
            if (v1 < v2) less = true;
            else if (v1 > v2) greater = true;
        }

        return (less, greater) switch
        {
            (false, false) => CausalRelation.Equal,
            (true, false) => CausalRelation.Before,
            (false, true) => CausalRelation.After,
            (true, true) => CausalRelation.Concurrent
        };
    }

    public IReadOnlyDictionary<string, long> Versions => _versions;
}
```

---

## 3. Асинхронен Quorum Coordinator ($R + W > N$)

Изпраща заявки паралелно към всички $N$ реплики и приключва веднага щом достигне $W$ (за запис) или $R$ (за четене) успешни отговора, като отменя останалите висящи задачи чрез linked `CancellationTokenSource`:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.Consensus;

public sealed record VersionedValue<T>(T Value, long Version);

public sealed class QuorumException(string message) : Exception(message);

public sealed class QuorumCoordinator<T>
{
    private readonly IReadOnlyList<string> _replicas;
    private readonly int _readQuorum;
    private readonly int _writeQuorum;

    public QuorumCoordinator(IEnumerable<string> replicas, int readQuorum, int writeQuorum)
    {
        _replicas = replicas.ToList();
        int n = _replicas.Count;

        if (n == 0 || readQuorum <= 0 || writeQuorum <= 0)
            throw new ArgumentOutOfRangeException(nameof(readQuorum), "Репликите и кворумите трябва да са > 0.");
        if (readQuorum > n || writeQuorum > n)
            throw new ArgumentOutOfRangeException(nameof(readQuorum), "Кворумът не може да надвишава N.");

        _readQuorum = readQuorum;
        _writeQuorum = writeQuorum;
    }

    public async Task<int> WriteAsync(
        string key,
        T value,
        long version,
        Func<string, string, VersionedValue<T>, CancellationToken, Task<bool>> writeFunc,
        CancellationToken ct = default)
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var payload = new VersionedValue<T>(value, version);

        var tasks = _replicas
            .Select(r => writeFunc(r, key, payload, linkedCts.Token))
            .ToList();

        int acks = 0;
        while (tasks.Count > 0)
        {
            var finished = await Task.WhenAny(tasks).ConfigureAwait(false);
            tasks.Remove(finished);

            try
            {
                if (await finished.ConfigureAwait(false))
                {
                    acks++;
                    if (acks >= _writeQuorum)
                    {
                        await linkedCts.CancelAsync().ConfigureAwait(false);
                        return acks;
                    }
                }
            }
            catch
            {
                // Игнорираме единичен срив на реплика, докато има шанс за кворум
            }
        }

        throw new QuorumException(\$"Неуспешен Write Quorum: получени {acks} от нужни {_writeQuorum}.");
    }

    public async Task<VersionedValue<T>?> ReadAsync(
        string key,
        Func<string, string, CancellationToken, Task<VersionedValue<T>?>> readFunc,
        CancellationToken ct = default)
    {
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var tasks = _replicas
            .Select(r => readFunc(r, key, linkedCts.Token))
            .ToList();

        var responses = new List<VersionedValue<T>?>();
        while (tasks.Count > 0)
        {
            var finished = await Task.WhenAny(tasks).ConfigureAwait(false);
            tasks.Remove(finished);

            try
            {
                var res = await finished.ConfigureAwait(false);
                responses.Add(res);
                if (responses.Count >= _readQuorum)
                {
                    await linkedCts.CancelAsync().ConfigureAwait(false);
                    return responses
                        .Where(r => r is not null)
                        .OrderByDescending(r => r!.Version)
                        .FirstOrDefault();
                }
            }
            catch
            {
                // Игнорираме грешка от отделна реплика
            }
        }

        throw new QuorumException(\$"Неуспешен Read Quorum: получени {responses.Count} от нужни {_readQuorum}.");
    }
}
```

---

## 4. Продукционни Инструменти в .NET 8+ Екосистемата

* **`DotNext.Net.Cluster`:** Пълна, високопроизводителна .NET имплементация на алгоритъма **Raft** (Leader Election, Log Replication, Snapshotting, Cluster Membership) върху TCP/HTTP/UDP, използвана за изграждане на клъстерни микросървиси без външни координатори.
* **`DistributedLock` (Madelson):** Златният стандарт в .NET за разпределено заключване с унифициран интерфейс `IDistributedLock` и поддръжка на **Redis**, **PostgreSQL (Advisory Locks)**, **SQL Server (`sp_getapplock`)**, **ZooKeeper** и **Azure Blob Leases**.
* **`dotnet-etcd`:** Официален gRPC клиент за **etcd v3** в .NET с поддръжка на Leases, Transactions (`Txn`) и Watch streams за конфигурация и Service Discovery.

---

## 5. Unit Тестове (`xUnit` + `FakeTimeProvider`)

```csharp
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DevLibrary.Consensus.Tests;

public sealed class ConsensusAndCoordinationTests
{
    [Fact]
    public void FencingToken_PreventsSplitBrain_AfterGcPause()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var coordinator = new FencedLockCoordinator(fakeTime);
        var storage = new FencedKeyValueStore<string>();

        // 1. Клиент А придобива lease за 10s и получава fencingToken = 1
        Lease? leaseA = coordinator.TryAcquire("account:99", "worker-A", TimeSpan.FromSeconds(10));
        Assert.NotNull(leaseA);
        Assert.Equal(1L, leaseA.FencingToken);

        // 2. Клиент А попада в 15s GC пауза -> lease изтича
        fakeTime.Advance(TimeSpan.FromSeconds(15));

        // 3. Клиент Б придобива нов lease и получава fencingToken = 2
        Lease? leaseB = coordinator.TryAcquire("account:99", "worker-B", TimeSpan.FromSeconds(10));
        Assert.NotNull(leaseB);
        Assert.Equal(2L, leaseB.FencingToken);

        // 4. Клиент Б записва успешно с token = 2
        storage.Write("account:99", "balance=500", leaseB.FencingToken);
        Assert.Equal("balance=500", storage.Read("account:99"));

        // 5. Клиент А се събужда и опитва да презапише със стария token = 1 -> отхвърлен!
        Assert.Throws<StaleFencingTokenException>(() =>
            storage.Write("account:99", "balance=0", leaseA.FencingToken));

        Assert.Equal("balance=500", storage.Read("account:99"));
    }

    [Fact]
    public void VectorClock_DetectsCausality_AndConcurrentConflicts()
    {
        var vcA = new VectorClock().Tick("node-1");
        var vcB = vcA.Tick("node-2");

        Assert.Equal(CausalRelation.Before, vcA.Compare(vcB));
        Assert.Equal(CausalRelation.After, vcB.Compare(vcA));

        // Два независими записа от vcA -> конкурентен конфликт!
        var branch1 = vcA.Tick("node-1"); // {node-1: 2}
        var branch2 = vcA.Tick("node-3"); // {node-1: 1, node-3: 1}

        Assert.Equal(CausalRelation.Concurrent, branch1.Compare(branch2));
        var merged = branch1.Merge(branch2).Tick("node-1");
        Assert.Equal(3L, merged.Versions["node-1"]);
        Assert.Equal(1L, merged.Versions["node-3"]);
    }

    [Fact]
    public async Task QuorumCoordinator_Succeeds_DespiteSlowOrFailedReplica()
    {
        var replicas = new[] { "replica-1", "replica-2", "replica-3" };
        var quorum = new QuorumCoordinator<string>(replicas, readQuorum: 2, writeQuorum: 2);

        var data = new ConcurrentDictionary<string, VersionedValue<string>>();

        Task<bool> MockWrite(string replica, string key, VersionedValue<string> val, CancellationToken ct)
        {
            if (replica == "replica-3")
                throw new InvalidOperationException("Replica 3 е недостъпна.");

            data[\$"{replica}:{key}"] = val;
            return Task.FromResult(true);
        }

        int acks = await quorum.WriteAsync("order:1", "PAID", version: 5, MockWrite);
        Assert.Equal(2, acks);

        // replica-1 има стара версия (v=3), а replica-2 има новата (v=5)
        data["replica-1:order:1"] = new VersionedValue<string>("PENDING", 3);

        async Task<VersionedValue<string>?> MockRead(string replica, string key, CancellationToken ct)
        {
            if (replica == "replica-3")
            {
                await Task.Delay(TimeSpan.FromSeconds(10), ct); // Бавна реплика, отменя се веднага щом имаме кворум
            }
            return data.GetValueOrDefault(\$"{replica}:{key}");
        }

        var result = await quorum.ReadAsync("order:1", MockRead);
        Assert.NotNull(result);
        Assert.Equal("PAID", result.Value);
        Assert.Equal(5L, result.Version);
    }
}
```

---

[⬅️ Предишна](09-01-Consensus-And-Distributed-Coordination-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-03-Consensus-And-Distributed-Coordination-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
