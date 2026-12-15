[⬅️ Предишна](12-01-Event-Driven-Architecture-And-Messaging-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-03-Event-Driven-Architecture-And-Messaging-JavaScript.md)

---

# 🔷 12-02. Event-Driven Architecture & Messaging — C# (.NET 8+)

**Резюме:** Продукционна имплементация на ключовите шаблони за събитийно-ориентирани системи и асинхронна комуникация в **C# / .NET 8+**. Покрива **Transactional Outbox Store & Relay Worker** (елиминиране на Dual-Write проблема), **Idempotent Consumer (Inbox Pattern)** за постигане на *Effectively-Once* обработка при *At-Least-Once* доставка, **Partitioned Event Broker** (детерминирано маршрутизиране по `PartitionKey` чрез SHA-256 за гарантирана FIFO подредба на агрегата), **Retry & Dead Letter Queue (DLQ) Router** за изолиране на *Poison Pill* съобщения, продукционни .NET инструменти (**MassTransit**, **CAP (`DotNetCore.CAP`)**, **Confluent.Kafka**, **Wolverine**) и **xUnit** тестове.

---

## 1. Transactional Outbox Store & Relay Worker

Осигурява атомарен запис на бизнес промяната и изходящото събитие в една локална транзакция, последван от асинхронен `OutboxRelayWorker`, който изпраща чакащите събития към брокера с устойчивост при временни откази:

```csharp
using System.Security.Cryptography;
using System.Text;

namespace DevLibrary.EventDriven;

public enum OutboxStatus
{
    Pending,
    Published,
    Failed
}

public sealed record DomainEvent(
    string EventId,
    string AggregateId,
    string EventType,
    string Topic,
    string PayloadJson,
    DateTimeOffset OccurredAtUtc);

public sealed class OutboxEntry
{
    public required DomainEvent Event { get; init; }
    public OutboxStatus Status { get; set; } = OutboxStatus.Pending;
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}

public interface IMessagePublisher
{
    Task PublishAsync(string topic, string partitionKey, DomainEvent @event, CancellationToken ct = default);
}

public sealed class TransactionalOutboxStore
{
    private readonly Dictionary<string, (string CustomerId, decimal Amount)> _orders = new(StringComparer.Ordinal);
    private readonly List<OutboxEntry> _outbox = [];
    private readonly object _syncLock = new();

    public DomainEvent CreateOrderWithOutbox(string orderId, string customerId, decimal amount)
    {
        var @event = new DomainEvent(
            EventId: Guid.NewGuid().ToString("N"),
            AggregateId: orderId,
            EventType: "OrderCreated",
            Topic: "orders.events",
            PayloadJson: $$"""{"orderId":"{{orderId}}","customerId":"{{customerId}}","amount":{{amount}}}""",
            OccurredAtUtc: DateTimeOffset.UtcNow);

        lock (_syncLock)
        {
            if (_orders.ContainsKey(orderId))
                throw new InvalidOperationException($"Поръчка {orderId} вече съществува.");

            // Атомарен запис на бизнес данните и Outbox записа в една транзакция
            _orders[orderId] = (customerId, amount);
            _outbox.Add(new OutboxEntry { Event = @event });
        }

        return @event;
    }

    public IReadOnlyList<OutboxEntry> FetchPending(int batchSize = 50)
    {
        lock (_syncLock)
        {
            return _outbox
                .Where(e => e.Status == OutboxStatus.Pending)
                .Take(batchSize)
                .ToList();
        }
    }

    public void MarkPublished(string eventId)
    {
        lock (_syncLock)
        {
            var entry = _outbox.FirstOrDefault(e => e.Event.EventId == eventId);
            if (entry is not null)
                entry.Status = OutboxStatus.Published;
        }
    }

    public void RecordFailure(string eventId, string error, int maxAttempts = 5)
    {
        lock (_syncLock)
        {
            var entry = _outbox.FirstOrDefault(e => e.Event.EventId == eventId);
            if (entry is null) return;

            entry.Attempts++;
            entry.LastError = error;
            if (entry.Attempts >= maxAttempts)
                entry.Status = OutboxStatus.Failed;
        }
    }
}

public sealed class OutboxRelayWorker(
    TransactionalOutboxStore store,
    IMessagePublisher publisher,
    int maxAttempts = 5)
{
    public async Task<int> RunOnceAsync(int batchSize = 50, CancellationToken ct = default)
    {
        var publishedCount = 0;
        foreach (var entry in store.FetchPending(batchSize))
        {
            try
            {
                await publisher.PublishAsync(entry.Event.Topic, entry.Event.AggregateId, entry.Event, ct)
                    .ConfigureAwait(false);
                store.MarkPublished(entry.Event.EventId);
                publishedCount++;
            }
            catch (Exception ex)
            {
                store.RecordFailure(entry.Event.EventId, ex.Message, maxAttempts);
            }
        }
        return publishedCount;
    }
}
```

