[⬅️ Предишна](05-01-Resilience-And-Distributed-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-03-Resilience-And-Distributed-Patterns-JavaScript.md)

---

# 🔷 05-02. Resilience & Distributed Patterns — C# (.NET 8+)

**Резюме:** Продукционна имплементация на шаблоните за устойчивост и разпределени системи в **C# / .NET 8+**. Покрива асинхронен **Retry с Exponential Backoff & Full Jitter**, потокобезопасен **Circuit Breaker State Machine** (`Closed`, `Open`, `HalfOpen`) с `TimeProvider` за лесно тестване, **Idempotent Payment Handler**, **Transactional Outbox Pattern + Relay Worker**, модерните .NET инструменти (**Polly v8**, `Microsoft.Extensions.Http.Resilience`, **MassTransit**) и изолирани **xUnit** тестове.

---

## 1. Retry с Exponential Backoff & Full Jitter

Асинхронен помощник, който повтаря операцията **само при временни грешки** (`TransientException`), изчислява експоненциално нарастващо забавяне и прилага **Full Jitter** (`Random.Shared`), за да предотврати синхронизирани пикове от заявки:

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.Resilience;

public sealed class TransientException(string message, Exception? inner = null)
    : Exception(message, inner);

public static class ResilienceRetry
{
    public static async Task<T> ExecuteWithJitterAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        int maxAttempts = 3,
        TimeSpan? baseDelay = null,
        TimeSpan? maxDelay = null,
        CancellationToken cancellationToken = default)
    {
        var initialDelay = baseDelay ?? TimeSpan.FromMilliseconds(100);
        var ceilingDelay = maxDelay ?? TimeSpan.FromSeconds(5);
        int attempt = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return await operation(cancellationToken).ConfigureAwait(false);
            }
            catch (TransientException) when (++attempt < maxAttempts)
            {
                double expMs = Math.Min(
                    ceilingDelay.TotalMilliseconds,
                    initialDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));

                // Full Jitter: random(0, expMs)
                double jitterMs = Random.Shared.NextDouble() * expMs;
                await Task.Delay(TimeSpan.FromMilliseconds(jitterMs), cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }
}
```

---

## 2. Thread-Safe Circuit Breaker State Machine

Потокобезопасна имплементация на **Circuit Breaker**, използваща .NET 8 `TimeProvider` (което позволява детерминистично тестване на времето с `FakeTimeProvider`, без `Task.Delay`):

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.Resilience;

public enum CircuitState
{
    Closed,
    Open,
    HalfOpen
}

public sealed class CircuitOpenException(string message) : Exception(message);

public sealed class CircuitBreaker
{
    private readonly int _failureThreshold;
    private readonly TimeSpan _recoveryTimeout;
    private readonly TimeProvider _timeProvider;
    private readonly object _syncLock = new();

    private CircuitState _state = CircuitState.Closed;
    private int _failureCount;
    private DateTimeOffset? _openedAt;

    public CircuitBreaker(
        int failureThreshold = 3,
        TimeSpan? recoveryTimeout = null,
        TimeProvider? timeProvider = null)
    {
        _failureThreshold = failureThreshold;
        _recoveryTimeout = recoveryTimeout ?? TimeSpan.FromSeconds(10);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public CircuitState State
    {
        get
        {
            lock (_syncLock)
            {
                if (_state == CircuitState.Open &&
                    _openedAt.HasValue &&
                    (_timeProvider.GetUtcNow() - _openedAt.Value) >= _recoveryTimeout)
                {
                    _state = CircuitState.HalfOpen;
                }

                return _state;
            }
        }
    }

    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        if (State == CircuitState.Open)
        {
            throw new CircuitOpenException("Circuit Breaker е OPEN. Заявката е отхвърлена веднага.");
        }

        try
        {
            var result = await action(cancellationToken).ConfigureAwait(false);
            OnSuccess();
            return result;
        }
        catch
        {
            OnFailure();
            throw;
        }
    }

    private void OnSuccess()
    {
        lock (_syncLock)
        {
            _failureCount = 0;
            _state = CircuitState.Closed;
            _openedAt = null;
        }
    }

    private void OnFailure()
    {
        lock (_syncLock)
        {
            _failureCount++;
            if (_state == CircuitState.HalfOpen || _failureCount >= _failureThreshold)
            {
                _state = CircuitState.Open;
                _openedAt = _timeProvider.GetUtcNow();
            }
        }
    }
}
```

