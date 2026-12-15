[⬅️ Предишна](00-00-Software-Architecture-And-Design-Patterns-Intro.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-01-SOLID-And-Clean-Architecture-Python.md)

---

# 🧱 01-00. SOLID Principles & Clean / Hexagonal Architecture (Теория и Архитектура)

**Резюме:** Фундаментално ръководство за проектиране на **чист, модулен и тестваем софтуер**, независим от фреймуърци, бази данни и външни API-та. Покрива петте **SOLID** принципа с конкретни признаци за нарушение и решения, сравнение между класическата **Layered (N-Tier)** архитектура, **Hexagonal Architecture (Ports & Adapters)** и **Clean Architecture (Onion)**, **The Dependency Rule** (Посока на зависимостите), **Composition Root** и изолирано тестване без инфраструктура.

---

## 1. Петте Принципа на SOLID

SOLID не са академични догми, а защитни механизми срещу **твърдост (Rigidity)**, **крехкост (Fragility)** и **неподвижност (Immobility)** на кода при промяна на изискванията:

| Принцип | Дефиниция | Симптом при нарушение | Архитектурно решение |
| :--- | :--- | :--- | :--- |
| **S — Single Responsibility (SRP)** | Един клас/модул трябва да има **една-единствена причина за промяна** (един актьор/бизнес роля). | „God Class“ `OrderService`, който валидира, смята отстъпки, пише в SQL и праща имейли. | Разделяне на `OrderPricingPolicy`, `OrderRepository` и `NotificationPort`. |
| **O — Open/Closed (OCP)** | Софтуерните единици са **отворени за разширяване, но затворени за модификация**. | Дълги `if / else` или `switch` вериги по `paymentType` при добавяне на нов метод. | Полиморфен интерфейс `PaymentProcessor` + регистрация на нови имплементации. |
| **L — Liskov Substitution (LSP)** | Подтиповете трябва да са **напълно заменяеми** за базовите си типове без промяна на коректността. | Подклас хвърля `NotSupportedException` или променя предусловията/постусловията. | Препроектиране на йерархията или предпочитане на **композиция пред наследяване**. |
| **I — Interface Segregation (ISP)** | Клиентите не бива да зависят от методи, които **не използват**. | „Дебел“ интерфейс `IWorker` с методи `Work()`, `Eat()`, `ApproveBudget()`. | Малки, кохезивни ролеви интерфейси (`IWorkable`, `IBudgetApprover`). |
| **D — Dependency Inversion (DIP)** | Модулите от високо ниво **не зависят от детайлите** — и двата зависят от **абстракции**. | `CheckoutUseCase` инстанцира директно `new PostgresOrderRepo()` и `new StripeClient()`. | `CheckoutUseCase` дефинира интерфейс (Port), а инфраструктурата го имплементира (Adapter). |

---

## 2. От Layered (N-Tier) към Clean & Hexagonal Architecture

В традиционната **трислойна архитектура** (`UI -> Business Logic -> Data Access`) бизнес логиката зависи транзитивно от базата данни и ORM модела. **Clean Architecture** и **Hexagonal Architecture (Ports & Adapters)** обръщат тази зависимост чрез **DIP**:

```text
  КЛАСИЧЕСКА LAYERED АРХИТЕКТУРА        CLEAN / HEXAGONAL АРХИТЕКТУРА (PORTS & ADAPTERS)
 ┌───────────────────────────────┐      ┌───────────────────────────────────────────────────┐
 │      Presentation / API       │      │  Driving Adapters (REST, GraphQL, CLI, Queue)     │
 └───────────────┬───────────────┘      └─────────────────────────┬─────────────────────────┘
                 ▼                                                │ извикват
 ┌───────────────────────────────┐      ┌─────────────────────────▼─────────────────────────┐
 │        Business Logic         │      │  APPLICATION CORE (Use Cases + Domain Entities)   │
 └───────────────┬───────────────┘      │  • Няма зависимости към DB, HTTP или Frameworks   │
                 ▼                      │  • Дефинира Ports (Interfaces)                    │
 ┌───────────────────────────────┐      └─────────────────────────▲─────────────────────────┘
 │    Database / ORM (Център)    │                                │ имплементират (DIP)
 └───────────────────────────────┘      ┌─────────────────────────┴─────────────────────────┐
                                        │  Driven Adapters (PostgreSQL, Redis, Stripe, SMTP)│
                                        └───────────────────────────────────────────────────┘
```

### The Dependency Rule (Правилото за посоката на зависимостите)
> **Златно правило:** Зависимостите в изходния код могат да сочат **само навътре** — от външните инфраструктурни слоеве към вътрешното бизнес ядро. Вътрешният кръг (`Domain` и `Application`) **никога** не импортира класове, анотации или типове от външните кръгове (`Web`, `Database`, `Cloud SDK`).

