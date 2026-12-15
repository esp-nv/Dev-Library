[⬅️ Предишна](13-01-Data-Storage-And-Consistency-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-03-Data-Storage-And-Consistency-Patterns-JavaScript.md)

---

# 🔷 13-02. Data Storage & Consistency Patterns — C# (.NET 8+)

**Резюме:** Продукционна имплементация на ключовите шаблони за съхранение на данни, мащабиране и консистентност в **C# / .NET 8+**. Покрива **Optimistic Concurrency Control (OCC)** с версиониране и автоматичен retry при конфликт, **Consistent Hashing Ring с Virtual Nodes** (минимално преразпределение на ключове при добавяне/премахване на шард), **Orchestration Saga Engine с Compensating Actions** (устойчиви разпределени транзакции с обратно възстановяване при отказ), **Read-Your-Writes Replica Router** (базиран на LSN — Log Sequence Number), продукционни .NET инструменти (**EF Core Concurrency Tokens**, **Dapper**, **MassTransit Saga State Machines**, **Npgsql**) и **xUnit** тестове.

---

## 1. Optimistic Locking Store & Automatic Retry

Предотвратява загубени обновявания (**Lost Updates**) при паралелни модификации без тежки заключвания в базата данни, като проверява монотонно нарастващ `Version` номер:

```csharp
using System.Security.Cryptography;
using System.Text;

namespace DevLibrary.DataConsistency;

public sealed class OptimisticLockException(string message) : Exception(message);

public sealed record AccountRecord(string AccountId, long BalanceCents, int Version);

public sealed class OptimisticAccountStore
{
    private readonly Dictionary<string, AccountRecord> _records = new(StringComparer.Ordinal);
    private readonly object _syncLock = new();

    public Func<string, AccountRecord>? ReadInterceptor { get; set; }

    public AccountRecord CreateAccount(string accountId, long initialBalanceCents)
    {
        lock (_syncLock)
        {
            if (_records.ContainsKey(accountId))
                throw new InvalidOperationException($"Сметка {accountId} вече съществува.");

            var record = new AccountRecord(accountId, initialBalanceCents, Version: 1);
            _records[accountId] = record;
            return record;
        }
    }

    public AccountRecord Get(string accountId)
    {
        if (ReadInterceptor is not null)
            return ReadInterceptor(accountId);

        return GetInternal(accountId);
    }

    public AccountRecord GetInternal(string accountId)
    {
        lock (_syncLock)
        {
            if (!_records.TryGetValue(accountId, out var record))
                throw new KeyNotFoundException($"Сметка {accountId} не е намерена.");
            return record;
        }
    }

    public AccountRecord CompareAndSwapBalance(string accountId, int expectedVersion, long newBalanceCents)
    {
        lock (_syncLock)
        {
            if (!_records.TryGetValue(accountId, out var current))
                throw new KeyNotFoundException($"Сметка {accountId} не е намерена.");

            if (current.Version != expectedVersion)
                throw new OptimisticLockException(
                    $"Конфликт на версии за {accountId}: очаквана {expectedVersion}, текуща {current.Version}.");

            var updated = current with
            {
                BalanceCents = newBalanceCents,
                Version = current.Version + 1
            };
            _records[accountId] = updated;
            return updated;
        }
    }

    public AccountRecord WithdrawWithRetry(
        string accountId,
        long amountCents,
        int maxRetries = 5,
        Action<int>? onConflict = null)
    {
        if (amountCents <= 0)
            throw new ArgumentOutOfRangeException(nameof(amountCents), "Сумата трябва да е положителна.");

        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            var snapshot = Get(accountId);
            if (snapshot.BalanceCents < amountCents)
                throw new InvalidOperationException("Недостатъчна наличност.");

            try
            {
                return CompareAndSwapBalance(
                    accountId,
                    expectedVersion: snapshot.Version,
                    newBalanceCents: snapshot.BalanceCents - amountCents);
            }
            catch (OptimisticLockException)
            {
                onConflict?.Invoke(attempt);
                if (attempt == maxRetries)
                    throw;
            }
        }

        throw new OptimisticLockException("Превишен максимален брой опити при Optimistic Locking.");
    }
}
```

---

## 2. Consistent Hashing Ring с Virtual Nodes

Разпределя ключовете върху 32-битов хеш пръстен с виртуални възли (`vnodes`), гарантирайки равномерно натоварване и минимално преместване на данни при скалиране на шардовете:

```csharp
namespace DevLibrary.DataConsistency;

public sealed class ConsistentHashRing
{
    private readonly int _virtualNodesPerShard;
    private readonly List<uint> _ringHashes = [];
    private readonly Dictionary<uint, string> _hashToShard = [];
    private readonly HashSet<string> _shards = new(StringComparer.Ordinal);

    public ConsistentHashRing(int virtualNodesPerShard = 100)
    {
        if (virtualNodesPerShard <= 0)
            throw new ArgumentOutOfRangeException(nameof(virtualNodesPerShard), "Броят виртуални възли трябва да е > 0.");
        _virtualNodesPerShard = virtualNodesPerShard;
    }

    private static uint Hash32(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return BitConverter.ToUInt32(bytes, 0);
    }

    public void AddShard(string shardId)
    {
        if (!_shards.Add(shardId))
            return;

        for (var v = 0; v < _virtualNodesPerShard; v++)
        {
            var h = Hash32($"{shardId}#vnode-{v}");
            if (_hashToShard.TryAdd(h, shardId))
            {
                var idx = _ringHashes.BinarySearch(h);
                if (idx < 0)
                    _ringHashes.Insert(~idx, h);
            }
        }
    }

    public void RemoveShard(string shardId)
    {
        if (!_shards.Remove(shardId))
            return;

        for (var v = 0; v < _virtualNodesPerShard; v++)
        {
            var h = Hash32($"{shardId}#vnode-{v}");
            if (_hashToShard.TryGetValue(h, out var owner) && owner == shardId)
            {
                _hashToShard.Remove(h);
                var idx = _ringHashes.BinarySearch(h);
                if (idx >= 0)
                    _ringHashes.RemoveAt(idx);
            }
        }
    }

    public string GetShard(string key)
    {
        if (_ringHashes.Count == 0)
            throw new InvalidOperationException("Hash Ring е празен — няма регистрирани шардове.");

        var h = Hash32(key);
        var idx = _ringHashes.BinarySearch(h);
        if (idx < 0)
            idx = ~idx;
        if (idx == _ringHashes.Count)
            idx = 0;

        return _hashToShard[_ringHashes[idx]];
    }
}
```

---

## 3. Orchestration Saga Engine & Read-Your-Writes Replica Router

### 3.1. Orchestration Saga с Compensating Actions
Изпълнява поредица от асинхронни локални стъпки; при отказ на стъпка $k$ автоматично стартира компенсиращите действия $k-1 \dots 1$ в обратен ред:

```csharp
namespace DevLibrary.DataConsistency;

public sealed record SagaStep(
    string Name,
    Func<Dictionary<string, object>, CancellationToken, Task> Action,
    Func<Dictionary<string, object>, CancellationToken, Task> Compensate);

public sealed record SagaExecutionResult(
    bool Succeeded,
    string? FailedStep = null,
    string? ErrorMessage = null,
    IReadOnlyList<string>? CompensatedSteps = null);

public sealed class SagaOrchestrator(IReadOnlyList<SagaStep> steps)
{
    public async Task<SagaExecutionResult> ExecuteAsync(
        Dictionary<string, object> context,
        CancellationToken ct = default)
    {
        var completed = new List<SagaStep>();
        foreach (var step in steps)
        {
            try
            {
                await step.Action(context, ct).ConfigureAwait(false);
                completed.Add(step);
            }
            catch (Exception ex)
            {
                var compensated = new List<string>();
                for (var i = completed.Count - 1; i >= 0; i--)
                {
                    await completed[i].Compensate(context, ct).ConfigureAwait(false);
                    compensated.Add(completed[i].Name);
                }

                return new SagaExecutionResult(
                    Succeeded: false,
                    FailedStep: step.Name,
                    ErrorMessage: ex.Message,
                    CompensatedSteps: compensated);
            }
        }

        return new SagaExecutionResult(Succeeded: true, CompensatedSteps: []);
    }
}
```

### 3.2. Read-Your-Writes Replica Router (LSN Tracking)
Избира само реплики, чийто `ReplayLsn >= minRequiredLsn`, а при изоставане на всички реплики пренасочва заявката към Primary възела:

```csharp
namespace DevLibrary.DataConsistency;

public sealed record DatabaseNode(string NodeId, bool IsPrimary, long ReplayLsn);

public sealed class ReadYourWritesRouter(DatabaseNode primary, IReadOnlyList<DatabaseNode> replicas)
{
    private int _rrIndex;

    public DatabaseNode RouteRead(long minRequiredLsn)
    {
        var eligible = replicas.Where(r => r.ReplayLsn >= minRequiredLsn).ToList();
        if (eligible.Count == 0)
            return primary;

        var idx = Interlocked.Increment(ref _rrIndex);
        return eligible[(idx & int.MaxValue) % eligible.Count];
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **Entity Framework Core (`[Timestamp]` / `IsConcurrencyToken()`):** Вградена поддръжка на **Optimistic Concurrency Control**, генерираща `WHERE Id = @p0 AND RowVersion = @p1` и хвърляща `DbUpdateConcurrencyException` при конфликт.
* **MassTransit Automatonymous (Saga State Machines):** Индустриален стандарт за **Orchestration Sagas** в .NET с автоматично персистиране на състоянието на сагата в PostgreSQL/SQL Server/Redis и управление на компенсиращи събития и timeouts.
* **Npgsql (PostgreSQL .NET Data Provider):** Поддържа нативно четене на `pg_current_wal_lsn()` и `pg_last_wal_replay_lsn()` чрез `NpgsqlLogSequenceNumber` за прецизен **Read-Your-Writes** рутинг между Primary и Read Replicas.

---

## 5. Unit Тестове (`xUnit`)

```csharp
using Xunit;

