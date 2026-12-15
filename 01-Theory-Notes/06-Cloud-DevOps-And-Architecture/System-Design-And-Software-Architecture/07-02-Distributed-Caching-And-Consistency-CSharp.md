[⬅️ Предишна](07-01-Distributed-Caching-And-Consistency-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-03-Distributed-Caching-And-Consistency-JavaScript.md)

---

# 🔷 07-02. Distributed Caching & Consistency — C# (.NET 8+)

**Резюме:** Продукционна имплементация на шаблоните за разпределено кеширане и съгласуваност в **C# / .NET 8+**. Покрива потокобезопасен **Cache-Aside с TTL Jitter** (защита от Cache Avalanche) и **Negative Caching** (защита от Cache Penetration) с .NET 8 `TimeProvider`, асинхронен **Singleflight / Request Coalescing** (защита от Cache Stampede чрез `ConcurrentDictionary<string, Lazy<Task<T>>>`), **Consistent Hashing Ring с Virtual Nodes** за шардиране на кеш сървъри, модерни .NET 8/9 инструменти (**`HybridCache`**, **StackExchange.Redis**, **FusionCache**) и изолирани **xUnit** тестове.

---

## 1. Cache-Aside с TTL Jitter & Negative Caching

За да предотвратим **Cache Avalanche** (едновременно изтичане на хиляди ключове) и **Cache Penetration** (заявки за несъществуващи ID-та, които удрят директно БД), добавяме случаен **TTL Jitter** и специален маркер `NullSentinel` с кратък TTL:

```csharp
using System;
using System.Collections.Concurrent;

namespace DevLibrary.Caching;

public sealed class ResilientCacheAside<T> where T : class
{
    private static readonly object NullSentinel = new();

    private sealed record CacheEntry(object Value, DateTimeOffset ExpiresAt);

    private readonly TimeSpan _baseTtl;
    private readonly TimeSpan _jitterMax;
    private readonly TimeSpan _nullTtl;
    private readonly TimeProvider _timeProvider;
    private readonly Func<double> _randomDouble;
    private readonly ConcurrentDictionary<string, CacheEntry> _store = new();

    public ResilientCacheAside(
        TimeSpan? baseTtl = null,
        TimeSpan? jitterMax = null,
        TimeSpan? nullTtl = null,
        TimeProvider? timeProvider = null,
        Func<double>? randomDouble = null)
    {
        _baseTtl = baseTtl ?? TimeSpan.FromSeconds(60);
        _jitterMax = jitterMax ?? TimeSpan.FromSeconds(10);
        _nullTtl = nullTtl ?? TimeSpan.FromSeconds(15);
        _timeProvider = timeProvider ?? TimeProvider.System;
        _randomDouble = randomDouble ?? (() => Random.Shared.NextDouble());
    }

    public T? GetOrLoad(string key, Func<string, T?> loader)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        if (_store.TryGetValue(key, out var entry) && entry.ExpiresAt > now)
        {
            return ReferenceEquals(entry.Value, NullSentinel) ? null : (T)entry.Value;
        }

        // Cache Miss или изтекъл TTL -> зареждаме от БД
        T? loaded = loader(key);
        if (loaded is null)
        {
            // Negative Caching: предпазва БД от повторни заявки за липсващ ключ
            _store[key] = new CacheEntry(NullSentinel, now + _nullTtl);
            return null;
        }

        double jitterMs = _randomDouble() * _jitterMax.TotalMilliseconds;
        TimeSpan effectiveTtl = _baseTtl + TimeSpan.FromMilliseconds(jitterMs);
        _store[key] = new CacheEntry(loaded, now + effectiveTtl);
        return loaded;
    }

    public void Invalidate(string key)
    {
        _store.TryRemove(key, out _);
    }
}
```

---

## 2. Singleflight / Request Coalescing (Защита от Cache Stampede)