---

## 3. Анатомия на Слоевете в Clean / Hexagonal Architecture

1. **Domain Layer (Най-вътрешен кръг):**
   * Съдържа **Entities**, **Value Objects** (напр. `Money`, `Email`, `OrderId`), **Domain Services** и бизнес правила (инварианти), които важат независимо от това дали системата има уеб интерфейс или работи като конзолно приложение.
2. **Application Layer (Use Cases / Interactors):**
   * Оркестрира конкретните потребителски сценарии (напр. `PlaceOrderUseCase`, `RefundPaymentUseCase`).
   * Дефинира **Input Ports** (как се извиква Use Case-ът) и **Output / Driven Ports** (интерфейси за персистенция, плащания, събития).
3. **Interface Adapters Layer:**
   * Преобразува данните от външния формат (HTTP DTO, JSON, gRPC Protobuf) към чистите входни модели на Use Case-а и обратно.
   * Имплементира Driven Ports чрез конкретни технологии (`PostgresOrderRepository`, `StripePaymentAdapter`).
4. **Frameworks, Drivers & Composition Root (Най-външен кръг):**
   * Уеб сървърът (FastAPI, ASP.NET Core, Express/Fastify, Spring Boot), SQL драйверите и **Composition Root** (мястото при стартиране на приложението, където чрез Dependency Injection се свързват конкретните адаптери към Use Case-ите).

---

## 4. Сравнителна Матрица: Кога кой подход е оправдан?

| Критерий | Transaction Script / Simple CRUD | Layered (N-Tier) | Clean / Hexagonal Architecture |
| :--- | :--- | :--- | :--- |
| **Сложност на домейна** | Ниска (прости форми и таблици) | Ниска до средна | **Висока** (богати бизнес правила и инварианти) |
| **Скорост на първоначален старт** | **Най-бърза** | Бърза | Умерена (повече интерфейси и DTO мапинг) |
| **Тестваемост без БД / Мрежа** | Ниска (изисква интеграционни тестове) | Средна (тежко мокване на ORM) | **Изключителна** (милисекундни unit тестове в паметта) |
| **Подмяна на инфраструктура** | Скъпа (пренаписване на логика) | Трудна | **Лесна** (смяна само на Adapter-а в Composition Root) |
| **Дългосрочна поддръжка** | Бърза деградация при растеж | Умерена | **Висока** при екипи и сложни продукти |

---

## 5. Чести Анти-Шаблони и Грешки при Внедряване

* **Anemic Domain Model (Анемичен домейн):** Entities са просто кутии с getters/setters без валидация, а цялата бизнес логика е изнесена в огромни процедурни Service класове. *Решение:* Капсулирайте инвариантите вътре в самите Entities и Value Objects.
* **Leaky Abstractions (Протичащи абстракции):** Интерфейсът `IOrderRepository` връща `IQueryable<Order>` (EF Core), `QuerySet` (Django) или SQL cursor. *Решение:* Портовете трябва да приемат и връщат само **Domain обекти** и чисти колекции.
* **Over-Engineering на прости CRUD модули:** Прилагане на 4 слоя, 6 интерфейса и 3 нива DTO мапинг за административна таблица без бизнес логика. *Решение:* Прилагайте Clean/Hexagonal селективно за core домейните с висока бизнес стойност.

---

## 6. Навигация към Имплементациите по Езици

* 🐍 **Python 3.11+:** [01-01-SOLID-And-Clean-Architecture-Python.md](01-01-SOLID-And-Clean-Architecture-Python.md) — `Protocol` Ports, Immutable `Money` Value Object, `PlaceOrderUseCase`, In-Memory vs. Adapter имплементации & `pytest` тестове.
* 🔷 **C# / .NET 8+:** [01-02-SOLID-And-Clean-Architecture-CSharp.md](01-02-SOLID-And-Clean-Architecture-CSharp.md) — C# `record` Value Objects, Ports & Adapters, OCP Discount Strategies, Composition Root & xUnit тестове.
* 🟨 **JavaScript / Node.js 20+:** [01-03-SOLID-And-Clean-Architecture-JavaScript.md](01-03-SOLID-And-Clean-Architecture-JavaScript.md) — Чисти ES модули без фреймуърк зависимости, Dependency Injection чрез фабрики, Adapter Pattern & `node:test` тестове.
* ☕ **Java 21+:** [01-04-SOLID-And-Clean-Architecture-Java.md](01-04-SOLID-And-Clean-Architecture-Java.md) — Java `record` & `sealed` интерфейси за Domain грешки, Hexagonal Use Case, Strategy Pattern & JUnit 5 тестове.

---

[⬅️ Предишна](00-00-Software-Architecture-And-Design-Patterns-Intro.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-01-SOLID-And-Clean-Architecture-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