---

## 2. Idempotent Consumer (Inbox Pattern) & Poison Pill DLQ Router

Осигурява дедупликация по `EventId` чрез **Inbox регистър** и разграничава повредените съобщения (`NonRetryableMessageException` / **Poison Pill**) от временните грешки:

```csharp
namespace DevLibrary.EventDriven;

public sealed class NonRetryableMessageException(string message) : Exception(message);

public sealed record DeadLetterEnvelope(
    string OriginalTopic,
    string PartitionKey,
    DomainEvent Event,
    string Reason,
    int Attempts);

public enum ConsumeOutcome
{
    Processed,
    DuplicateIgnored,
    SentToDlq
}

public sealed class IdempotentEventConsumer
{
    private readonly int _maxRetries;
    private readonly Action<DeadLetterEnvelope> _dlqSink;
    private readonly HashSet<string> _processedIds = new(StringComparer.Ordinal);
    private readonly object _syncLock = new();

    public IdempotentEventConsumer(int maxRetries = 3, Action<DeadLetterEnvelope>? dlqSink = null)
    {
        _maxRetries = maxRetries;
        _dlqSink = dlqSink ?? (_ => { });
    }

    public async Task<ConsumeOutcome> ConsumeAsync(
        DomainEvent @event,
        Func<DomainEvent, CancellationToken, Task> handler,
        CancellationToken ct = default)
    {
        lock (_syncLock)
        {
            if (_processedIds.Contains(@event.EventId))
                return ConsumeOutcome.DuplicateIgnored;
        }

        var attempts = 0;
        while (true)
        {
            attempts++;
            try
            {
                await handler(@event, ct).ConfigureAwait(false);
                lock (_syncLock)
                {
                    _processedIds.Add(@event.EventId);
                }
                return ConsumeOutcome.Processed;
            }
            catch (NonRetryableMessageException ex)
            {
                _dlqSink(new DeadLetterEnvelope(
                    @event.Topic,
                    @event.AggregateId,
                    @event,
                    $"NonRetryable: {ex.Message}",
                    attempts));
                return ConsumeOutcome.SentToDlq;
            }
            catch (Exception ex)
            {
                if (attempts >= _maxRetries)
                {
                    _dlqSink(new DeadLetterEnvelope(
                        @event.Topic,
                        @event.AggregateId,
                        @event,
                        $"MaxRetriesExceeded: {ex.Message}",
                        attempts));
                    return ConsumeOutcome.SentToDlq;
                }
            }
        }
    }
}
```

---

## 3. Partitioned Event Broker (Детерминирана Подредба по Ключ)

Насочва всички събития с един и същ `PartitionKey` към един и същ дял чрез SHA-256 хеш, гарантирайки строга последователност на събитията за даден бизнес агрегат:

```csharp
namespace DevLibrary.EventDriven;

public sealed class PartitionedEventBroker : IMessagePublisher
{
    private readonly List<DomainEvent>[] _partitions;
    private readonly object _syncLock = new();

    public PartitionedEventBroker(int numPartitions = 4)
    {
        if (numPartitions <= 0)
            throw new ArgumentOutOfRangeException(nameof(numPartitions), "Броят дялове трябва да е > 0.");

        _partitions = Enumerable.Range(0, numPartitions)
            .Select(_ => new List<DomainEvent>())
            .ToArray();
    }

    public int ResolvePartition(string partitionKey)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(partitionKey));
        var value = BitConverter.ToUInt64(hash, 0);
        return (int)(value % (ulong)_partitions.Length);
    }

    public Task PublishAsync(string topic, string partitionKey, DomainEvent @event, CancellationToken ct = default)
    {
        var partitionId = ResolvePartition(partitionKey);
        lock (_syncLock)
        {
            _partitions[partitionId].Add(@event);
        }
        return Task.CompletedTask;
    }

    public IReadOnlyList<DomainEvent> ReadPartition(int partitionId)
    {
        lock (_syncLock)
        {
            return [.. _partitions[partitionId]];
        }
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **MassTransit:** Най-популярната distributed application framework библиотека за .NET с вградена поддръжка на **Transactional Outbox / Inbox (EF Core & MongoDB)**, Saga State Machines, автоматични Retry политики и Dead Letter опашки върху **RabbitMQ**, **Azure Service Bus**, **Amazon SQS** и **Kafka**.
* **DotNetCore.CAP:** Специализирана библиотека за **Distributed Transactions & Event Bus** в .NET, имплементираща директно Outbox шаблона върху релационни бази данни (PostgreSQL, SQL Server, MySQL).
* **Confluent.Kafka:** Официалният високопроизводителен .NET клиент за **Apache Kafka** (обвивка над `librdkafka`) с поддръжка на `EnableIdempotence = true`, Schema Registry и ръчно управление на offsets.

---

## 5. Unit Тестове (`xUnit`)

```csharp
using Xunit;

