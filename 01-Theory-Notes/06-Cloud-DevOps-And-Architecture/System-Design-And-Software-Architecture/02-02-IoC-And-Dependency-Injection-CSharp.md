[⬅️ Предишна](02-01-IoC-And-Dependency-Injection-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-03-IoC-And-Dependency-Injection-JavaScript.md)

---

# 🟣 02-02. IoC & Dependency Injection — C# (.NET 8+)

**Резюме:** Практически наръчник за **Dependency Injection** в **C# и .NET 8+**. Разглежда вградения контейнер `Microsoft.Extensions.DependencyInjection`, модерни **Primary Constructors**, трите жизнени цикъла (`Transient`, `Scoped`, `Singleton`), защита срещу **Captive Dependencies** чрез `ValidateScopes`, **Keyed Services** (.NET 8+) и Unit тестване.

---

## 1. Абстракции и Primary Constructors в C# 12+

В модерен C# комбинацията от `interface` и **Primary Constructors** прави внедряването на зависимости стегнато и безопасно:

```csharp
namespace DevLibrary.Architecture.DI;

// 1. Абстракции (Интерфейси)
public interface IOrderRepository
{
    Task SaveAsync(string orderId, decimal amount, CancellationToken ct = default);
}

public interface INotifier
{
    Task NotifyAsync(string recipient, string message, CancellationToken ct = default);
}

// 2. Инфраструктурни имплементации
public sealed class PostgresOrderRepository : IOrderRepository
{
    public Task SaveAsync(string orderId, decimal amount, CancellationToken ct = default)
    {
        Console.WriteLine(\$"[DB] Записана поръчка {orderId}: {amount:F2} лв.");
        return Task.CompletedTask;
    }
}

public sealed class EmailNotifier : INotifier
{
    public Task NotifyAsync(string recipient, string message, CancellationToken ct = default)
    {
        Console.WriteLine(\$"[Email -> {recipient}] {message}");
        return Task.CompletedTask;
    }
}

// 3. Бизнес сървис (Primary Constructor — параметрите се улавят директно)
public sealed class CheckoutService(IOrderRepository repo, INotifier notifier)
{
    public async Task ProcessCheckoutAsync(
        string orderId,
        decimal amount,
        string email,
        CancellationToken ct = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        await repo.SaveAsync(orderId, amount, ct);
        await notifier.NotifyAsync(email, \$"Поръчка {orderId} е потвърдена.", ct);
    }
}
```

---

## 2. Конфигуриране на `IServiceCollection` и Lifetimes

В .NET DI контейнерът е вграден в платформата (`Microsoft.Extensions.DependencyInjection`) и управлява три основни жизнени цикъла:

```csharp
using Microsoft.Extensions.DependencyInjection;
using DevLibrary.Architecture.DI;

var services = new ServiceCollection();

// 1. Singleton — една инстанция за целия живот на приложението (Thread-safe клиенти, кеш)
services.AddSingleton<INotifier, EmailNotifier>();

// 2. Scoped — една инстанция на HTTP заявка / ръчно създаден IServiceScope (DbContext, UnitOfWork)
services.AddScoped<IOrderRepository, PostgresOrderRepository>();

// 3. Transient — нова инстанция при всяко поискване (леки stateless бизнес сървиси)
services.AddTransient<CheckoutService>();

// ВАЖНО: ValidateScopes и ValidateOnBuild откриват Captive Dependencies при стартиране!
await using ServiceProvider provider = services.BuildServiceProvider(new ServiceProviderOptions
{
    ValidateScopes = true,
    ValidateOnBuild = true
});

// Симулация на входяща заявка чрез IServiceScope
using (IServiceScope scope = provider.CreateScope())
{
    var checkoutService = scope.ServiceProvider.GetRequiredService<CheckoutService>();
    await checkoutService.ProcessCheckoutAsync("ORD-301", 249.99m, "client@example.com");
}
```

