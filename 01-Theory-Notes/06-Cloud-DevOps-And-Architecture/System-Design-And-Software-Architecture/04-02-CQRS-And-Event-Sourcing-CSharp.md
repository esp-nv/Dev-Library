[⬅️ Предишна](04-01-CQRS-And-Event-Sourcing-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-CQRS-And-Event-Sourcing-JavaScript.md)

---

# 🟣 04-02. CQRS & Event Sourcing — C# (.NET 8+)

**Резюме:** Пълна практическа имплементация на **CQRS и Event Sourcing** в **C# и .NET 8+**. Разглежда неизменяеми **Domain Events** чрез C# `record`, **Event-Sourced Aggregate (`BankAccount`)** с Pattern Matching `switch` за **Rehydration**, **Event Store** с проверка за **Optimistic Concurrency**, денормализирани **Read Models (Projections)**, популярни .NET инструменти (**Marten**, **EventStoreDB**, **MediatR**) и xUnit тестове.

---

## 1. Domain Events чрез C# `record`

C# `record` типовете са идеални за Event Sourcing, защото са неизменяеми (**Immutable**), поддържат сравнение по стойност (Value Equality) и се сериализират лесно до JSON:

```csharp
namespace DevLibrary.Architecture.CqrsEs;

public abstract record DomainEvent(
    string AggregateId,
    Guid EventId,
    DateTimeOffset OccurredAt)
{
    protected DomainEvent(string aggregateId)
        : this(aggregateId, Guid.NewGuid(), DateTimeOffset.UtcNow) { }
}

public sealed record AccountOpened(
    string AggregateId,
    string OwnerName,
    decimal InitialDeposit) : DomainEvent(AggregateId);

public sealed record MoneyDeposited(
    string AggregateId,
    decimal Amount) : DomainEvent(AggregateId);

public sealed record MoneyWithdrawn(
    string AggregateId,
    decimal Amount) : DomainEvent(AggregateId);
```

---

## 2. Event-Sourced Aggregate (`BankAccount` + Rehydration)

Агрегатът пази текущото си състояние чрез `private set` и възстановява историята си чрез C# Pattern Matching:

```csharp
public sealed class DomainException(string message) : Exception(message);

public sealed class ConcurrencyException(string message) : Exception(message);

public sealed class BankAccount
{
    private readonly List<DomainEvent> _uncommittedEvents =;

    public string Id { get; private set; } = string.Empty;
    public string OwnerName { get; private set; } = string.Empty;
    public decimal Balance { get; private set; }
    public bool IsOpen { get; private set; }
    public int Version { get; private set; }

    private BankAccount() { }

    // --- Command Методи (Валидация + Генериране на събития) ---
    public static BankAccount Open(string accountId, string ownerName, decimal initialDeposit)
    {
        if (string.IsNullOrWhiteSpace(ownerName))
            throw new DomainException("Името на титуляря е задължително.");
        if (initialDeposit < 0)
            throw new DomainException("Началният депозит не може да е отрицателен.");

        var account = new BankAccount();
        account.RaiseEvent(new AccountOpened(accountId, ownerName, initialDeposit));
        return account;
    }

    public void Deposit(decimal amount)
    {
        if (!IsOpen) throw new DomainException("Сметката не е отворена.");
        if (amount <= 0) throw new DomainException("Сумата за депозит трябва да е положителна.");

        RaiseEvent(new MoneyDeposited(Id, amount));
    }

    public void Withdraw(decimal amount)
    {
        if (!IsOpen) throw new DomainException("Сметката не е отворена.");
        if (amount <= 0) throw new DomainException("Сумата за теглене трябва да е положителна.");
        if (Balance < amount) throw new DomainException("Недостатъчна наличност по сметката.");

        RaiseEvent(new MoneyWithdrawn(Id, amount));
    }

    // --- Прилагане и възстановяване на състояние (Rehydration) ---
    private void RaiseEvent(DomainEvent @event)
    {
        Apply(@event);
        _uncommittedEvents.Add(@event);
    }

    private void Apply(DomainEvent @event)
    {
        switch (@event)
        {
            case AccountOpened e:
                Id = e.AggregateId;
                OwnerName = e.OwnerName;
                Balance = e.InitialDeposit;
                IsOpen = true;
                break;

            case MoneyDeposited e:
                Balance += e.Amount;
                break;

            case MoneyWithdrawn e:
                Balance -= e.Amount;
                break;
        }

        Version++;
    }

    public static BankAccount Rehydrate(string accountId, IEnumerable<DomainEvent> history)
    {
        var account = new BankAccount { Id = accountId };
        foreach (DomainEvent @event in history)
        {
            account.Apply(@event);
        }
        return account;
    }

    public IReadOnlyList<DomainEvent> PullUncommittedEvents()
    {
        var copy = _uncommittedEvents.ToList();
        _uncommittedEvents.Clear();
        return copy;
    }
}
```