namespace DevLibrary.DataConsistency.Tests;

public sealed class DataConsistencyPatternsTests
{
    [Fact]
    public void OptimisticLocking_DetectsStaleVersionAndRetries()
    {
        var store = new OptimisticAccountStore();
        store.CreateAccount("acc-1", initialBalanceCents: 10_000);

        // Директен CAS с остаряла версия -> OptimisticLockException
        Assert.Throws<OptimisticLockException>(() =>
            store.CompareAndSwapBalance("acc-1", expectedVersion: 99, newBalanceCents: 5_000));

        // Симулираме конкурентно теглене от друг процес при първия опит
        var conflicts = new List<int>();
        var raceInjected = false;
        store.ReadInterceptor = id =>
        {
            var snap = store.GetInternal(id);
            if (!raceInjected)
            {
                raceInjected = true;
                store.CompareAndSwapBalance(id, snap.Version, snap.BalanceCents - 1_000);
            }
            return snap;
        };

        var finalRecord = store.WithdrawWithRetry("acc-1", amountCents: 2_500, onConflict: conflicts.Add);

        Assert.Equal([1], conflicts);
        Assert.Equal(6_500, finalRecord.BalanceCents);
        Assert.Equal(3, finalRecord.Version);
    }

    [Fact]
    public void ConsistentHashRing_MinimizesKeyMovementOnScaleOut()
    {
        var ring = new ConsistentHashRing(virtualNodesPerShard: 150);
        ring.AddShard("shard-a");
        ring.AddShard("shard-b");
        ring.AddShard("shard-c");

        var keys = Enumerable.Range(0, 1_000).Select(i => \$"user:{i}").ToList();
        var before = keys.ToDictionary(k => k, k => ring.GetShard(k));

        ring.AddShard("shard-d");
        var moved = keys.Count(k => before[k] != ring.GetShard(k));

        Assert.InRange(moved, 150, 350);
    }

    [Fact]
    public async Task SagaOrchestrator_CompensatesInReverseOrderOnFailure()
    {
        var log = new List<string>();
        var steps = new List<SagaStep>
        {
            new("CreateOrder",
                (_, _) => { log.Add("T1:CreateOrder"); return Task.CompletedTask; },
                (_, _) => { log.Add("C1:CancelOrder"); return Task.CompletedTask; }),
            new("ReserveInventory",
                (_, _) => { log.Add("T2:ReserveInventory"); return Task.CompletedTask; },
                (_, _) => { log.Add("C2:ReleaseInventory"); return Task.CompletedTask; }),
            new("ChargePayment",
                (_, _) => throw new InvalidOperationException("Insufficient funds"),
                (_, _) => { log.Add("C3:RefundPayment"); return Task.CompletedTask; })
        };

        var result = await new SagaOrchestrator(steps).ExecuteAsync([]);

        Assert.False(result.Succeeded);
        Assert.Equal("ChargePayment", result.FailedStep);
        Assert.Equal(["ReserveInventory", "CreateOrder"], result.CompensatedSteps);
        Assert.Equal(["T1:CreateOrder", "T2:ReserveInventory", "C2:ReleaseInventory", "C1:CancelOrder"], log);
    }

    [Fact]
    public void ReadYourWritesRouter_FallsBackToPrimaryWhenReplicasLag()
    {
        var primary = new DatabaseNode("pg-primary", IsPrimary: true, ReplayLsn: 500);
        var rep1 = new DatabaseNode("pg-rep-1", IsPrimary: false, ReplayLsn: 480);
        var rep2 = new DatabaseNode("pg-rep-2", IsPrimary: false, ReplayLsn: 500);

        var router = new ReadYourWritesRouter(primary, [rep1, rep2]);

        Assert.Equal("pg-rep-2", router.RouteRead(minRequiredLsn: 495).NodeId);
        Assert.Equal("pg-primary", router.RouteRead(minRequiredLsn: 505).NodeId);
    }
}
```

---

[⬅️ Предишна](13-01-Data-Storage-And-Consistency-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-03-Data-Storage-And-Consistency-Patterns-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
