[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 01-01. SOLID Принципи — Syntax](01-01-Syntax-SOLID-Principles.md) | [➡️ Следваща: 02-01. Clean Architecture в ASP.NET Core — Syntax](02-01-Syntax-Clean-Architecture-ASPNET.md)

---

# 🧩 02-00. Clean Architecture, Onion & Hexagonal (Теория)

> **Резюме:** **Clean Architecture** (както и сродните ѝ модели **Onion** и **Hexagonal / Ports & Adapters**) организира приложението в концентрични слоеве около бизнес правилата. Основният закон е **The Dependency Rule**: вътрешните слоеве дефинират бизнес логиката и интерфейсите, а външните слоеве (база данни, уеб сървър, външни API-та) ги имплементират.

---

## 1. Четирите Слоеве на Clean Architecture (Отвътре Навън)

Представете си приложението като четири концентрични кръга, където всеки кръг има строго определена роля и позволени референции:

| Слой (Проект в Solution) | Какво съдържа? | Кои проекти може да реферира? | Какво е ЗАБРАНЕНО вътре? |
| :--- | :--- | :--- | :--- |
| **1. `Domain` (Ядро)** | Entities (`Order`), Value Objects (`Money`), Domain Exceptions, Enums, основни бизнес правила | **Никои!** (0 референции към други проекти) | EF Core, SQL, HTTP, JSON атрибути, външни NuGet пакети |
| **2. `Application` (Use Cases)** | Бизнес сценарии (`CreateOrder`), DTO модели, валидации, интерфейси (`IOrderRepository`, `IEmailSender`) | **Само `Domain`** | Конкретна база данни (`DbContext`), SMTP сървъри, HTTP контролери |
| **3. `Infrastructure` (Адаптери)** | `AppDbContext` (EF Core), имплементации на репозиторита, имейл клиенти, плащания (Stripe), файлова система | **`Application`** *(и транзитивно `Domain`)* | HTTP контролери, UI логика |
| **4. `WebApi` / `Presentation` (Вход)** | REST Controllers / Minimal APIs, Middleware, `Program.cs` (DI конфигурация), Swagger | **`Application`** и **`Infrastructure`** *(за DI регистрация)* | Директни SQL заявки или сложна бизнес логика |

---

## 2. Как Работи „Обръщането“ на Базата Данни? (Ports & Adapters)

Начинаещите често питат: *„Щом `Application` слоят не познава `Infrastructure` и базата данни, как тогава запазва поръчката в SQL?“*

Отговорът е **Dependency Inversion (принципът D от SOLID)**, който в Hexagonal Architecture се нарича **Ports & Adapters**:
1. **Port (Порт):** В слоя `Application` (или `Domain`) дефинирате **интерфейс** — например `IOrderRepository` с метод `AddAsync(Order order)`. Бизнес логиката работи само с този интерфейс.
2. **Adapter (Адаптер):** В слоя `Infrastructure` създавате класа `EfOrderRepository : IOrderRepository`, който използва Entity Framework Core, за да запише обекта в PostgreSQL / SQL Server.
3. **Свързване при старт (`Program.cs`):** При стартиране на приложението Dependency Injection контейнерът казва: *„Когато някой поиска `IOrderRepository`, подай му `EfOrderRepository`“*.

---

## 3. Кога да Използваме Clean Architecture (И Кога Не)?

* **Използвайте Clean Architecture, когато:**
  * Изграждате дългосрочна бизнес система с богата логика, правила и валидации.
  * Искате да пишете бързи **Unit тестове** на бизнес логиката без да вдигате реална база данни.
  * Очаквате системата да расте и да добавя нови интеграции (напр. плащания, опашки, различни клиенти).
* **Не я използвайте (избягвайте Over-engineering), когато:**
  * Пишете просто **CRUD приложение** без бизнес логика (само четене и запис на таблици), микриращ скрипт или прототип за 2 дни. Там обикновен **Vertical Slice** или двуслоен проект е много по-бърз и чист.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 01-01. SOLID Принципи — Syntax](01-01-Syntax-SOLID-Principles.md) | [➡️ Следваща: 02-01. Clean Architecture в ASP.NET Core — Syntax](02-01-Syntax-Clean-Architecture-ASPNET.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