---

## 3. Event Store с Optimistic Concurrency и Event Publisher

```csharp
public interface IEventStore
{
    Task AppendToStreamAsync(
        string aggregateId,
        IReadOnlyCollection<DomainEvent> events,
        int expectedVersion,
        CancellationToken ct = default);

    Task<IReadOnlyList<DomainEvent>> LoadStreamAsync(
        string aggregateId,
        CancellationToken ct = default);
}

public sealed class InMemoryEventStore : IEventStore
{
    private readonly Dictionary<string, List<DomainEvent>> _streams =;
    private readonly List<Func<DomainEvent, Task>> _subscribers =;

    public void Subscribe(Func<DomainEvent, Task> handler) => _subscribers.Add(handler);

    public Task<IReadOnlyList<DomainEvent>> LoadStreamAsync(
        string aggregateId,
        CancellationToken ct = default)
    {
        IReadOnlyList<DomainEvent> result = _streams.TryGetValue(aggregateId, out var list)
            ? list.ToList()
            : [];
        return Task.FromResult(result);
    }

    public async Task AppendToStreamAsync(
        string aggregateId,
        IReadOnlyCollection<DomainEvent> events,
        int expectedVersion,
        CancellationToken ct = default)
    {
        if (!_streams.TryGetValue(aggregateId, out var stream))
        {
            stream =;
            _streams[aggregateId] = stream;
        }

        if (stream.Count != expectedVersion)
        {
            throw new ConcurrencyException(
                \$"Конфликт за {aggregateId}: очаквана версия {expectedVersion}, текуща {stream.Count}.");
        }

        stream.AddRange(events);

        // Изпращане към Projections (Read Side)
        foreach (DomainEvent @event in events)
        {
            foreach (var subscriber in _subscribers)
            {
                await subscriber(@event);
            }
        }
    }
}
```

---

## 4. CQRS: Command Handlers (Write Side) & Projections (Read Side)

### 4.1. Read Model и Projection (Query Side)
```csharp
public sealed class AccountSummaryReadModel
{
    public required string AccountId { get; init; }
    public required string OwnerName { get; set; }
    public decimal CurrentBalance { get; set; }
    public int TransactionsCount { get; set; }
}

public sealed class AccountSummaryProjection
{
    private readonly Dictionary<string, AccountSummaryReadModel> _views =;

    public Task OnEventAsync(DomainEvent @event)
    {
        switch (@event)
        {
            case AccountOpened e:
                _views[e.AggregateId] = new AccountSummaryReadModel
                {
                    AccountId = e.AggregateId,
                    OwnerName = e.OwnerName,
                    CurrentBalance = e.InitialDeposit,
                    TransactionsCount = e.InitialDeposit > 0 ? 1 : 0
                };
                break;

            case MoneyDeposited e:
                var depView = _views[e.AggregateId];
                depView.CurrentBalance += e.Amount;
                depView.TransactionsCount++;
                break;

            case MoneyWithdrawn e:
                var witView = _views[e.AggregateId];
                witView.CurrentBalance -= e.Amount;
                witView.TransactionsCount++;
                break;
        }

        return Task.CompletedTask;
    }

    // Query Handler метод (Side-effect free)
    public AccountSummaryReadModel? GetSummary(string accountId) =>
        _views.GetValueOrDefault(accountId);
}
```

