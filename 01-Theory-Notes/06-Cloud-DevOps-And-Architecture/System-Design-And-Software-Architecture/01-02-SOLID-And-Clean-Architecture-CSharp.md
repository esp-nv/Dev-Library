[⬅️ Предишна](01-01-SOLID-And-Clean-Architecture-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-03-SOLID-And-Clean-Architecture-JavaScript.md)

---

# 🔷 01-02. SOLID Principles & Clean / Hexagonal Architecture — C# / .NET

**Резюме:** Продукционна имплементация на **SOLID принципите** и **Clean / Hexagonal Architecture (Ports & Adapters)** в **C# / .NET 8+**. Покрива богат **Domain Layer** с неизменяем **`Money` `readonly record struct`** и **`Order` Entity** с капсулирани бизнес инварианти (**SRP**), отворени за разширение ценови стратегии (**OCP** & **LSP**), изолирани **Driven Ports** чрез ролеви интерфейси (**ISP** & **DIP**), чист **`PlaceOrderUseCase`** без зависимости към външни библиотеки, **Driven Adapters** за персистенция и плащания, продукционни .NET инструменти (**Minimal APIs / MediatR**, **EF Core Value Converters**, **Microsoft.Extensions.DependencyInjection**) и изолирани **xUnit** тестове.

---

## 1. Domain Layer: Value Objects, Entities & Business Invariants (SRP)

Най-вътрешният слой не реферира ASP.NET Core, Entity Framework или външни NuGet пакети. Бизнес инвариантите са защитени чрез капсулация и строги конструктори:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace DevLibrary.Architecture.SolidClean;

public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public readonly record struct Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency = "EUR")
    {
        if (amount < 0m)
            throw new DomainException("Паричната сума не може да бъде отрицателна.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new DomainException("Валутата трябва да е валиден 3-буквен ISO код (напр. EUR, USD).");

        Amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = currency.Trim().ToUpperInvariant();
    }

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Multiply(int quantity) => new(Amount * quantity, Currency);

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        if (other.Amount > Amount)
            throw new DomainException("Отстъпката не може да надвишава общата сума.");
        return new Money(Amount - other.Amount, Currency);
    }

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
            throw new DomainException($"Несъвместими валути: {Currency} и {other.Currency}.");
    }
}

public enum OrderStatus
{
    Draft,
    Paid,
    Cancelled
}

public sealed record OrderLine
{
    public string Sku { get; }
    public int Quantity { get; }
    public Money UnitPrice { get; }

    public OrderLine(string sku, int quantity, Money unitPrice)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("SKU кодът на артикула не може да е празен.");
        if (quantity <= 0)
            throw new DomainException("Количеството трябва да е положително число.");

        Sku = sku.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public Money LineTotal => UnitPrice.Multiply(Quantity);
}

public sealed class Order
{
    private readonly List<OrderLine> _lines;

    public Guid OrderId { get; }
    public string CustomerId { get; }
    public OrderStatus Status { get; private set; }
    public Money DiscountApplied { get; private set; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    public Order(string customerId, IEnumerable<OrderLine> lines, Guid? orderId = null)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            throw new DomainException("Поръчката изисква валиден CustomerId.");

        var materialized = lines?.ToList() ?? [];
        if (materialized.Count == 0)
            throw new DomainException("Поръчката не може да бъде празна.");

        OrderId = orderId ?? Guid.NewGuid();
        CustomerId = customerId.Trim();
        _lines = materialized;
        Status = OrderStatus.Draft;
        DiscountApplied = new Money(0m, _lines[0].UnitPrice.Currency);
    }

    public Money Subtotal
    {
        get
        {
            var currency = _lines[0].UnitPrice.Currency;
            return _lines.Aggregate(new Money(0m, currency), (acc, line) => acc.Add(line.LineTotal));
        }
    }

    public Money Total => Subtotal.Subtract(DiscountApplied);

    public void ApplyDiscount(Money discount)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Отстъпка може да се прилага само към поръчки в статус Draft.");
        DiscountApplied = discount;
    }

    public void MarkAsPaid()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException($"Невалиден преход към Paid от статус {Status}.");
        Status = OrderStatus.Paid;
    }
}
```

---

## 2. Open/Closed Principle (OCP) & Liskov Substitution (LSP): Ценови Политики

Нови правила за отстъпки се добавят чрез нови класове, имплементиращи `IDiscountPolicy`, без промяна в `PlaceOrderUseCase`:

```csharp
public interface IDiscountPolicy
{
    Money CalculateDiscount(Order order);
}