namespace DevLibrary.EventDriven.Tests;

public sealed class EventDrivenPatternsTests
{
    private sealed class FlakyBrokerProxy(PartitionedEventBroker inner) : IMessagePublisher
    {
        public bool ShouldFail { get; set; } = true;

        public Task PublishAsync(string topic, string partitionKey, DomainEvent @event, CancellationToken ct = default)
        {
            if (ShouldFail)
                throw new TimeoutException("Kafka broker временно недостъпен");
            return inner.PublishAsync(topic, partitionKey, @event, ct);
        }
    }

    [Fact]
    public async Task TransactionalOutboxAndRelay_RecoversAfterBrokerOutage()
    {
        var store = new TransactionalOutboxStore();
        var broker = new PartitionedEventBroker(numPartitions: 4);
        var proxy = new FlakyBrokerProxy(broker) { ShouldFail = true };
        var relay = new OutboxRelayWorker(store, proxy, maxAttempts: 3);

        var @event = store.CreateOrderWithOutbox("ord-2001", "cust-88", 150.00m);

        // 1. Брокерът пада -> записът остава Pending
        Assert.Equal(0, await relay.RunOnceAsync());
        Assert.Single(store.FetchPending());

        // 2. Брокерът се възстановява -> Relay публикува събитието
        proxy.ShouldFail = false;
        Assert.Equal(1, await relay.RunOnceAsync());
        Assert.Empty(store.FetchPending());

        var partitionId = broker.ResolvePartition("ord-2001");
        Assert.Equal([@event.EventId], broker.ReadPartition(partitionId).Select(e => e.EventId));
    }

    [Fact]
    public async Task IdempotentConsumer_IgnoresDuplicatesAndRoutesPoisonPillsToDlq()
    {
        var dlq = new List<DeadLetterEnvelope>();
        var consumer = new IdempotentEventConsumer(maxRetries: 3, dlqSink: dlq.Add);
        var processed = new List<string>();

        var validEvent = new DomainEvent(
            "evt-100", "ord-10", "OrderPaid", "orders.events", """{"orderId":"ord-10"}""", DateTimeOffset.UtcNow);

        // Двойна доставка -> обработва се точно веднъж
        var first = await consumer.ConsumeAsync(validEvent, (e, _) =>
        {
            processed.Add(e.AggregateId);
            return Task.CompletedTask;
        });
        var second = await consumer.ConsumeAsync(validEvent, (e, _) =>
        {
            processed.Add(e.AggregateId);
            return Task.CompletedTask;
        });

        Assert.Equal(ConsumeOutcome.Processed, first);
        Assert.Equal(ConsumeOutcome.DuplicateIgnored, second);
        Assert.Equal(["ord-10"], processed);

        // Poison Pill -> веднага в DLQ с 1 опит
        var poisonEvent = new DomainEvent(
            "evt-bad-1", "ord-99", "OrderPaid", "orders.events", """{"invalid":true}""", DateTimeOffset.UtcNow);
        var attempts = 0;

        var poisonOutcome = await consumer.ConsumeAsync(poisonEvent, (_, _) =>
        {
            attempts++;
            throw new NonRetryableMessageException("Невалидна схема на събитието");
        });

        Assert.Equal(ConsumeOutcome.SentToDlq, poisonOutcome);
        Assert.Equal(1, attempts);
        Assert.Single(dlq);
        Assert.Equal("evt-bad-1", dlq[0].Event.EventId);
    }
}
```

---

[⬅️ Предишна](12-01-Event-Driven-Architecture-And-Messaging-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-03-Event-Driven-Architecture-And-Messaging-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

