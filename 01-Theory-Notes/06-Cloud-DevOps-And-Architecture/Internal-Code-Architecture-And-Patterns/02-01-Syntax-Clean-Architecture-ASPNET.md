[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 02-00. Clean Architecture, Onion & Hexagonal](02-00-Clean-Onion-Hexagonal-Architecture.md) | [➡️ Следваща: 03-00. Domain-Driven Design (DDD)](03-00-Domain-Driven-Design-DDD.md)

---

# 🧩 02-01. Clean Architecture в ASP.NET Core — Syntax

> **Резюме:** Пълен, структуриран пример на **C# / ASP.NET Core**, показващ точната файлова структура на едно **Clean Architecture Solution** и как една заявка за създаване на поръчка преминава чисто през **`Domain`**, **`Application`**, **`Infrastructure`** и **`WebApi`**.

---

## 1. Структура на Папките и Проектите (.sln)

```text
ShopApp/
├── src/
│   ├── ShopApp.Domain/                  # 1. Най-вътрешен слой (0 външни зависимости)
│   │   └── Entities/
│   │       └── Order.cs
│   ├── ShopApp.Application/             # 2. Бизнес сценарии (Use Cases) и интерфейси
│   │   ├── Interfaces/
│   │   │   └── IOrderRepository.cs
│   │   └── Orders/
│   │       ├── CreateOrderDto.cs
│   │       └── CreateOrderService.cs
│   ├── ShopApp.Infrastructure/          # 3. База данни (EF Core) и външни услуги
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs
│   │   │   └── EfOrderRepository.cs
│   │   └── DependencyInjection.cs
│   └── ShopApp.WebApi/                  # 4. Входна точка (HTTP Endpoints & Program.cs)
│       ├── Controllers/
│       │   └── OrdersController.cs
│       └── Program.cs
└── tests/
    └── ShopApp.Application.UnitTests/   # Бързи тестове без база данни!
```

---

## 2. Слой 1: `ShopApp.Domain` (Чиста Бизнес Същност)

```csharp
// Файл: src/ShopApp.Domain/Entities/Order.cs
// Забележете: НЯМА никакви using към EntityFrameworkCore или ASP.NET!
namespace ShopApp.Domain.Entities;

public class Order
{
    public Guid Id { get; private set; }
    public string CustomerEmail { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    // Конструкторът гарантира, че не може да се създаде невалидна поръчка в паметта
    public Order(string customerEmail, decimal totalAmount)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
            throw new ArgumentException("Имейлът на клиента е задължителен.");

        if (totalAmount <= 0)
            throw new ArgumentException("Сумата на поръчката трябва да е положителна.");

        Id = Guid.NewGuid();
        CustomerEmail = customerEmail;
        TotalAmount = totalAmount;
        CreatedAtUtc = DateTime.UtcNow;
    }
}
```

---

## 3. Слой 2: `ShopApp.Application` (Интерфейс и Use Case)

```csharp
// Файл: src/ShopApp.Application/Interfaces/IOrderRepository.cs
// Порт (договор), който Infrastructure слоят ще имплементира по-късно
using ShopApp.Domain.Entities;

namespace ShopApp.Application.Interfaces;

public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
}
```

```csharp
// Файл: src/ShopApp.Application/Orders/CreateOrderService.cs
// Бизнес сценарий: приема входен DTO, създава Domain обект и го записва чрез интерфейса
using ShopApp.Application.Interfaces;
using ShopApp.Domain.Entities;

namespace ShopApp.Application.Orders;

public record CreateOrderRequest(string CustomerEmail, decimal TotalAmount);

public class CreateOrderService(IOrderRepository orderRepository)
{
    public async Task<Guid> ExecuteAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Създаваме валидна бизнес същност (Domain логиката се грижи за правилата)
        var order = new Order(request.CustomerEmail, request.TotalAmount);

        // 2. Записваме я чрез абстракцията IOrderRepository (без да знаем каква е базата)
        await orderRepository.AddAsync(order, cancellationToken);

        return order.Id;
    }
}
```

---

## 4. Слой 3: `ShopApp.Infrastructure` (Имплементация на Базата Данни)

```csharp
// Файл: src/ShopApp.Infrastructure/Persistence/EfOrderRepository.cs
// Адаптер: реалната работа с Entity Framework Core живее тук
using Microsoft.EntityFrameworkCore;
using ShopApp.Application.Interfaces;
using ShopApp.Domain.Entities;

namespace ShopApp.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();
}

public class EfOrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await dbContext.Orders.AddAsync(order, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
```

---

## 5. Слой 4: `ShopApp.WebApi` (Тънък Контролер и Свързване в `Program.cs`)

```csharp
// Файл: src/ShopApp.WebApi/Controllers/OrdersController.cs
// Контролерът НЕ съдържа бизнес логика и НЕ познава AppDbContext!
using Microsoft.AspNetCore.Mvc;
using ShopApp.Application.Orders;

namespace ShopApp.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(CreateOrderService createOrderService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var orderId = await createOrderService.ExecuteAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Create), new { id = orderId }, new { id = orderId });
    }
}
```

```csharp
// Файл: src/ShopApp.WebApi/Program.cs
// Тук сглобяваме всички слоеве чрез Dependency Injection
using Microsoft.EntityFrameworkCore;
using ShopApp.Application.Interfaces;
using ShopApp.Application.Orders;
using ShopApp.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Регистрация на базата данни и репозиторито от Infrastructure
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("ShopDb"));
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();

// Регистрация на Use Case сервиза от Application
builder.Services.AddScoped<CreateOrderService>();

var app = builder.Build();
app.MapControllers();
app.Run();
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 02-00. Clean Architecture, Onion & Hexagonal](02-00-Clean-Onion-Hexagonal-Architecture.md) | [➡️ Следваща: 03-00. Domain-Driven Design (DDD)](03-00-Domain-Driven-Design-DDD.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