---

## 3. Keyed Services (.NET 8+) — Множество имплементации на един интерфейс

Когато един интерфейс има няколко имплементации (напр. различни доставчици за нотификации или облачни хранилища), .NET 8+ предлага **Keyed Services**:

```csharp
using Microsoft.Extensions.DependencyInjection;

public sealed class SmsNotifier : INotifier
{
    public Task NotifyAsync(string recipient, string message, CancellationToken ct = default)
    {
        Console.WriteLine(\$"[SMS -> {recipient}] {message}");
        return Task.CompletedTask;
    }
}

// Регистрация по ключ в Composition Root
var services = new ServiceCollection();
services.AddKeyedSingleton<INotifier, EmailNotifier>("email");
services.AddKeyedSingleton<INotifier, SmsNotifier>("sms");

// Внедряване на конкретната имплементация чрез [FromKeyedServices]
public sealed class UrgentAlertService(
    [FromKeyedServices("sms")] INotifier smsNotifier,
    [FromKeyedServices("email")] INotifier emailNotifier)
{
    public async Task SendUrgentAlertAsync(string phone, string email, string text)
    {
        await smsNotifier.NotifyAsync(phone, text);
        await emailNotifier.NotifyAsync(email, text);
    }
}
```

---

## 4. Чиста модулна регистрация (Extension Methods)

За да не се превръща `Program.cs` в файл от 500 реда, всеки архитектурен слой предоставя собствен `Add*` extension метод върху `IServiceCollection`:

```csharp
public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddSingleton<INotifier, EmailNotifier>();
        services.AddScoped<IOrderRepository>(_ => new PostgresOrderRepository());
        return services;
    }
}

// В Program.cs (Composition Root):
// builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Default")!);
```

---

## 5. Unit тестване в C# (xUnit + Fake / Spy)

```csharp
using Xunit;
using DevLibrary.Architecture.DI;

public sealed class FakeOrderRepository : IOrderRepository
{
    public List<(string OrderId, decimal Amount)> SavedOrders { get; } = [];

    public Task SaveAsync(string orderId, decimal amount, CancellationToken ct = default)
    {
        SavedOrders.Add((orderId, amount));
        return Task.CompletedTask;
    }
}

public sealed class SpyNotifier : INotifier
{
    public List<(string Recipient, string Message)> Messages { get; } = [];

    public Task NotifyAsync(string recipient, string message, CancellationToken ct = default)
    {
        Messages.Add((recipient, message));
        return Task.CompletedTask;
    }
}

public sealed class CheckoutServiceTests
{
    [Fact]
    public async Task ProcessCheckoutAsync_ValidOrder_SavesAndNotifies()
    {
        var fakeRepo = new FakeOrderRepository();
        var spyNotifier = new SpyNotifier();
        var service = new CheckoutService(fakeRepo, spyNotifier);

        await service.ProcessCheckoutAsync("ORD-777", 150.00m, "user@test.bg");

        Assert.Single(fakeRepo.SavedOrders);
        Assert.Equal(("ORD-777", 150.00m), fakeRepo.SavedOrders[0]);
        Assert.Single(spyNotifier.Messages);
    }
}
```

---

## 6. Капани в .NET DI
* **Извикване на `GetRequiredService<IScopedService>()` директно от root `IServiceProvider`:** При включен `ValidateScopes = true` това хвърля `InvalidOperationException`. Винаги създавайте `using var scope = provider.CreateScope();` за `Scoped` сървиси (в ASP.NET Core това се прави автоматично за всяка HTTP заявка).
* **Инжектиране на `IServiceProvider` в бизнес класове:** Това превръща DI в анти-шаблона **Service Locator**. Внедрявайте само конкретните интерфейси, от които класът се нуждае.

---

[⬅️ Предишна](02-01-IoC-And-Dependency-Injection-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-03-IoC-And-Dependency-Injection-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
