[⬅️ Предишна](02-04-IoC-And-Dependency-Injection-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-01-Clean-And-Hexagonal-Architecture-Python.md)

---

# ⬡ 03-00. Clean & Hexagonal Architecture (Ports & Adapters) — Архитектура и Теория

**Резюме:** Езиково-независим архитектурен анализ на **Hexagonal Architecture (Ports & Adapters)** и **Clean Architecture**. Разглежда **Dependency Rule (Правилото на зависимостите)**, разделянето на вътрешното ядро (Domain & Application) от външната инфраструктура (Web, Database, Cloud SDK), разликата между **Driving (Primary)** и **Driven (Secondary)** портове и адаптери, както и границите на данните (DTO срещу Domain Entities).

---

## 1. Защо класическата трислойна архитектура (N-Tier) се чупи?

В традиционната трислойна архитектура (`UI -> Business Logic -> Data Access`) бизнес логиката директно зависи от слоя за достъп до данни (ORM модели, SQL таблици):

```text
❌ КЛАСИЧЕСКА ТРИСЛОЙНА АРХИТЕКТУРА (Database-Centric)
┌──────────────────────┐
│   Presentation / UI  │
└──────────┬───────────┘
           ▼
┌──────────────────────┐
│    Business Logic    │  ◄── Бизнес правилата са вързани за ORM моделите
└──────────┬───────────┘
           ▼
┌──────────────────────┐
│   Data Access (DB)   │  ◄── Базата данни е в центъра на системата
└──────────────────────┘
```

### Проблемите на този модел:
* **Domain Pollution:** Бизнес класовете се пълнят с инфраструктурни анотации/декоратори (`@Entity`, `[Table]`, JSON тагове).
* **Бавни тестове:** Невъзможно е да тестваш бизнес правила без да вдигаш база данни.
* **Висока цена на промяната:** Смяната на релационна база с NoSQL, или добавянето на gRPC / Message Queue вход към съществуващ REST API изисква пренаписване на бизнес логиката.

---

## 2. Основният закон: The Dependency Rule (Правилото на зависимостите)

И **Hexagonal Architecture** (Alistair Cockburn), и **Clean Architecture** (Robert C. Martin), и **Onion Architecture** (Jeffrey Palermo) стъпват върху едно и също фундаментално правило:

> **Правило на зависимостите (The Dependency Rule):**
> Всички зависимости в изходния код трябва да сочат **само навътре** — от външните детайли (инфраструктура, UI, драйвери) към вътрешното ядро (бизнес правила). Вътрешните слоеве **никога** не знаят нищо за външните.

```text
                    [ REST API / GraphQL ]      [ CLI / Message Worker ]
                              │                            │
                              ▼ (Driving Adapters)         ▼
                    ┌────────────────────────────────────────┐
                    │       <<Primary / Driving Ports>>      │
                    │     Use Cases / Application Services   │
                    │  ┌──────────────────────────────────┐  │
                    │  │        DOMAIN CORE (Ядро)        │  │
                    │  │  • Entities & Value Objects      │  │
                    │  │  • Domain Rules & Invariants     │  │
                    │  └──────────────────────────────────┘  │
                    │      <<Secondary / Driven Ports>>      │
                    │    Repository & Gateway Interfaces     │
                    └────────────────────────────────────────┘
                              │                            │
                              ▼ (Driven Adapters)          ▼
                    [ PostgreSQL / DynamoDB ]    [ S3 / Stripe / Email ]
```

---

## 3. Портове и Адаптери (Ports & Adapters)

В хексагоналната архитектура приложението се разглежда като **шестоъгълник (ядро)**, който комуникира с външния свят единствено чрез строго дефинирани **Портове**, за които се закачат **Адаптери**:

| Елемент | Роля в архитектурата | Примери |
| :--- | :--- | :--- |
| **Domain Core** *(Ядро)* | Чисти бизнес обекти (**Entities**, **Value Objects**), бизнес правила и валидации. Нулеви външни библиотеки. | `Order`, `Money`, `OrderStatus`, изчисляване на отстъпки. |
| **Driving (Primary) Ports** *(Входящи портове)* | Интерфейси или **Use Cases (Application Services)**, които дефинират *какво може да прави приложението*. | `PlaceOrderUseCase`, `CancelOrderCommand`. |
| **Driving (Primary) Adapters** *(Входящи адаптери)* | Превеждат външни сигнали (HTTP заявки, съобщения от опашка, CLI команди) в извиквания към Use Case. | REST Controllers, FastAPI Routes, SQS Consumers, GraphQL Resolvers. |
| **Driven (Secondary) Ports** *(Изходящи портове)* | Интерфейси, дефинирани от ядрото, които описват *от какво се нуждае приложението* от външния свят. | `OrderRepository`, `PaymentGateway`, `EventPublisher`. |
| **Driven (Secondary) Adapters** *(Изходящи адаптери)* | Конкретни реализации на изходящите портове чрез реални технологии (чрез **Dependency Injection**). | `PostgresOrderRepository`, `StripePaymentAdapter`, `S3StorageAdapter`. |

---

## 4. Слоеве в Clean Architecture (Отвътре навън)

1. **Entities (Enterprise Business Rules):**
   * Съдържат най-стабилните бизнес правила, които важат дори ако няма софтуер (напр. *„Поръчка не може да бъде потвърдена без артикули или с отрицателна сума“*).
   * Избягвайте **Anemic Domain Model** (класове само с getters/setters без поведение) — капсулирайте валидациите вътре в самите методи на обекта.
2. **Use Cases / Application Layer (Application Business Rules):**
   * Оркестрират потока за конкретен потребителски сценарий: зареждат Entity през Repository порт, извикват домейн метода му, запазват промяната и публикуват нотификация.
   * Оперират с **Input / Output DTOs** (Commands / Results), за да не изтичат вътрешни Entity обекти директно към външния свят.
3. **Interface Adapters (Controllers, Presenters, Gateways):**
   * Преобразуват данните от формата, удобен за външния свят (JSON, HTTP Request, SQL редове), във формата, удобен за Use Cases и Entities.
4. **Frameworks & Drivers (Най-външният слой):**
   * Уеб рамки (ASP.NET, Spring Boot, FastAPI, Express), ORM библиотеки, Cloud SDK клиенти и **Composition Root**, който свързва всички портове с адаптерите чрез DI.

---

## 5. Пресичане на границите (Data Crossing Boundaries)

Критично правило за поддържане на чиста архитектура е **да не преизползваме едни и същи модели навсякъде**:

* **API Request / Response DTO** *(в Driving Adapter)*: Валидира HTTP вход (напр. JSON полета) и форматира HTTP отговор.
* **Use Case Command / Result** *(в Application Layer)*: Чиста структура от данни, независима от HTTP или протокола.
* **Domain Entity / Value Object** *(в Domain Core)*: Пази бизнес инвариантите и поведението.
* **Persistence Entity / DB Record** *(в Driven Adapter)*: Описва колоните в таблицата на базата данни или документа в NoSQL.

> **Защо това е важно?** Ако промените името на колона в базата данни или добавите поле в JSON отговора на REST API-то, промяната остава изолирана в съответния адаптер и **не докосва** бизнес логиката.

---

## 6. Кога да използваме и кога да НЕ използваме Clean / Hexagonal Architecture?

| Подходяща е за ✅ | Прекалена е за ❌ |
| :--- | :--- |
| Системи със сложна и често променяща се бизнес логика. | Прости CRUD приложения без бизнес правила (само четене/писане в БД). |
| Дългосрочни продукти с множество интеграции (плащания, опашки, външни API-та). | Малки прототипи, MVP проекти за уикенд или еднократни миграционни скриптове. |
| Високи изисквания за покритие с бързи изолирани Unit тестове. | Тънки BFF (Backend-for-Frontend) проксита, които просто препращат заявки. |

---

[⬅️ Предишна](02-04-IoC-And-Dependency-Injection-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-01-Clean-And-Hexagonal-Architecture-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
