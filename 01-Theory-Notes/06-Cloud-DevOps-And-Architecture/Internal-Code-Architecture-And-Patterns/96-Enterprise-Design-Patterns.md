[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 04-01. CQRS, MediatR & Outbox Pattern — Syntax](04-01-Syntax-CQRS-And-MediatR.md) | [➡️ Следваща: 97. Вътрешна Архитектура — Cheat Sheet](97-Category-Cheat-Sheet.md)

---

# 🛠️ 96. Enterprise Design Patterns (C# / ASP.NET Core)

> **Резюме:** Най-често използваните шаблони за проектиране (Design Patterns) в модерните бизнес приложения на **C#**: **Strategy** (смяна на алгоритми без `if/else`), **Decorator** (добавяне на кеширане/логване около съществуващ сервиз), **Factory** (създаване на обекти според условие) и **Repository + Unit of Work**.

---

## 1. Strategy Pattern (Избор на Алгоритъм по Време на Изпълнение)

* **Кога се ползва:** Когато имате няколко начина да извършите едно и също действие (напр. плащане с карта, PayPal или наложен платеж) и искате да избегнете дълги `switch / if-else` вериги.

```csharp
public interface IPaymentStrategy
{
    string MethodName { get; }
    Task PayAsync(decimal amount);
}

public class CardPaymentStrategy : IPaymentStrategy
{
    public string MethodName => "card";
    public Task PayAsync(decimal amount) => Task.CompletedTask;
}

public class PayPalPaymentStrategy : IPaymentStrategy
{
    public string MethodName => "paypal";
    public Task PayAsync(decimal amount) => Task.CompletedTask;
}

// Контекстът избира правилната стратегия динамично чрез DI колекция
public class PaymentProcessor(IEnumerable<IPaymentStrategy> strategies)
{
    public Task ProcessAsync(string method, decimal amount)
    {
        var strategy = strategies.FirstOrDefault(s => s.MethodName == method)
            ?? throw new NotSupportedException(\$"Неподдържан метод: {method}");

        return strategy.PayAsync(amount);
    }
}
```

---

## 2. Decorator Pattern (Обвиване на Сервиз с Кеш или Логване)

* **Кога се ползва:** Когато искате да добавите **кеширане (Redis)** или **логване** към съществуващ клас (`EfProductRepository`), **без да променяте самия клас** (спазване на Open/Closed Principle).

```csharp
public interface IProductRepository
{
    Task<string?> GetProductNameAsync(int id);
}

// 1. Основната имплементация (чете от базата данни)
public class SqlProductRepository : IProductRepository
{
    public Task<string?> GetProductNameAsync(int id) => Task.FromResult<string?>("Лаптоп");
}

// 2. Декораторът имплементира СЪЩИЯ интерфейс и обвива основния клас
public class CachedProductRepository(IProductRepository innerRepository) : IProductRepository
{
    private readonly Dictionary<int, string> _cache = new();

    public async Task<string?> GetProductNameAsync(int id)
    {
        // Първо проверяваме в кеша
        if (_cache.TryGetValue(id, out var cached))
            return cached;

        // Ако го няма, викаме оригиналното репозитори и кешираме резултата
        var name = await innerRepository.GetProductNameAsync(id);
        if (name is not null)
            _cache[id] = name;

        return name;
    }
}
```

---

## 3. Repository & Unit of Work (Транзакционна Цялост)

* **Кога се ползва:** Когато една бизнес операция променя две или повече същности (напр. `Order` и `InventoryItem`) и искате промените да се запишат в базата **едновременно в една транзакция**.

```csharp
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

// В Infrastructure слоят AppDbContext директно имплементира IUnitOfWork:
// public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IUnitOfWork
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 04-01. CQRS, MediatR & Outbox Pattern — Syntax](04-01-Syntax-CQRS-And-MediatR.md) | [➡️ Следваща: 97. Вътрешна Архитектура — Cheat Sheet](97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