Използва `ConcurrentDictionary<string, Lazy<Task<T>>>`, за да гарантира, че при 500 паралелни заявки за един и същ горещ ключ операцията `loader` се изпълнява **само веднъж**, а всички останали задачи споделят същия `Task<T>`:

```csharp
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.Caching;

public sealed class AsyncSingleflight<T>
{
    private readonly ConcurrentDictionary<string, Lazy<Task<T>>> _inFlight = new();

    public async Task<T> DoAsync(string key, Func<CancellationToken, Task<T>> loader, CancellationToken ct = default)
    {
        var lazyTask = _inFlight.GetOrAdd(
            key,
            _ => new Lazy<Task<T>>(() => ExecuteAndCleanupAsync(key, loader, ct), LazyThreadSafetyMode.ExecutionAndPublication));

        return await lazyTask.Value.ConfigureAwait(false);
    }

    private async Task<T> ExecuteAndCleanupAsync(
        string key,
        Func<CancellationToken, Task<T>> loader,
        CancellationToken ct)
    {
        try
        {
            return await loader(ct).ConfigureAwait(false);
        }
        finally
        {
            _inFlight.TryRemove(key, out _);
        }
    }
}
```

---

## 3. Consistent Hashing Ring с Virtual Nodes

Разпределя ключовете върху 32-битов логически пръстен. При добавяне или премахване на кеш сървър се преместват само $\approx 1/N$ от ключовете:

```csharp
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DevLibrary.Caching;

public sealed class ConsistentHashRing
{
    private readonly int _virtualNodes;
    private readonly Dictionary<uint, string> _ring = new();
    private uint[] _sortedHashes = [];
    private readonly object _syncLock = new();

    public ConsistentHashRing(int virtualNodes = 100)
    {
        if (virtualNodes <= 0)
            throw new ArgumentOutOfRangeException(nameof(virtualNodes), "virtualNodes трябва да е > 0.");
        _virtualNodes = virtualNodes;
    }

    private static uint ComputeHash(string value)
    {
        byte[] digest = MD5.HashData(Encoding.UTF8.GetBytes(value));
        return BinaryPrimitives.ReadUInt32BigEndian(digest);
    }

    public void AddNode(string node)
    {
        lock (_syncLock)
        {
            for (int i = 0; i < _virtualNodes; i++)
            {
                uint hash = ComputeHash($"{node}#vn{i}");
                _ring.TryAdd(hash, node);
            }
            _sortedHashes = _ring.Keys.Order().ToArray();
        }
    }

    public void RemoveNode(string node)
    {
        lock (_syncLock)
        {
            var keysToRemove = _ring.Where(kv => kv.Value == node).Select(kv => kv.Key).ToList();
            foreach (uint key in keysToRemove)
            {
                _ring.Remove(key);
            }
            _sortedHashes = _ring.Keys.Order().ToArray();
        }
    }

    public string GetNode(string key)
    {
        lock (_syncLock)
        {
            if (_sortedHashes.Length == 0)
                throw new InvalidOperationException("Няма налични възли в пръстена.");

            uint keyHash = ComputeHash(key);
            int idx = Array.BinarySearch(_sortedHashes, keyHash);
            if (idx < 0)
            {
                idx = ~idx;
            }
            if (idx == _sortedHashes.Length)
            {
                idx = 0;
            }
            return _ring[_sortedHashes[idx]];
        }
    }
}
```

---

## 4. Продукционни Инструменти в .NET 8/9+ Екосистемата

* **`Microsoft.Extensions.Caching.Hybrid` (`HybridCache`):** Модерният официален API на Microsoft (.NET 9+), който комбинира **L1 (in-memory) + L2 (Redis)** кеш и има **вградена защита от Cache Stampede** (`GetOrCreateAsync`), така че паралелните заявки за един и същ ключ да не удрят базата данни едновременно.
* **FusionCache:** Изключително популярна .NET библиотека с поддръжка на **Fail-Safe** (връща остарял запис от кеша, ако базата данни се срине), **Soft/Hard Timeouts**, **Eager Refresh** и **Backplane** (синхронизиране на инвалидирането между няколко сървъра чрез Redis Pub/Sub).
* **StackExchange.Redis:** Основният високопроизводителен .NET клиент за Redis/Valkey с поддръжка на Redis Cluster, Lua скриптове (`LuaScript.Prepare`) и pipelining.