public sealed class NoDiscountPolicy : IDiscountPolicy
{
    public Money CalculateDiscount(Order order) => new(0m, order.Subtotal.Currency);
}

public sealed class PercentageDiscountPolicy : IDiscountPolicy
{
    private readonly decimal _percent;

    public PercentageDiscountPolicy(decimal percent)
    {
        if (percent < 0m || percent > 100m)
            throw new DomainException("Процентът отстъпка трябва да е между 0 и 100.");
        _percent = percent;
    }

    public Money CalculateDiscount(Order order)
    {
        var raw = (order.Subtotal.Amount * _percent) / 100m;
        return new Money(raw, order.Subtotal.Currency);
    }
}

public sealed class ThresholdFixedDiscountPolicy : IDiscountPolicy
{
    private readonly Money _minSubtotal;
    private readonly Money _fixedDiscount;

    public ThresholdFixedDiscountPolicy(Money minSubtotal, Money fixedDiscount)
    {
        _minSubtotal = minSubtotal;
        _fixedDiscount = fixedDiscount;
    }

    public Money CalculateDiscount(Order order)
    {
        if (order.Subtotal.Currency != _minSubtotal.Currency)
            return new Money(0m, order.Subtotal.Currency);

        return order.Subtotal.Amount >= _minSubtotal.Amount
            ? _fixedDiscount
            : new Money(0m, order.Subtotal.Currency);
    }
}
```

---

## 3. Application Layer: Ports (ISP & DIP) & `PlaceOrderUseCase`

Дефинираме малки, специализирани интерфейси (**ISP**), от които Use Case-ът зависи (**DIP**). Приложният слой не знае дали персистенцията е SQL Server, PostgreSQL или в паметта:

```csharp
public interface IOrderRepositoryPort
{
    void Save(Order order);
    Order? GetById(Guid orderId);
}

public interface IPaymentGatewayPort
{
    string Charge(string customerId, Money amount, Guid referenceId);
}

public interface IOrderNotificationPort
{
    void SendOrderConfirmed(string customerId, Guid orderId, Money total);
}

public sealed record PlaceOrderItemDto(string Sku, int Quantity, decimal UnitPrice, string Currency);
public sealed record PlaceOrderCommand(string CustomerId, IReadOnlyList<PlaceOrderItemDto> Items);
public sealed record PlaceOrderResult(Guid OrderId, Money TotalPaid, string TransactionId);

public sealed class PlaceOrderUseCase
{
    private readonly IOrderRepositoryPort _repository;
    private readonly IPaymentGatewayPort _paymentGateway;
    private readonly IOrderNotificationPort _notifier;
    private readonly IDiscountPolicy _discountPolicy;

    public PlaceOrderUseCase(
        IOrderRepositoryPort repository,
        IPaymentGatewayPort paymentGateway,
        IOrderNotificationPort notifier,
        IDiscountPolicy? discountPolicy = null)
    {
        _repository = repository;
        _paymentGateway = paymentGateway;
        _notifier = notifier;
        _discountPolicy = discountPolicy ?? new NoDiscountPolicy();
    }

    public PlaceOrderResult Execute(PlaceOrderCommand command)
    {
        var lines = command.Items
            .Select(i => new OrderLine(i.Sku, i.Quantity, new Money(i.UnitPrice, i.Currency)))
            .ToList();

        var order = new Order(command.CustomerId, lines);

        var discount = _discountPolicy.CalculateDiscount(order);
        order.ApplyDiscount(discount);

        var txId = _paymentGateway.Charge(order.CustomerId, order.Total, order.OrderId);
        order.MarkAsPaid();

        _repository.Save(order);
        _notifier.SendOrderConfirmed(order.CustomerId, order.OrderId, order.Total);

        return new PlaceOrderResult(order.OrderId, order.Total, txId);
    }
}
```

---

## 4. Driven Adapters & Продукционни Инструменти в .NET

Примери за чисти адаптери и как се свързват в продукционния **Composition Root** (`Program.cs`):

```csharp
public sealed class InMemoryOrderRepository : IOrderRepositoryPort
{
    private readonly Dictionary<Guid, Order> _storage = new();

    public void Save(Order order) => _storage[order.OrderId] = order;

    public Order? GetById(Guid orderId) =>
        _storage.TryGetValue(orderId, out var order) ? order : null;
}