---

## 3. Idempotency Key Handler (Защита от дублирани команди)

Гарантира, че повторна заявка със същия `Idempotency-Key` връща директно резултата от първото изпълнение, без повторно таксуване:

```csharp
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.Resilience;

public sealed record PaymentResponse(string TransactionId, string Status, decimal Amount);

public sealed class IdempotentPaymentProcessor(
    Func<string, decimal, CancellationToken, Task<string>> chargeGateway)
{
    private readonly ConcurrentDictionary<string, PaymentResponse> _processedKeys = new();

    public async Task<PaymentResponse> ProcessPaymentAsync(
        string idempotencyKey,
        string orderId,
        decimal amount,
        CancellationToken cancellationToken = default)
    {
        if (_processedKeys.TryGetValue(idempotencyKey, out var cachedResponse))
        {
            return cachedResponse;
        }

        string transactionId = await chargeGateway(orderId, amount, cancellationToken)
            .ConfigureAwait(false);

        var response = new PaymentResponse(transactionId, "CAPTURED", amount);
        return _processedKeys.GetOrAdd(idempotencyKey, response);
    }
}
```

---

## 4. Transactional Outbox Pattern + Relay Worker

Решава **Dual-Write проблема**, като записва бизнес обекта (`Order`) и Outbox записа в една и съща транзакция, а фонов worker публикува съобщенията към Message Broker:

```csharp
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.Resilience;

public sealed class OutboxMessage
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string EventType { get; init; }
    public required string Payload { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public bool Published { get; set; }
}

public sealed record OrderRecord(string OrderId, decimal Total, string Status);

public sealed class InMemoryTransactionalStore
{
    public ConcurrentDictionary<string, OrderRecord> Orders { get; } = new();
    public List<OutboxMessage> Outbox { get; } = [];

    public void CreateOrderWithOutbox(string orderId, decimal total)
    {
        // В EF Core двата записа са в един DbContext.SaveChangesAsync() / BeginTransactionAsync()
        Orders[orderId] = new OrderRecord(orderId, total, "CREATED");
        Outbox.Add(new OutboxMessage
        {
            EventType = "OrderCreated",
            Payload = JsonSerializer.Serialize(new { OrderId = orderId, Total = total })
        });
    }
}

public sealed class OutboxRelayWorker(
    InMemoryTransactionalStore store,
    Func<Guid, string, string, CancellationToken, Task> publishToBroker)
{
    public async Task<int> PublishPendingAsync(CancellationToken cancellationToken = default)
    {
        int sentCount = 0;

        foreach (var message in store.Outbox.Where(m => !m.Published))
        {
            await publishToBroker(message.Id, message.EventType, message.Payload, cancellationToken)
                .ConfigureAwait(false);

            message.Published = true;
            sentCount++;
        }

        return sentCount;
    }
}
```

---

## 5. Продукционни .NET Инструменти и Unit Тестове (`xUnit`)

### Модерни библиотеки в .NET 8+ екосистемата:
* **Polly v8 & `Microsoft.Extensions.Http.Resilience`:** Стандартът в .NET за изграждане на `ResiliencePipeline` (комбинира Timeout, Retry with Jitter, Circuit Breaker и Hedging с минимални алокации).
* **MassTransit (EF Core Transactional Outbox):** Осигурява вграден Transactional Outbox и Inbox (дедупликация на входящи съобщения) върху PostgreSQL, SQL Server и MongoDB.
* **Wolverine:** Алтернативен .NET framework с вграден персистентен Outbox и локални опашки.

### Unit Тестове (`xUnit` + `FakeTimeProvider`):

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DevLibrary.Resilience.Tests;

