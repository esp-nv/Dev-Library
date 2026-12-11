[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 97. Вътрешна Архитектура — Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Refactoring](99-Interview-QA-Traps-And-Refactoring.md)

---

# 🚫 98. Common Errors, Anti-Patterns & Fixes (Вътрешна Архитектура)

> **Резюме:** Най-честите архитектурни грешки (Anti-Patterns), които превръщат чистия проект в труден за поддръжка код, и как да ги поправите.

---

## 1. Anemic Domain Model (Анемичен Домейн Модел)

* **Проблем (Анти-шаблон):** Класовете в `Domain` (`Order`, `Account`) съдържат **само публични `{ get; set; }` свойства**, а цялата бизнес логика и проверки са разпръснати из огромни сервизи (`OrderService`). Всеки може да напише `order.Total = -500;` отвсякъде в кода!
* **Решение:** Направете сетърите `private set;` и преместете бизнес правилата и промените на състоянието в **методи вътре в самия Entity** (`order.ApplyDiscount(...)`, `order.Cancel()`).

---

## 2. Изтичане на EF Core / Технологични Детайли в `Domain` Слоя

* **Проблем:** В проекта `ShopApp.Domain` инсталирате `Microsoft.EntityFrameworkCore` и слагате атрибути `[Table("Orders")]`, `[MaxLength(50)]` или `[JsonPropertyName]` върху чистите бизнес класове. Така ядрото на бизнеса ви става зависимо от конкретната база данни и сериализатор.
* **Решение:** Дръжте `Domain` напълно чист. Конфигурирайте таблиците и колоните в слоя **`Infrastructure`** чрез **Fluent API (`IEntityTypeConfiguration<Order>`)**.

---

## 3. Връщане на Domain Entities Директно от Web API Контролерите

* **Проблем:** Контролерът връща `Task<ActionResult<Order>>` директно към клиента. Това води до:
  1. Изтичане на чувствителни вътрешни полета (напр. `PasswordHash`, `InternalNotes`).
  2. Грешки при JSON сериализация заради циклични референции (`Order` $\rightarrow$ `OrderItem` $\rightarrow$ `Order`).
  3. Счупване на фронтенда при всяко преименуване на свойство в базата данни.
* **Решение:** Винаги мапвайте данните към специализирани **DTO (Data Transfer Object)** класове/records (`OrderResponseDto`) преди да ги върнете през API.

---

## 4. „God Service“ (Сервиз-Всезнайко)

* **Проблем:** Един клас `UserService` има 1500 реда код и 12 инжектирани зависимости в конструктора (`ILogger`, `DbContext`, `IEmailSender`, `IMapper`, `ICache`, `IStripe`...).
* **Решение:** Разделете операциите по модела **CQRS** — всяка операция получава свой малък, изолиран клас (`RegisterUserCommandHandler`, `ChangePasswordCommandHandler`) с максимум 2–3 зависимости.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 97. Вътрешна Архитектура — Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Refactoring](99-Interview-QA-Traps-And-Refactoring.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
