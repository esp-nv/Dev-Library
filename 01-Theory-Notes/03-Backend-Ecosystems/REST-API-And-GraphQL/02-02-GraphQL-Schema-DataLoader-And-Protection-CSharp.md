[⬅️ Предишна](02-01-GraphQL-Schema-DataLoader-And-Protection-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-03-GraphQL-Schema-DataLoader-And-Protection-JavaScript.md)

---

# 🔷 02-02. GraphQL Schema, Resolvers, Batching (DataLoader) & Query Protection — C# / .NET

**Резюме:** Продукционна имплементация на ключовите GraphQL механизми в **C# / .NET 8+**. Покрива асинхронен **`AsyncDataLoader<TKey, TValue>`** с `TaskCompletionSource` и кратко micro-window coalescing + per-request кеширане за елиминиране на **проблема N+1**, **Query Depth & Complexity Guard (`QueryProtectionGuard`)**, интеграция с **HotChocolate (ChilliCream)** и изолирани **`xUnit`** тестове.

---

## 1. Асинхронен Batching `DataLoader` (`TaskCompletionSource`)

Обединява конкурентните `LoadAsync(key)` заявки в общ пакет, извиква еднократно `batchLoadFn(keys)` и разпределя резултатите към съответните `Task<TValue>` задачи:

```csharp
namespace DevLibrary.GraphQL;

public sealed class DataLoaderException(string message) : Exception(message);

public sealed class AsyncDataLoader<TKey, TValue> where TKey : notnull
{
    private sealed record BatchItem(TKey Key, TaskCompletionSource<TValue> Tcs);

    private readonly Func<IReadOnlyList<TKey>, CancellationToken, Task<IReadOnlyList<TValue>>> _batchLoadFn;
    private readonly int _maxBatchSize;
    private readonly TimeSpan _coalesceWindow;
    private readonly Dictionary<TKey, Task<TValue>> _cache = new();
    private readonly List<BatchItem> _queue = [];
    private readonly object _gate = new();
    private bool _dispatchScheduled;

    public AsyncDataLoader(
        Func<IReadOnlyList<TKey>, CancellationToken, Task<IReadOnlyList<TValue>>> batchLoadFn,
        int maxBatchSize = 100,
        TimeSpan? coalesceWindow = null)
    {
        if (maxBatchSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxBatchSize), "maxBatchSize трябва да бъде положително число.");

        _batchLoadFn = batchLoadFn ?? throw new ArgumentNullException(nameof(batchLoadFn));
        _maxBatchSize = maxBatchSize;
        _coalesceWindow = coalesceWindow ?? TimeSpan.FromMilliseconds(2);
    }

    public Task<TValue> LoadAsync(TKey key, CancellationToken cancellationToken = default)
    {
        bool shouldSchedule = false;
        Task<TValue> task;

        lock (_gate)
        {
            if (_cache.TryGetValue(key, out var cachedTask))
            {
                return cachedTask;
            }

            var tcs = new TaskCompletionSource<TValue>(TaskCreationOptions.RunContinuationsAsynchronously);
            task = tcs.Task;
            _cache[key] = task;
            _queue.Add(new BatchItem(key, tcs));

            if (!_dispatchScheduled)
            {
                _dispatchScheduled = true;
                shouldSchedule = true;
            }
        }

        if (shouldSchedule)
        {
            _ = DispatchAfterWindowAsync(cancellationToken);
        }

        return task;
    }

    public void Clear(TKey? key = default)
    {
        lock (_gate)
        {
            if (key is null)
                _cache.Clear();
            else
                _cache.Remove(key);
        }
    }

    private async Task DispatchAfterWindowAsync(CancellationToken cancellationToken)
    {
        if (_coalesceWindow > TimeSpan.Zero)
        {
            await Task.Delay(_coalesceWindow, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await Task.Yield();
        }

        List<BatchItem> batch;
        lock (_gate)
        {
            _dispatchScheduled = false;
            if (_queue.Count == 0)
                return;

            batch = new List<BatchItem>(_queue);
            _queue.Clear();
        }

        for (int offset = 0; offset < batch.Count; offset += _maxBatchSize)
        {
            int count = Math.Min(_maxBatchSize, batch.Count - offset);
            var chunk = batch.GetRange(offset, count);
            await ExecuteChunkAsync(chunk, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ExecuteChunkAsync(List<BatchItem> chunk, CancellationToken cancellationToken)
    {
        var keys = chunk.Select(x => x.Key).ToList();
        try
        {
            var values = await _batchLoadFn(keys, cancellationToken).ConfigureAwait(false);
            if (values.Count != keys.Count)
            {
                throw new DataLoaderException(
                    $"batchLoadFn върна {values.Count} елемента за {keys.Count} ключа.");
            }

            for (int i = 0; i < chunk.Count; i++)
            {
                chunk[i].Tcs.TrySetResult(values[i]);
            }
        }
        catch (Exception ex)
        {
            lock (_gate)
            {
                foreach (var item in chunk)
                {
                    _cache.Remove(item.Key);
                }
            }

            foreach (var item in chunk)
            {
                item.Tcs.TrySetException(ex);
            }
        }
    }
}
```