### 4.2. Commands и Command Handlers (Write Side)
```csharp
public sealed record OpenAccountCommand(string AccountId, string OwnerName, decimal InitialDeposit);
public sealed record DepositMoneyCommand(string AccountId, decimal Amount);

public sealed class BankAccountCommandHandlers(IEventStore eventStore)
{
    public async Task HandleAsync(OpenAccountCommand cmd, CancellationToken ct = default)
    {
        var account = BankAccount.Open(cmd.AccountId, cmd.OwnerName, cmd.InitialDeposit);
        await eventStore.AppendToStreamAsync(
            account.Id,
            account.PullUncommittedEvents(),
            expectedVersion: 0,
            ct);
    }

    public async Task HandleAsync(DepositMoneyCommand cmd, CancellationToken ct = default)
    {
        var history = await eventStore.LoadStreamAsync(cmd.AccountId, ct);
        var account = BankAccount.Rehydrate(cmd.AccountId, history);
        int expectedVersion = account.Version;

        account.Deposit(cmd.Amount);
        await eventStore.AppendToStreamAsync(
            account.Id,
            account.PullUncommittedEvents(),
            expectedVersion,
            ct);
    }
}
```

---

## 5. Продукционни .NET Инструменти и xUnit Тестове

### Популярни библиотеки в .NET екосистемата:
* **Marten:** Превръща PostgreSQL в пълноценен Event Store и Document DB с вградени Inline и Async Projections.
* **EventStoreDB (`EventStore.Client.Grpc.Streams`):** Специализирана база данни за потоци от събития.
* **MediatR / Wolverine:** Библиотеки за изпращане на `ICommand` и `IQuery` съобщения (Mediator Pattern) в CQRS приложения.

### Unit Тестове (xUnit):
```csharp
using Xunit;
using DevLibrary.Architecture.CqrsEs;

public sealed class CqrsEventSourcingTests
{
    [Fact]
    public async Task Commands_UpdateEventStoreAndReadModelProjection()
    {
        var store = new InMemoryEventStore();
        var projection = new AccountSummaryProjection();
        store.Subscribe(projection.OnEventAsync);

        var handlers = new BankAccountCommandHandlers(store);

        await handlers.HandleAsync(new OpenAccountCommand("ACC-10", "Елена Николова", 1000m));
        await handlers.HandleAsync(new DepositMoneyCommand("ACC-10", 350m));

        var summary = projection.GetSummary("ACC-10");
        Assert.NotNull(summary);
        Assert.Equal(1350m, summary.CurrentBalance);
        Assert.Equal(2, summary.TransactionsCount);

        var stream = await store.LoadStreamAsync("ACC-10");
        var rehydrated = BankAccount.Rehydrate("ACC-10", stream);
        Assert.Equal(2, rehydrated.Version);
        Assert.Equal(1350m, rehydrated.Balance);
    }

    [Fact]
    public async Task ConcurrentModification_ThrowsConcurrencyException()
    {
        var store = new InMemoryEventStore();
        var handlers = new BankAccountCommandHandlers(store);
        await handlers.HandleAsync(new OpenAccountCommand("ACC-20", "Георги Стоянов", 100m));

        var history = await store.LoadStreamAsync("ACC-20");
        var userA = BankAccount.Rehydrate("ACC-20", history);
        var userB = BankAccount.Rehydrate("ACC-20", history);

        userA.Withdraw(90m);
        userB.Withdraw(90m);

        await store.AppendToStreamAsync("ACC-20", userA.PullUncommittedEvents(), expectedVersion: 1);

        await Assert.ThrowsAsync<ConcurrencyException>(() =>
            store.AppendToStreamAsync("ACC-20", userB.PullUncommittedEvents(), expectedVersion: 1));
    }
}
```

---

[⬅️ Предишна](04-01-CQRS-And-Event-Sourcing-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-CQRS-And-Event-Sourcing-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

