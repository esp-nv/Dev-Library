[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 98. Common Errors, Anti-Patterns & Fixes](98-Common-Errors-Anti-Patterns-And-Fixes.md)

---

# 🎯 99. Interview Q&A, Скрити Капани & Refactoring

> **Резюме:** Подбрани въпроси за технически интервюта по **Clean Architecture, SOLID, DDD и CQRS**, скрити капани при имплементация и практически стъпки за рефакторинг.

---

## 1. Въпроси и Отговори за Технически Интервюта

### Q1: Каква е разликата между Dependency Injection (DI), Inversion of Control (IoC) и Dependency Inversion Principle (DIP)?
**Отговор:**
* **DIP (принцип от SOLID):** Архитектурно правило — класовете на високо ниво трябва да зависят от интерфейси, а не от конкретни класове.
* **IoC (концепция):** Обръщане на контрола — вместо вашият клас сам да създава зависимостите си с `new`, външен контейнер управлява създаването и жизнения им цикъл.
* **DI (шаблон / техника):** Конкретният механизъм за подаване на зависимостите отвън — най-често чрез **Constructor Injection** (`public OrderService(IOrderRepository repo)`).

### Q2: Защо в Clean Architecture слоят `Infrastructure` реферира `Application`, а не обратното?
**Отговор:** Защото бизнес логиката (`Application`) дефинира **какво** ѝ е необходимо (чрез интерфейси като `IEmailSender` и `IOrderRepository`), без да се интересува **как** е направено. `Infrastructure` е просто технически детайл (плъгин), който имплементира тези интерфейси. Ако утре смените SendGrid с Amazon SES, променяте само `Infrastructure`, без да докосвате бизнес логиката.

### Q3: Каква е разликата между Clean Architecture (хоризонтални слоеве) и Vertical Slice Architecture (вертикални резени)?
**Отговор:**
* **Clean Architecture** разделя кода хоризонтално по технически слоеве (`Domain`, `Application`, `Infrastructure`, `WebApi`). При добавяне на нова функционалност често пипате файлове в 4 различни проекта.
* **Vertical Slice Architecture** организира кода по бизнес функции (`Features/Orders/CreateOrder`, `Features/Orders/CancelOrder`), като всяка функция съдържа своя Command, Validator, Handler и Endpoint на едно място. Двата подхода често се комбинират успешно.

### Q4: Имаме ли нужда от `IRepository` над Entity Framework Core, след като самият `DbContext` вече имплементира Repository & Unit of Work?
**Отговор:** Ако използвате Clean Architecture и искате `Application` слоят да **няма референция към NuGet пакета на EF Core** (за да остане независим от базата данни и лесен за Unit тестване), тогава дефинирате тесни, специфични за бизнеса интерфейси (напр. `IOrderRepository` само с методите `GetByIdAsync` и `AddAsync`), а не огромен `IGenericRepository<T>`.

---

## 2. Скрити Капани при Рефакторинг

### Капан 1: Прекалено ранно абстрахиране (Over-Engineering)
* **Проблем:** Създавате интерфейс `IUserMapper` с една-единствена имплементация `UserMapper`, която никога няма да има втора версия и не прави външни I/O операции.
* **Правило:** Създавайте интерфейси основно за **граници със външния свят (I/O)** — бази данни, външни HTTP API-та, файлова система, време (`TimeProvider`), изпращане на имейли — или когато реално имате повече от една стратегия/имплементация.

### Капан 2: Циклични зависимости (Circular Dependencies)
* **Проблем:** `OrderService` инжектира `CustomerService`, а `CustomerService` инжектира `OrderService`. При старт ASP.NET Core хвърля `InvalidOperationException: A circular dependency was detected`.
* **Решение:** Извадете общата логика в трети малък клас или използвайте **Domain Events / MediatR**, за да комуникират двата модула без директна връзка помежду си.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 98. Common Errors, Anti-Patterns & Fixes](98-Common-Errors-Anti-Patterns-And-Fixes.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