---

## 2. Защита от Дълбоки и Сложни Заявки (`QueryProtectionGuard`)

Обхожда селекционното дърво на GraphQL заявката преди изпълнение и отхвърля заявки, надвишаващи максималната дълбочина (`MaxDepth`) или ценовия бюджет (`MaxComplexity`):

```csharp
namespace DevLibrary.GraphQL;

public sealed record SelectionNode(
    string Name,
    IReadOnlyDictionary<string, object>? Arguments = null,
    IReadOnlyList<SelectionNode>? Children = null
);

public sealed class GraphQLSecurityException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class QueryProtectionGuard
{
    private readonly int _maxDepth;
    private readonly int _maxComplexity;
    private readonly IReadOnlyDictionary<string, int> _fieldWeights;
    private readonly IReadOnlyDictionary<string, string> _listMultipliers;

    public QueryProtectionGuard(
        int maxDepth = 6,
        int maxComplexity = 1000,
        IReadOnlyDictionary<string, int>? fieldWeights = null,
        IReadOnlyDictionary<string, string>? listMultipliers = null)
    {
        _maxDepth = maxDepth;
        _maxComplexity = maxComplexity;
        _fieldWeights = fieldWeights ?? new Dictionary<string, int>();
        _listMultipliers = listMultipliers ?? new Dictionary<string, string>();
    }

    public (int Depth, int Complexity) Validate(IEnumerable<SelectionNode> roots)
    {
        int maxSeenDepth = 0;
        int totalCost = 0;

        foreach (var root in roots)
        {
            var (depth, cost) = Inspect(root, currentDepth: 1);
            maxSeenDepth = Math.Max(maxSeenDepth, depth);
            totalCost += cost;
        }

        if (maxSeenDepth > _maxDepth)
        {
            throw new GraphQLSecurityException(
                "QUERY_MAX_DEPTH_EXCEEDED",
                $"Дълбочината на заявката ({maxSeenDepth}) надвишава лимита ({_maxDepth}).");
        }

        if (totalCost > _maxComplexity)
        {
            throw new GraphQLSecurityException(
                "QUERY_MAX_COMPLEXITY_EXCEEDED",
                $"Сложността на заявката ({totalCost}) надвишава бюджета ({_maxComplexity}).");
        }

        return (maxSeenDepth, totalCost);
    }

    private (int Depth, int Cost) Inspect(SelectionNode node, int currentDepth)
    {
        int baseWeight = _fieldWeights.TryGetValue(node.Name, out int w) ? w : 1;
        int multiplier = 1;

        if (_listMultipliers.TryGetValue(node.Name, out string? argName) &&
            node.Arguments is not null &&
            node.Arguments.TryGetValue(argName, out object? rawArg))
        {
            int parsed = Convert.ToInt32(rawArg);
            if (parsed > 0)
            {
                multiplier = parsed;
            }
        }

        if (node.Children is null || node.Children.Count == 0)
        {
            return (currentDepth, baseWeight);
        }

        int deepestBranch = currentDepth;
        int childrenCost = 0;

        foreach (var child in node.Children)
        {
            var (childDepth, childCost) = Inspect(child, currentDepth + 1);
            deepestBranch = Math.Max(deepestBranch, childDepth);
            childrenCost += childCost;
        }

        int nodeCost = baseWeight + (multiplier * childrenCost);
        return (deepestBranch, nodeCost);
    }
}
```

---

## 3. Продукционна Интеграция с HotChocolate (.NET 8+)

В **HotChocolate** DataLoader-ите са автоматично scoped към текущата заявка чрез базовия клас `BatchDataLoader<TKey, TValue>`, а защитата от дълбочина и сложност се конфигурира директно в `AddGraphQLServer()`:

```csharp
// Примерен скелет за HotChocolate (dotnet add package HotChocolate.AspNetCore)
using HotChocolate;
using HotChocolate.Execution.Configuration;
using GreenDonut;

namespace DevLibrary.GraphQL.Web;

public sealed record CustomerDto(string Id, string Email, string FullName);
public sealed record OrderDto(string Id, string CustomerId, decimal TotalAmount, string Currency);

public sealed class OrderQueries
{
    public IReadOnlyList<OrderDto> GetOrders() =>
    [
        new("ord-1", "cust-10", 49.90m, "EUR"),
        new("ord-2", "cust-20", 89.00m, "EUR"),
        new("ord-3", "cust-10", 15.50m, "EUR")
    ];
}

[ExtendObjectType(typeof(OrderDto))]
public sealed class OrderResolvers
{
    public async Task<CustomerDto?> GetCustomerAsync(
        [Parent] OrderDto order,
        CustomerBatchDataLoader loader,
        CancellationToken cancellationToken)
        => await loader.LoadAsync(order.CustomerId, cancellationToken);
}

public sealed class CustomerBatchDataLoader(
    IBatchScheduler batchScheduler,
    DataLoaderOptions? options = null)
    : BatchDataLoader<string, CustomerDto>(batchScheduler, options)
{
    protected override async Task<IReadOnlyDictionary<string, CustomerDto>> LoadBatchAsync(
        IReadOnlyList<string> keys,
        CancellationToken cancellationToken)
    {
        // Единствена SQL заявка: SELECT * FROM customers WHERE id = ANY(@keys)
        await Task.CompletedTask;
        return keys.Distinct().ToDictionary(
            id => id,
            id => new CustomerDto(id, \("{id}@example.com", \)"Client {id}")
        );
    }
}

// Регистрация в Program.cs:
// builder.Services
//     .AddGraphQLServer()
//     .AddQueryType<OrderQueries>()
//     .AddTypeExtension<OrderResolvers>()
//     .AddDataLoader<CustomerBatchDataLoader>()
//     .AddMaxExecutionDepthRule(6)
//     .ModifyCostOptions(o => { o.MaxFieldCost = 1000; o.EnforceCostLimits = true; });
```

---

## 4. Unit Тестове (`xUnit`)

```csharp
using Xunit;

namespace DevLibrary.GraphQL.Tests;

public sealed class GraphQLPrimitivesTests
{
    [Fact]
    public async Task AsyncDataLoader_BatchesConcurrentCalls_AndCachesPerRequest()
    {
        var batchCalls = new List<IReadOnlyList<string>>();

        var loader = new AsyncDataLoader<string, string?>(
            async (keys, _) =>
            {
                batchCalls.Add(keys);
                await Task.Yield();
                var db = new Dictionary<string, string>
                {
                    ["c1"] = "Иван Петров",
                    ["c2"] = "Мария Георгиева"
                };
                return keys.Select(k => db.GetValueOrDefault(k)).ToList();
            },
            maxBatchSize: 50,
            coalesceWindow: TimeSpan.FromMilliseconds(5)
        );

        // 4 паралелни заявки (2 уникални + 1 дубликат + 1 липсващ) -> 1 batch извикване с 3 ключа
        var results = await Task.WhenAll(
            loader.LoadAsync("c1"),
            loader.LoadAsync("c2"),
            loader.LoadAsync("c1"),
            loader.LoadAsync("missing")
        );

        Assert.Single(batchCalls);
        Assert.Equal(["c1", "c2", "missing"], batchCalls[0]);
        Assert.Equal("Иван Петров", results[0]);
        Assert.Equal("Мария Георгиева", results[1]);
        Assert.Equal("Иван Петров", results[2]);
        Assert.Null(results[3]);
    }

    [Fact]
    public void QueryProtectionGuard_RejectsExcessiveDepthAndComplexity()
    {
        var guard = new QueryProtectionGuard(
            maxDepth: 3,
            maxComplexity: 50,
            fieldWeights: new Dictionary<string, int> { ["orders"] = 5, ["customer"] = 2 },
            listMultipliers: new Dictionary<string, string> { ["orders"] = "first" }
        );

        // 1. Валидна заявка: дълбочина 3, цена = 5 + 5 * (1 + (2 + 1)) = 25 <= 50
        var validTree = new[]
        {
            new SelectionNode(
                Name: "orders",
                Arguments: new Dictionary<string, object> { ["first"] = 5 },
                Children:
                [
                    new SelectionNode("id"),
                    new SelectionNode("customer", Children: [new SelectionNode("email")])
                ])
        };

        var (depth, cost) = guard.Validate(validTree);
        Assert.Equal(3, depth);
        Assert.Equal(25, cost);

        // 2. Превишена дълбочина (4 > 3)
        var tooDeep = new[]
        {
            new SelectionNode("orders", Children:
            [
                new SelectionNode("customer", Children:
                [
                    new SelectionNode("orders", Children: [new SelectionNode("id")])
                ])
            ])
        };

        var depthEx = Assert.Throws<GraphQLSecurityException>(() => guard.Validate(tooDeep));
        Assert.Equal("QUERY_MAX_DEPTH_EXCEEDED", depthEx.Code);

        // 3. Превишена сложност: orders(first: 40) -> 5 + 40 * (1 + 2) = 125 > 50
        var tooExpensive = new[]
        {
            new SelectionNode(
                Name: "orders",
                Arguments: new Dictionary<string, object> { ["first"] = 40 },
                Children: [new SelectionNode("id"), new SelectionNode("customer")])
        };

        var costEx = Assert.Throws<GraphQLSecurityException>(() => guard.Validate(tooExpensive));
        Assert.Equal("QUERY_MAX_COMPLEXITY_EXCEEDED", costEx.Code);
    }
}
```

---

[⬅️ Предишна](02-01-GraphQL-Schema-DataLoader-And-Protection-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-03-GraphQL-Schema-DataLoader-And-Protection-JavaScript.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
