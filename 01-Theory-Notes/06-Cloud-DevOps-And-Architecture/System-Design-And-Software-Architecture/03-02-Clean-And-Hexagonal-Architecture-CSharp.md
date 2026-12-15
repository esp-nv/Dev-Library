[⬅️ Предишна](03-01-Clean-And-Hexagonal-Architecture-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-Clean-And-Hexagonal-Architecture-JavaScript.md)

---

# 🟣 03-02. Clean & Hexagonal Architecture — C# (.NET 8+)

**Резюме:** Пълна имплементация на **Clean & Hexagonal Architecture** в **C# и .NET 8+**. Разглежда разделянето на физически проекти/слоеве (`Domain`, `Application`, `Infrastructure`, `WebApi`), богати домейн модели със защитени инварианти, **Use Case Handlers**, **Driven Ports**, **Minimal API** входен адаптер, регистриране чрез **Dependency Injection** и xUnit тестове.

---

## 1. Архитектурна структура на Solution-а (.NET)

В .NET **Dependency Rule** може да се наложи физически чрез референциите между проектите (`.csproj`):

```text
OrdersSolution/
├── Orders.Domain/               # 0 външни NuGet пакета!
│   ├── Entities/Order.cs
│   └── Exceptions/DomainException.cs
├── Orders.Application/          # Реферира САМО Orders.Domain
│   ├── Ports/IOrderRepository.cs
│   ├── Ports/IPaymentGateway.cs
│   └── UseCases/PlaceOrderUseCase.cs
├── Orders.Infrastructure/       # Реферира Orders.Application (EF Core, Stripe, AWS/Azure SDK)
│   └── Persistence/InMemoryOrderRepository.cs
└── Orders.WebApi/               # Composition Root + Driving Adapter (Minimal API / Controllers)
    └── Program.cs
```

---

## 2. Domain Layer (`Orders.Domain`)

```csharp
namespace Orders.Domain;

public sealed class DomainException(string message) : Exception(message);

public enum OrderStatus { Draft, Paid }

public sealed record OrderItem
{
    public string Sku { get; }
    public int Quantity { get; }
    public decimal UnitPrice { get; }
    public decimal Subtotal => Quantity * UnitPrice;

    public OrderItem(string sku, int quantity, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(sku)) throw new DomainException("SKU е задължителен.");
        if (quantity <= 0) throw new DomainException("Количеството трябва да е положително.");
        if (unitPrice < 0) throw new DomainException("Цената не може да е отрицателна.");

        Sku = sku;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    public Guid Id { get; } = Guid.NewGuid();
    public string CustomerId { get; }
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public decimal TotalAmount => _items.Sum(i => i.Subtotal);

    public Order(string customerId, IEnumerable<OrderItem> items)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            throw new DomainException("CustomerId е задължителен.");

        CustomerId = customerId;
        _items.AddRange(items);
    }

    public void MarkAsPaid()
    {
        if (_items.Count == 0)
            throw new DomainException("Не може да се плати празна поръчка.");
        if (Status == OrderStatus.Paid)
            throw new DomainException("Поръчката вече е платена.");

        Status = OrderStatus.Paid;
    }
}
```

---

## 3. Application Layer (`Orders.Application`)

