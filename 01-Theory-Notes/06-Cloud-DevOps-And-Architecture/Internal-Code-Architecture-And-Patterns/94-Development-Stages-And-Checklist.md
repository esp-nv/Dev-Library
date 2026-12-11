[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 04-01. CQRS, MediatR & Outbox Pattern — Syntax](04-01-Syntax-CQRS-And-MediatR.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

---

# ✅ 94. Етапи на Разработка и Чеклист (Clean Architecture & DDD)

> **Резюме:** Практически наръчник стъпка по стъпка: в какъв точен ред да изградите нова бизнес функционалност (Feature) от вътрешността (`Domain`) навън към уеб слоя (`WebApi`), така че никога да не объркате зависимостите между проектите.

---

## 1. Шестте Етапа на Разработка (Отвътре Навън)

Когато започвате нова функционалност (например *„Създаване и потвърждаване на поръчка“*), следвайте винаги този ред:

### Етап 1: Проектиране на Ядрото (`ShopApp.Domain`)
1. **Дефинирайте Value Objects (`record`):** Извадете примитивните типове със специфични правила в малки непроменяеми обекти (`Money`, `EmailAddress`, `Quantity`).
2. **Създайте Entity / Aggregate Root (`class`):** Сложете `private set;` на всички свойства и опишете бизнес действията като методи (`order.AddItem(...)`, `order.PlaceOrder()`), които пазят бизнес правилата.
3. **Дефинирайте Domain Events:** Ако при това действие трябва да се случи нещо странично (напр. изпращане на имейл), запишете събитие в минало време (`OrderPlacedEvent`).

### Етап 2: Дефиниране на Договорите (`ShopApp.Application` — Interfaces)
1. Създайте тесен интерфейс за работа с базата данни (`IOrderRepository` само с нужните методи: `GetByIdAsync`, `AddAsync`).
2. Дефинирайте интерфейси за външни услуги (`IEmailSender`, `IPaymentGateway`).

### Етап 3: Бизнес Сценариите (`ShopApp.Application` — CQRS)
1. **За операции за запис (Command):** Създайте `CreateOrderCommand : IRequest<Guid>`, `CreateOrderCommandValidator` (FluentValidation) и `CreateOrderCommandHandler`.
2. **За операции за четене (Query):** Създайте плосък `OrderDetailsDto`, `GetOrderByIdQuery` и `GetOrderByIdQueryHandler`.

### Етап 4: Писане на Бързи Unit Тестове (`ShopApp.Application.UnitTests`)
1. Тествайте `Domain` правилата и `CommandHandler`-а с фалшиви (Mock / NSubstitute) репозиторита.
2. Уверете се, че тестовете минават за милисекунди **без да сте написали нито един ред SQL или EF Core код**!

### Етап 5: Имплементация на Базата Данни и Външните Услуги (`ShopApp.Infrastructure`)
1. Конфигурирайте таблиците в `AppDbContext` чрез `IEntityTypeConfiguration<Order>` (Fluent API).
2. Имплементирайте `EfOrderRepository : IOrderRepository` и `SmtpEmailSender : IEmailSender`.

### Етап 6: Входна Точка и Свързване (`ShopApp.WebApi`)
1. Регистрирайте зависимостите в `Program.cs` (`AddScoped<IOrderRepository, EfOrderRepository>()`).
2. Създайте тънък Controller или Minimal API Endpoint, който само извиква `await sender.Send(command)`.

---

## 2. Финален Чеклист Преди Pull Request / Code Review

- [ ] **Domain Изолация:** Има ли `ShopApp.Domain` **нула** референции към EF Core, ASP.NET или външни библиотеки?
- [ ] **Капсулация:** Всички свойства в Entities използват ли `private set;` вместо публичен `{ get; set; }`?
- [ ] **CQRS Разделение:** Разделени ли са операциите за промяна (`Command`) от операциите за четене (`Query` с `.AsNoTracking()`)?
- [ ] **Безопасен API Изход:** Връщат ли контролерите плоски **DTO** обекти, а не директно Domain Entities?
- [ ] **Single Responsibility:** Може ли всеки нов клас/Handler да се опише с едно просто изречение без думата „И“?
- [ ] **Dependency Inversion:** Всички външни зависимости (база, имейл, плащания, време) подадени ли са през интерфейси в конструктора?

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 04-01. CQRS, MediatR & Outbox Pattern — Syntax](04-01-Syntax-CQRS-And-MediatR.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
