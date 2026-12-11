[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 94. Етапи на разработка и чеклист](94-Development-Stages-And-Checklist.md) | [➡️ Следваща: 96. Enterprise Design Patterns](96-Enterprise-Design-Patterns.md)

---

# 📐 95. Блок Схеми и Архитектурни Диаграми (Clean Architecture & CQRS)

> **Резюме:** Визуална карта на зависимостите между проектите в Solution-а, пътя на една HTTP заявка през MediatR Pipeline и начина, по който Dependency Inversion „обръща“ връзката към базата данни.

---

## 1. Посока на Зависимостите (Project References в `.sln`)

Стрелките показват **кой проект има право да реферира (`ProjectReference`) друг проект**. Забележете, че всички стрелки сочат **навътре към `Domain`**:

```text
┌─────────────────────────────────────────────────────────────────────────┐
│                         ShopApp.WebApi (Вход)                           │
│                  (Controllers / Minimal APIs / Program.cs)              │
└───────────────────┬─────────────────────────────────┬───────────────────┘
                    │ реферира                        │ реферира (само за DI)
                    ▼                                 ▼
┌───────────────────────────────────┐   ┌─────────────────────────────────┐
│       ShopApp.Application         │◄──┤     ShopApp.Infrastructure      │
│   (Commands, Queries, Interfaces) │   │   (EF Core, SQL, Email, Redis)  │
└───────────────────┬───────────────┘   └─────────────────────────────────┘
                    │ реферира
                    ▼
┌───────────────────────────────────┐
│          ShopApp.Domain           │
│  (Entities, Value Objects, Events)│   <-- 0 външни зависимости!
└───────────────────────────────────┘
```

---

## 2. Пътят на Една Write Заявка (HTTP POST → MediatR → Domain → SQL)

```text
[ Клиент / Фронтенд ]
         │  POST /api/orders  { "customerEmail": "ana@mail.bg", "total": 120 }
         ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│ 1. WebApi: OrdersController                                                 │
│    Превръща JSON в CreateOrderCommand и го подава на ISender (MediatR)      │
└──────────────────────────────────────┬──────────────────────────────────────┘
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│ 2. Application: MediatR Pipeline Behaviors                                  │
│    [LoggingBehavior] ──► [ValidationBehavior (FluentValidation)]            │
│    (Ако данните са невалидни, връща 400 Bad Request още тук!)               │
└──────────────────────────────────────┬──────────────────────────────────────┘
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│ 3. Application: CreateOrderCommandHandler                                   │
│    • Създава Domain обект: var order = new Order(...)                       │
│    • Вика интерфейса: await _orderRepository.AddAsync(order)                │
└──────────────────────────────────────┬──────────────────────────────────────┘
                                       │ Изпълнява се реалният клас чрез DI
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│ 4. Infrastructure: EfOrderRepository                                        │
│    dbContext.Orders.Add(order) ──► dbContext.SaveChangesAsync() ──► [ SQL ] │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 3. Сравнение: Write Път (Command) срещу Read Път (Query) в CQRS

```text
                        [ WebApi Controller (ISender) ]
                                       │
                 ┌─────────────────────┴─────────────────────┐
                 ▼ (Променя данни)                           ▼ (Само чете данни)
      [ Command: CreateOrder ]                    [ Query: GetOrderById ]
                 │                                           │
                 ▼                                           ▼
  [ CommandHandler + Validations ]                   [ QueryHandler ]
                 │                                           │
                 ▼                                           ▼
  [ Rich Domain Model (Order) ]               [ Лека SQL заявка (.AsNoTracking) ]
  (Проверява всички бизнес правила)                          │
                 │                                           ▼
                 ▼                                   [ Плосък DTO обект ]
     [ Запис в Базата Данни ]                        (Връща се директно като JSON)
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 94. Етапи на разработка и чеклист](94-Development-Stages-And-Checklist.md) | [➡️ Следваща: 96. Enterprise Design Patterns](96-Enterprise-Design-Patterns.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