public sealed class FakePaymentGateway : IPaymentGatewayPort
{
    public bool ShouldFail { get; init; }
    public List<(string CustomerId, Money Amount, Guid ReferenceId)> ChargedCalls { get; } = new();

    public string Charge(string customerId, Money amount, Guid referenceId)
    {
        if (ShouldFail)
            throw new InvalidOperationException("Плащането е отказано от външния доставчик.");

        ChargedCalls.Add((customerId, amount, referenceId));
        return \$"tx_{referenceId.ToString("N")[..8]}";
    }
}

public sealed class SpyNotificationAdapter : IOrderNotificationPort
{
    public List<(string CustomerId, Guid OrderId, Money Total)> SentMessages { get; } = new();

    public void SendOrderConfirmed(string customerId, Guid orderId, Money total) =>
        SentMessages.Add((customerId, orderId, total));
}
```

* **ASP.NET Core Minimal APIs (Driving Adapter):** HTTP endpoint-ите приемат JSON DTO, мапват го към `PlaceOrderCommand` и извикват `PlaceOrderUseCase`, без Domain обектите да съдържат `[JsonPropertyName]` или HTTP атрибути.
* **Entity Framework Core `ComplexProperty` / `ValueConverter`:** В .NET 8+ `Money` може да се мапне директно като `ComplexProperty` в `DbContext.OnModelCreating`, запазвайки Domain модела 100% чист.
* **Composition Root (`Microsoft.Extensions.DependencyInjection`):** В `Program.cs` се регистрират `builder.Services.AddScoped<IOrderRepositoryPort, EfCoreOrderRepository>()` и `builder.Services.AddScoped<PlaceOrderUseCase>()`, обръщайки зависимостите към ядрото.

---

## 5. Unit Тестове (xUnit)

```csharp
using System;
using System.Collections.Generic;
using Xunit;

namespace DevLibrary.Architecture.SolidClean.Tests;

public sealed class SolidAndCleanArchitectureTests
{
    [Fact]
    public void MoneyAndOrder_EnforceDomainInvariants()
    {
        Assert.Throws<DomainException>(() => new Money(-10m, "EUR"));
        Assert.Throws<DomainException>(() => new Money(10m, "EUR").Add(new Money(5m, "USD")));
        Assert.Throws<DomainException>(() => new Order("cust-1", Array.Empty<OrderLine>()));
    }

    [Fact]
    public void PlaceOrderUseCase_AppliesOcpDiscountAndOrchestratesPorts()
    {
        var repo = new InMemoryOrderRepository();
        var payments = new FakePaymentGateway();
        var notifier = new SpyNotificationAdapter();
        var discount = new PercentageDiscountPolicy(10m); // 10% отстъпка

        var useCase = new PlaceOrderUseCase(repo, payments, notifier, discount);
        var command = new PlaceOrderCommand(
            CustomerId: "cust-42",
            Items: new List<PlaceOrderItemDto>
            {
                new("LAPTOP-PRO", 1, 1000m, "EUR"),
                new("MOUSE-WL", 2, 50m, "EUR")
            });

        var result = useCase.Execute(command);

        // Общо: 1100.00 EUR - 10% (110.00 EUR) = 990.00 EUR
        Assert.Equal(new Money(990m, "EUR"), result.TotalPaid);
        Assert.StartsWith("tx_", result.TransactionId);

        var savedOrder = repo.GetById(result.OrderId);
        Assert.NotNull(savedOrder);
        Assert.Equal(OrderStatus.Paid, savedOrder!.Status);
        Assert.Single(payments.ChargedCalls);
        Assert.Single(notifier.SentMessages);
    }

    [Fact]
    public void PlaceOrderUseCase_DoesNotPersistOrNotify_WhenPaymentFails()
    {
        var repo = new InMemoryOrderRepository();
        var payments = new FakePaymentGateway { ShouldFail = true };
        var notifier = new SpyNotificationAdapter();

        var useCase = new PlaceOrderUseCase(repo, payments, notifier);
        var command = new PlaceOrderCommand(
            CustomerId: "cust-99",
            Items: new List<PlaceOrderItemDto>
            {
                new("BOOK-ARCH", 1, 45m, "EUR")
            });

        Assert.Throws<InvalidOperationException>(() => useCase.Execute(command));
        Assert.Empty(notifier.SentMessages);
    }
}
```

---

[⬅️ Предишна](01-01-SOLID-And-Clean-Architecture-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-03-SOLID-And-Clean-Architecture-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