---

## 5. Unit Тестове (`xUnit` + `FakeTimeProvider`)

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DevLibrary.Caching.Tests;

public sealed class DistributedCachingTests
{
    [Fact]
    public void CacheAside_AppliesJitter_AndNegativeCaching()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        int dbCalls = 0;

        string? FakeDb(string key)
        {
            dbCalls++;
            return key == "user:1" ? "user-profile-data" : null;
        }

        var cache = new ResilientCacheAside<string>(
            baseTtl: TimeSpan.FromSeconds(60),
            jitterMax: TimeSpan.FromSeconds(10),
            nullTtl: TimeSpan.FromSeconds(15),
            timeProvider: fakeTime,
            randomDouble: () => 0.5); // Детерминистичен jitter +5s -> общ TTL = 65s

        // 1. Съществуващ ключ -> зарежда се веднъж и важи 65 секунди
        Assert.Equal("user-profile-data", cache.GetOrLoad("user:1", FakeDb));
        Assert.Equal("user-profile-data", cache.GetOrLoad("user:1", FakeDb));
        Assert.Equal(1, dbCalls);

        fakeTime.Advance(TimeSpan.FromSeconds(61)); // Все още валиден заради +5s jitter
        Assert.Equal("user-profile-data", cache.GetOrLoad("user:1", FakeDb));
        Assert.Equal(1, dbCalls);

        fakeTime.Advance(TimeSpan.FromSeconds(5)); // Изтекъл (66s > 65s)
        Assert.Equal("user-profile-data", cache.GetOrLoad("user:1", FakeDb));
        Assert.Equal(2, dbCalls);

        // 2. Несъществуващ ключ -> Negative Caching за 15 секунди
        Assert.Null(cache.GetOrLoad("user:999", FakeDb));
        Assert.Null(cache.GetOrLoad("user:999", FakeDb));
        Assert.Equal(3, dbCalls);
    }

    [Fact]
    public async Task Singleflight_CoalescesConcurrentRequests()
    {
        var sf = new AsyncSingleflight<string>();
        int dbLoads = 0;

        async Task<string> SlowDbQuery(CancellationToken ct)
        {
            Interlocked.Increment(ref dbLoads);
            await Task.Delay(25, ct);
            return "computed-value";
        }

        var tasks = Enumerable.Range(0, 20)
            .Select(_ => sf.DoAsync("hot-key", SlowDbQuery))
            .ToArray();

        string[] results = await Task.WhenAll(tasks);

        Assert.Equal(1, dbLoads);
        Assert.All(results, r => Assert.Equal("computed-value", r));
    }

    [Fact]
    public void ConsistentHashing_MinimizesKeyRemapping()
    {
        var ring = new ConsistentHashRing(virtualNodes: 150);
        ring.AddNode("redis-node-1");
        ring.AddNode("redis-node-2");
        ring.AddNode("redis-node-3");

        var keys = Enumerable.Range(0, 1000).Select(i => \$"session:{i}").ToList();
        var before = keys.ToDictionary(k => k, k => ring.GetNode(k));

        // Добавяме 4-ти възел -> очакваме ~25% преразпределени ключове
        ring.AddNode("redis-node-4");
        var after = keys.ToDictionary(k => k, k => ring.GetNode(k));

        int moved = keys.Count(k => before[k] != after[k]);
        Assert.InRange(moved, 150, 350);
    }
}
```

---

[⬅️ Предишна](07-01-Distributed-Caching-And-Consistency-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-03-Distributed-Caching-And-Consistency-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