public sealed class ResiliencePatternsTests
{
    [Fact]
    public async Task CircuitBreaker_Transitions_Closed_Open_HalfOpen_Closed()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
## 5. Продукционни .NET Инструменти и Unit Тестове (`xUnit`)

### Модерни библиотеки в .NET 8+ екосистемата:
* **Polly v8 & `Microsoft.Extensions.Http.Resilience`:** Стандартът в .NET за изграждане на `ResiliencePipeline` (комбинира Timeout, Retry with Jitter, Circuit Breaker и Hedging с минимални алокации).
* **MassTransit (EF Core Transactional Outbox):** Осигурява вграден Transactional Outbox и Inbox (дедупликация на входящи съобщения) върху PostgreSQL, SQL Server и MongoDB.
* **Wolverine:** Алтернативен .NET framework с вграден персистентен Outbox и локални опашки.

### Unit Тестове (`xUnit` + `FakeTimeProvider`):

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DevLibrary.Resilience.Tests;

public sealed class ResiliencePatternsTests
{
    [Fact]
    public async Task CircuitBreaker_Transitions_Closed_Open_HalfOpen_Closed()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));

        var cb = new CircuitBreaker(
            failureThreshold: 2,
            recoveryTimeout: TimeSpan.FromSeconds(30),
            timeProvider: fakeTime);

        static Task<string> FailingOperation(CancellationToken _) =>
            Task.FromException<string>(new TransientException("Downstream 503"));

        // 1-ва и 2-ра грешка -> отварят веригата
        await Assert.ThrowsAsync<TransientException>(() => cb.ExecuteAsync(FailingOperation));
        Assert.Equal(CircuitState.Closed, cb.State);

        await Assert.ThrowsAsync<TransientException>(() => cb.ExecuteAsync(FailingOperation));
        Assert.Equal(CircuitState.Open, cb.State);

        // Докато е OPEN -> Fail Fast без да изпълнява делегата
        await Assert.ThrowsAsync<CircuitOpenException>(() =>
            cb.ExecuteAsync(_ => Task.FromResult("Should not run")));

        // Превъртаме времето с 30 секунди -> HalfOpen -> при успех се затваря
        fakeTime.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(CircuitState.HalfOpen, cb.State);

        string result = await cb.ExecuteAsync(_ => Task.FromResult("OK"));
        Assert.Equal("OK", result);
        Assert.Equal(CircuitState.Closed, cb.State);
    }

    [Fact]
    public async Task IdempotentPaymentProcessor_PreventsDuplicateCharge()
    {
        int gatewayCalls = 0;

        var processor = new IdempotentPaymentProcessor((_, _, _) =>
        {
            int callNumber = Interlocked.Increment(ref gatewayCalls);
            return Task.FromResult(\$"TX-{callNumber}");
        });

        var first = await processor.ProcessPaymentAsync("idem-key-99", "ORD-10", 49.90m);
        var second = await processor.ProcessPaymentAsync("idem-key-99", "ORD-10", 49.90m);

        Assert.Equal(1, gatewayCalls);
        Assert.Equal(first, second);
        Assert.Equal("TX-1", second.TransactionId);
    }

    [Fact]
    public async Task OutboxRelayWorker_PublishesPendingMessagesOnce()
    {
        var store = new InMemoryTransactionalStore();
        var published = new List<(Guid Id, string EventType, string Payload)>();

        store.CreateOrderWithOutbox("ORD-77", 220.00m);

        var relay = new OutboxRelayWorker(store, (id, type, payload, _) =>
        {
            published.Add((id, type, payload));
            return Task.CompletedTask;
        });

        int firstRun = await relay.PublishPendingAsync();
        int secondRun = await relay.PublishPendingAsync();

        Assert.Equal(1, firstRun);
        Assert.Equal(0, secondRun);
        Assert.Single(published);
        Assert.Equal("OrderCreated", published[0].EventType);
    }
}
```

(Забележка: В Секция 4 на 05-02 също се увери, че редът е public List<OutboxMessage> Outbox { get; } = [];.)


---

[⬅️ Предишна](05-01-Resilience-And-Distributed-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-03-Resilience-And-Distributed-Patterns-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
