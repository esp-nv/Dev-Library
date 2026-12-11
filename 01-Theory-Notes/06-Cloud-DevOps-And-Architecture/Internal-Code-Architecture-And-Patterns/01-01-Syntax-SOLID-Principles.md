[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 01-00. SOLID Принципи](01-00-SOLID-Principles.md) | [➡️ Следваща: 02-00. Clean Architecture, Onion & Hexagonal](02-00-Clean-Onion-Hexagonal-Architecture.md)

---

# 🧩 01-01. SOLID Принципи — Syntax (C# / ASP.NET Core)

> **Резюме:** Конкретни примери на **C#**, показващи как изглежда кодът **ПРЕДИ** (когато нарушава принципите) и **СЛЕД** рефакторинг според **S** (Single Responsibility), **O** (Open/Closed), **L** (Liskov Substitution), **I** (Interface Segregation) и **D** (Dependency Inversion).

---

## 1. S — Single Responsibility Principle (SRP)

### ❌ Преди (Лош пример — „God Class“, който прави всичко сам):
```csharp
public class OrderProcessor
{
    public void ProcessOrder(Order order)
    {
        // Отговорност 1: Валидация
        if (order.Items.Count == 0)
            throw new Exception("Поръчката е празна!");

        // Отговорност 2: Запис в базата данни
        using var db = new SqlConnection("Server=...");
        db.Execute("INSERT INTO Orders ...");

        // Отговорност 3: Изпращане на имейл
        var smtp = new SmtpClient("https://mail.com");
        smtp.Send("client@mail.com", "Поръчката е приета!");
    }
}
```

### ✅ След (Чист пример — всеки клас има една ясна задача):
```csharp
// 1. Отговаря САМО за бизнес валидацията
public class OrderValidator
{
    public void Validate(Order order)
    {
        if (order.Items.Count == 0)
            throw new ArgumentException("Поръчката не може да бъде празна.");
    }
}

// 2. Отговаря САМО за работата с базата данни
public interface IOrderRepository
{
    Task SaveAsync(Order order);
}

// 3. Отговаря САМО за изпращането на известия
public interface INotificationService
{
    Task SendOrderConfirmationAsync(string email, int orderId);
}

// 4. Координаторът обединява стъпките, без да знае техническите детайли на всяка от тях
public class OrderService(
    OrderValidator validator,
    IOrderRepository repository,
    INotificationService notifications)
{
    public async Task PlaceOrderAsync(Order order)
    {
        validator.Validate(order);
        await repository.SaveAsync(order);
        await notifications.SendOrderConfirmationAsync(order.CustomerEmail, order.Id);
    }
}
```

---

## 2. O — Open / Closed Principle (OCP)

### ❌ Преди (Нарушение — при всяка нова отстъпка редактираме стария клас):
```csharp
public class DiscountCalculator
{
    public decimal Calculate(string customerType, decimal amount)
    {
        if (customerType == "Regular") return amount * 0.05m;
        if (customerType == "VIP") return amount * 0.15m;
        // Ако утре добавим "Student", трябва да променяме този метод!
        return 0;
    }
}
```

### ✅ След (Разширяваме системата чрез нови класове, без да пипаме старите):
```csharp
// Договор (абстракция) за всяка стратегия за отстъпка
public interface IDiscountStrategy
{
    decimal ApplyDiscount(decimal amount);
}

// Всяка отстъпка живее в свой собствен, изолиран клас
public class RegularDiscount : IDiscountStrategy
{
    public decimal ApplyDiscount(decimal amount) => amount * 0.05m;
}

public class VipDiscount : IDiscountStrategy
{
    public decimal ApplyDiscount(decimal amount) => amount * 0.15m;
}

// Утре добавяме StudentDiscount като НОВ клас, без да променяме калкулатора!
public class StudentDiscount : IDiscountStrategy
{
    public decimal ApplyDiscount(decimal amount) => amount * 0.20m;
}
```

---

## 3. L & I — Liskov Substitution (LSP) & Interface Segregation (ISP)

### ❌ Преди (Тлъст интерфейс принуждава клас да хвърля NotImplementedException):
```csharp
public interface IDocument
{
    void Read();
    void Edit(string newContent);
}

// Нарушава едновременно ISP и LSP: не може да замени IDocument безопасно!
public class ArchivedPdfDocument : IDocument
{
    public void Read() => Console.WriteLine("Четене на архивен документ...");
    public void Edit(string newContent) => throw new NotImplementedException("Архивът не се редактира!");
}
```

### ✅ След (Малки, разделени интерфейси с предвидимо поведение):
```csharp
public interface IReadableDocument
{
    void Read();
}

public interface IEditableDocument : IReadableDocument
{
    void Edit(string newContent);
}

// Архивният документ имплементира САМО това, което реално умее
public class ArchivedPdfDocument : IReadableDocument
{
    public void Read() => Console.WriteLine("Четене на архивен документ...");
}

// Работният документ поддържа и двете операции
public class WordDocument : IEditableDocument
{
    public void Read() => Console.WriteLine("Четене на документ...");
    public void Edit(string newContent) => Console.WriteLine("Запис на промените...");
}
```

---

## 4. D — Dependency Inversion Principle (DIP) в ASP.NET Core

```csharp
// 1. Абстракция (Интерфейс)
public interface IPaymentGateway
{
    Task<bool> ChargeAsync(decimal amount);
}

// 2. Конкретна имплементация (Stripe)
public class StripePaymentGateway : IPaymentGateway
{
    public Task<bool> ChargeAsync(decimal amount) => Task.FromResult(true);
}

// 3. Бизнес класът зависи САМО от интерфейса IPaymentGateway (не знае за Stripe!)
public class CheckoutService(IPaymentGateway paymentGateway)
{
    public Task<bool> CompletePurchaseAsync(decimal total)
    {
        return paymentGateway.ChargeAsync(total);
    }
}

// 4. В Program.cs (ASP.NET Core DI Container) свързваме интерфейса с имплементацията:
// builder.Services.AddScoped<IPaymentGateway, StripePaymentGateway>();
// builder.Services.AddScoped<CheckoutService>();
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 01-00. SOLID Принципи](01-00-SOLID-Principles.md) | [➡️ Следваща: 02-00. Clean Architecture, Onion & Hexagonal](02-00-Clean-Onion-Hexagonal-Architecture.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
