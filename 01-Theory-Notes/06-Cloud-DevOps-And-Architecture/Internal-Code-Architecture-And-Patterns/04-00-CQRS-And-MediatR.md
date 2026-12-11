[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 03-01. Domain-Driven Design (DDD) — Syntax](03-01-Syntax-Domain-Driven-Design-DDD.md) | [➡️ Следваща: 04-01. CQRS, MediatR & Outbox Pattern — Syntax](04-01-Syntax-CQRS-And-MediatR.md)

---

# 🧩 04-00. CQRS, MediatR & Outbox Pattern (Теория)

> **Резюме:** **CQRS (Command Query Responsibility Segregation)** е архитектурен принцип, който разделя операциите в системата на две напълно независими групи: **Commands** (операции, които променят състоянието и записват данни) и **Queries** (операции, които само четат данни, без да променят нищо). В C# / ASP.NET Core този модел се реализира елегантно чрез библиотеката **MediatR** и **Pipeline Behaviors**, а за надеждно изпращане на събития при запис се използва **Transactional Outbox Pattern**.

---

## 1. Какво Решава CQRS? (Проблемът на „Тлъстите Сервизи“)

В традиционните проекти често имаме един огромен клас `OrderService` с 15 метода (`CreateOrder`, `CancelOrder`, `GetOrderById`, `SearchOrders`, `GetMonthlyReport`...), в който се инжектират 8 различни зависимости:

| Вид операция | Какво прави? | Променя ли данни? | Как се моделира най-добре? |
| :--- | :--- | :--- | :--- |
| **Command** *(Команда)* | Извършва бизнес действие (`CreateOrderCommand`, `CancelOrderCommand`) | **Да** (Insert / Update / Delete) | Минава през **Domain модела** (Entities, Value Objects, валидации и бизнес правила) |
| **Query** *(Заявка за четене)* | Връща данни за екрана (`GetOrderByIdQuery`, `GetOrdersListQuery`) | **Не** (само `SELECT`) | Чете директно олекотен **DTO обект** (често с `.AsNoTracking()` или Dapper за максимална скорост) |

---

## 2. Как Работи MediatR & Pipeline Behaviors?

**MediatR** имплементира шаблона **Mediator (Посредник)**. Вместо контролерът да инжектира 6 различни сервиза, той инжектира само един интерфейс — **`ISender`** (или `IMediator`) — и изпраща заявка (`await sender.Send(command)`).

### Какво е `IPipelineBehavior`? (Middleware вътре в Application слоя)
Точно както ASP.NET Core има HTTP Middleware, **MediatR** ви позволява да обгърнете всеки Command/Query Handler с общи стъпки, които се изпълняват автоматично преди и след него:
1. **Logging Behavior:** Записва кой потребител коя команда е извикал и колко милисекунди е отнела.
2. **Validation Behavior (FluentValidation):** Валидира командата, преди изобщо да стигне до бизнес логиката.
3. **Transaction Behavior:** Отваря транзакция в базата данни и я потвърждава само ако командата завърши без грешка.

---

## 3. Transactional Outbox Pattern (Никога Не Губете Събития!)

Представете си следния сценарий: потребителят създава поръчка. Вие я записвате в SQL базата данни, но милисекунда по-късно мрежата към RabbitMQ (или имейл сървъра) прекъсва. Поръчката е записана, но складът никога не получава известие!

**Решението — Transactional Outbox Pattern:**
1. В **същата SQL транзакция**, в която записвате новата поръчка в таблица `Orders`, записвате и събитието `OrderPlacedEvent` като JSON ред в специална таблица **`OutboxMessages`** в същата база данни.
2. Тъй като двата записа са в една ACID транзакция, те или успяват заедно, или се отказват заедно.
3. Отделен фонов процес (**BackgroundService / Worker**) чете необработените редове от `OutboxMessages`, публикува ги към RabbitMQ / Kafka и ги маркира като изпратени.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 03-01. Domain-Driven Design (DDD) — Syntax](03-01-Syntax-Domain-Driven-Design-DDD.md) | [➡️ Следваща: 04-01. CQRS, MediatR & Outbox Pattern — Syntax](04-01-Syntax-CQRS-And-MediatR.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