```csharp
using Orders.Domain;

namespace Orders.Application;

// Driven (Secondary) Ports
public interface IOrderRepository
{
    Task SaveAsync(Order order, CancellationToken ct = default);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
}

public interface IPaymentGateway
{
    Task<bool> ChargeAsync(string customerId, decimal amount, CancellationToken ct = default);
}

// Use Case DTOs (Records)
public sealed record OrderItemDto(string Sku, int Quantity, decimal UnitPrice);
public sealed record PlaceOrderCommand(string CustomerId, IReadOnlyList<OrderItemDto> Items);
public sealed record PlaceOrderResult(Guid OrderId, decimal TotalAmount, string Status);

// Driving Use Case
public sealed class PlaceOrderUseCase(IOrderRepository repository, IPaymentGateway paymentGateway)
{
    public async Task<PlaceOrderResult> ExecuteAsync(
        PlaceOrderCommand command,
        CancellationToken ct = default)
    {
        var items = command.Items.Select(i => new OrderItem(i.Sku, i.Quantity, i.UnitPrice));
        var order = new Order(command.CustomerId, items);

        bool charged = await paymentGateway.ChargeAsync(order.CustomerId, order.TotalAmount, ct);
        if (!charged)
            throw new DomainException("Плащането беше отказано от платежния оператор.");

        order.MarkAsPaid();
        await repository.SaveAsync(order, ct);

        return new PlaceOrderResult(order.Id, order.TotalAmount, order.Status.ToString());
    }
}
```

---

## 4. Driven & Driving Adapters + Composition Root (`Program.cs`)

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Orders.Domain;
using Orders.Application;

// Driven Adapters (Infrastructure)
public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _store = [];

    public Task SaveAsync(Order order, CancellationToken ct = default)
    {
        _store[order.Id] = order;
        return Task.CompletedTask;
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_store.GetValueOrDefault(id));
}

public sealed class StripePaymentAdapter : IPaymentGateway
{
    public Task<bool> ChargeAsync(string customerId, decimal amount, CancellationToken ct = default)
    {
        Console.WriteLine(\$"[Stripe] Таксуван {customerId}: {amount:F2} лв.");
        return Task.FromResult(true);
    }
}

// Composition Root & Minimal API Driving Adapter
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddSingleton<IPaymentGateway, StripePaymentAdapter>();
builder.Services.AddScoped<PlaceOrderUseCase>();

var app = builder.Build();

app.MapPost("/api/orders", async (
    PlaceOrderCommand command,
    PlaceOrderUseCase useCase,
    CancellationToken ct) =>
{
    try
    {
        PlaceOrderResult result = await useCase.ExecuteAsync(command, ct);
        return Results.Created(\$"/api/orders/{result.OrderId}", result);
    }
    catch (DomainException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.Run();
```

---

## 5. Изолиран Unit тест (xUnit)

```csharp
using Xunit;
using Orders.Domain;
using Orders.Application;

public sealed class FakePaymentGateway(bool shouldSucceed) : IPaymentGateway
{
    public Task<bool> ChargeAsync(string customerId, decimal amount, CancellationToken ct = default) =>
        Task.FromResult(shouldSucceed);
}

public sealed class PlaceOrderUseCaseTests
{
    [Fact]
    public async Task ExecuteAsync_ValidOrderAndPayment_SavesPaidOrder()
    {
        var repo = new InMemoryOrderRepository();
        var useCase = new PlaceOrderUseCase(repo, new FakePaymentGateway(shouldSucceed: true));

        var command = new PlaceOrderCommand("CUST-42", [new OrderItemDto("KB-01", 2, 120m)]);
        PlaceOrderResult result = await useCase.ExecuteAsync(command);

        Assert.Equal(240m, result.TotalAmount);
        Assert.Equal("Paid", result.Status);

        Order? persisted = await repo.GetByIdAsync(result.OrderId);
        Assert.NotNull(persisted);
        Assert.Equal(OrderStatus.Paid, persisted.Status);
    }

    [Fact]
    public async Task ExecuteAsync_PaymentDeclined_ThrowsDomainException()
    {
        var repo = new InMemoryOrderRepository();
        var useCase = new PlaceOrderUseCase(repo, new FakePaymentGateway(shouldSucceed: false));
        var command = new PlaceOrderCommand("CUST-42", [new OrderItemDto("KB-01", 1, 120m)]);

        await Assert.ThrowsAsync<DomainException>(() => useCase.ExecuteAsync(command));
    }
}
```

---

[⬅️ Предишна](03-01-Clean-And-Hexagonal-Architecture-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-Clean-And-Hexagonal-Architecture-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

