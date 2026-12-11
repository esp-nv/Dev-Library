[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 04-00. CQRS, MediatR & Outbox Pattern](04-00-CQRS-And-MediatR.md) | [➡️ Следваща: 96. Enterprise Design Patterns](96-Enterprise-Design-Patterns.md)

---

# 🧩 04-01. CQRS, MediatR & Outbox Pattern — Syntax (C# / ASP.NET Core)

> **Резюме:** Пълен, чисто разделен пример на **C# / ASP.NET Core** с **MediatR**: един файл за **Command + CommandHandler** (запис чрез Domain обект), втори файл за **Query + QueryHandler** (бързо четене на DTO без промяна на състоянието), **Logging Pipeline Behavior** и извикване от тънък **Web API контролер**.

---

## 1. Command & CommandHandler (Операция за Запис)

```csharp
// Файл: src/ShopApp.Application/Orders/Commands/CreateOrder/CreateOrderCommand.cs
// 1. Самата команда описва КАКВО искаме да направим и какъв резултат очакваме (Guid)
using MediatR;
using ShopApp.Application.Interfaces;
using ShopApp.Domain.Entities;

namespace ShopApp.Application.Orders.Commands.CreateOrder;

public record CreateOrderCommand(string CustomerEmail, decimal TotalAmount) : IRequest<Guid>;

// 2. Handler-ът съдържа логиката САМО за тази конкретна команда (100% спазен SRP!)
public class CreateOrderCommandHandler(IOrderRepository orderRepository)
    : IRequestHandler<CreateOrderCommand, Guid>
{
    public async Task<Guid> Handle(
        CreateOrderCommand request,
        CancellationToken cancellationToken)
    {
        // Създаваме валидна бизнес същност от Domain слоя
        var order = new Order(request.CustomerEmail, request.TotalAmount);

        // Записваме чрез репозитори интерфейса
        await orderRepository.AddAsync(order, cancellationToken);

        return order.Id;
    }
}
```

---

## 2. Query & QueryHandler (Операция за Бързо Четене)

```csharp
// Файл: src/ShopApp.Application/Orders/Queries/GetOrderById/GetOrderByIdQuery.cs
// 1. Заявката за четене връща олекотен DTO обект, а не тежък Domain Entity
using MediatR;

namespace ShopApp.Application.Orders.Queries.GetOrderById;

public record OrderDetailsDto(Guid Id, string CustomerEmail, decimal TotalAmount, DateTime CreatedAtUtc);

public record GetOrderByIdQuery(Guid OrderId) : IRequest<OrderDetailsDto?>;

// 2. Интерфейс за четене (в Infrastructure се имплементира с EF Core .AsNoTracking() или Dapper)
public interface IOrderReadRepository
{
    Task<OrderDetailsDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

// 3. Handler-ът само чете данните и ги връща на клиента
public class GetOrderByIdQueryHandler(IOrderReadRepository readRepository)
    : IRequestHandler<GetOrderByIdQuery, OrderDetailsDto?>
{
    public Task<OrderDetailsDto?> Handle(
        GetOrderByIdQuery request,
        CancellationToken cancellationToken)
    {
        return readRepository.GetByIdAsync(request.OrderId, cancellationToken);
    }
}
```

---

## 3. MediatR Pipeline Behavior (Автоматично Логване и Измерване на Време)

```csharp
// Файл: src/ShopApp.Application/Common/Behaviors/LoggingBehavior.cs
// Изпълнява се автоматично около ВСЕКИ Command и Query в приложението!
using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ShopApp.Application.Common.Behaviors;

public class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        logger.LogInformation("Стартиране на заявка: {RequestName}", requestName);

        var timer = Stopwatch.StartNew();

        // Извикваме следващата стъпка (или самия Handler)
        var response = await next();

        timer.Stop();
        logger.LogInformation(
            "Завършена заявка: {RequestName} за {ElapsedMilliseconds} ms",
            requestName,
            timer.ElapsedMilliseconds);

        return response;
    }
}
```

---

## 4. Извикване от Web API Контролер и Регистрация в `Program.cs`

```csharp
// Файл: src/ShopApp.WebApi/Controllers/OrdersController.cs
// Контролерът зависи ЕДИНСТВЕНО от ISender (MediatR) — независимо колко ендпойнта има!
using MediatR;
using Microsoft.AspNetCore.Mvc;
using ShopApp.Application.Orders.Commands.CreateOrder;
using ShopApp.Application.Orders.Queries.GetOrderById;

namespace ShopApp.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderCommand command,
        CancellationToken cancellationToken)
    {
        var orderId = await sender.Send(command, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = orderId }, new { id = orderId });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var dto = await sender.Send(new GetOrderByIdQuery(id), cancellationToken);
        return dto is not null ? Ok(dto) : NotFound();
    }
}
```

```csharp
// Регистрация в Program.cs:
// builder.Services.AddMediatR(cfg =>
// {
//     cfg.RegisterServicesFromAssembly(typeof(CreateOrderCommand).Assembly);
//     cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
// });
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 04-00. CQRS, MediatR & Outbox Pattern](04-00-CQRS-And-MediatR.md) | [➡️ Следваща: 96. Enterprise Design Patterns](96-Enterprise-Design-Patterns.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
