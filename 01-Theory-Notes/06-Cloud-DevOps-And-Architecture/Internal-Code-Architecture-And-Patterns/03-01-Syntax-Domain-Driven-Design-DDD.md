[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 03-00. Domain-Driven Design (DDD)](03-00-Domain-Driven-Design-DDD.md) | [➡️ Следваща: 04-00. CQRS, MediatR & Outbox Pattern](04-00-CQRS-And-MediatR.md)

---

# 🧩 03-01. Domain-Driven Design (DDD) — Syntax (C#)

> **Резюме:** Практически шаблони на **C#** с подробни обяснения за начинаещи: изграждане на **Value Object (`Money`)** чрез C# `record`, **Domain Event (`OrderPlacedEvent`)**, вътрешна същност (`OrderItem`) и **Aggregate Root (`Order`)**, който пази бизнес правилата (инвариантите) и капсулира състоянието си.

---

## 1. Value Object (`Money.cs`) — Непроменяем Обект със Собствена Валидация

```csharp
// Файл: src/ShopApp.Domain/ValueObjects/Money.cs
// C# 'record' е идеален за Value Objects: сравнява по стойност и е immutable по подразбиране!
namespace ShopApp.Domain.ValueObjects;

public record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0)
            throw new ArgumentException("Сумата не може да бъде отрицателна.");

        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new ArgumentException("Валутата трябва да е валиден 3-буквен ISO код (напр. EUR).");

        Amount = amount;
        Currency = currency.ToUpperInvariant();
    }

    // Бизнес операция вътре в самия Value Object: безопасно събиране на две суми
    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException(\$"Не може да събирате {Currency} и {other.Currency}!");

        return new Money(Amount + other.Amount, Currency);
    }

    public static Money Zero(string currency = "EUR") => new(0, currency);
}
```

---

## 2. Domain Event (`OrderPlacedEvent.cs`) — Събитие в Минало Време

```csharp
// Файл: src/ShopApp.Domain/Events/OrderPlacedEvent.cs
// Описва факт, който вече се е случил в домейна (винаги в минало време!)
namespace ShopApp.Domain.Events;

public interface IDomainEvent
{
    DateTime OccurredOnUtc { get; }
}

public record OrderPlacedEvent(
    Guid OrderId,
    string CustomerEmail,
    decimal TotalAmount,
    DateTime OccurredOnUtc) : IDomainEvent;
```

---

## 3. Вътрешен Обект (`OrderItem.cs`) и Aggregate Root (`Order.cs`)

```csharp
// Файл: src/ShopApp.Domain/Entities/OrderItem.cs
// Вътрешна същност на агрегата — има 'internal' конструктор, за да може само Order да я създава!
using ShopApp.Domain.ValueObjects;

namespace ShopApp.Domain.Entities;

public class OrderItem
{
    public Guid Id { get; private set; }
    public string ProductName { get; private set; }
    public Money UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    internal OrderItem(string productName, Money unitPrice, int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentException("Количеството трябва да е поне 1.");

        Id = Guid.NewGuid();
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Money GetSubtotal() => new(UnitPrice.Amount * Quantity, UnitPrice.Currency);
}
```

```csharp
// Файл: src/ShopApp.Domain/Entities/Order.cs
// AGGREGATE ROOT: Единствената входна врата за промяна на поръчката и нейните артикули
using ShopApp.Domain.Events;
using ShopApp.Domain.ValueObjects;

namespace ShopApp.Domain.Entities;

public enum OrderStatus { Draft, Placed, Cancelled }

public class Order
{
    // Скриваме списъка като private, за да не може външен код да прави order.Items.Clear()
    private readonly List<OrderItem> _items = [];
    private readonly List<IDomainEvent> _domainEvents = [];

    public Guid Id { get; private set; }
    public string CustomerEmail { get; private set; }
    public OrderStatus Status { get; private set; }

    // Излагаме само колекции за четене навън (Read-Only Encapsulation)
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public Order(string customerEmail)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
            throw new ArgumentException("Имейлът на клиента е задължителен.");

        Id = Guid.NewGuid();
        CustomerEmail = customerEmail;
        Status = OrderStatus.Draft;
    }

    // 1. Контролиран метод, който пази бизнес правилата (инвариантите)
    public void AddItem(string productName, Money unitPrice, int quantity)
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException("Не може да добавяте артикули към вече финализирана поръчка.");

        if (_items.Count >= 10)
            throw new InvalidOperationException("Една поръчка може да съдържа максимум 10 различни артикула.");

        var item = new OrderItem(productName, unitPrice, quantity);
        _items.Add(item);
    }

    // 2. Изчислява общата сума чрез безопасния метод Money.Add()
    public Money CalculateTotal()
    {
        var total = Money.Zero("EUR");
        foreach (var item in _items)
        {
            total = total.Add(item.GetSubtotal());
        }
        return total;
    }

    // 3. Бизнес действие, което променя статуса и записва Domain Event
    public void PlaceOrder()
    {
        if (_items.Count == 0)
            throw new InvalidOperationException("Не може да финализирате празна поръчка.");

        Status = OrderStatus.Placed;

        // Регистрираме събитието, за да може след запис в базата да се изпрати имейл
        _domainEvents.Add(new OrderPlacedEvent(
            Id,
            CustomerEmail,
            CalculateTotal().Amount,
            DateTime.UtcNow));
    }
}
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 03-00. Domain-Driven Design (DDD)](03-00-Domain-Driven-Design-DDD.md) | [➡️ Следваща: 04-00. CQRS, MediatR & Outbox Pattern](04-00-CQRS-And-MediatR.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
