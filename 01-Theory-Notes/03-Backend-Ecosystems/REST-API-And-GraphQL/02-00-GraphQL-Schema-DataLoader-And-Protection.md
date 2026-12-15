[⬅️ Предишна](01-05-RESTful-API-Design-And-Production-PHP-Laravel.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-01-GraphQL-Schema-DataLoader-And-Protection-Python.md)

---

# 🕸️ 02-00. GraphQL Schema, Resolvers, Batching (DataLoader) & Query Protection (Теория и Архитектура)

**Резюме:** Архитектурно ръководство за проектиране на **надеждни, типизирани и защитени GraphQL услуги** в продукционна среда. Разглежда декларативното моделиране чрез **SDL (Schema Definition Language)**, разликата между **Queries**, **Mutations** и **Union/Payload резултати**, решаването на класическия **проблем N+1** чрез **Batching DataLoader (Event Loop / Microtask coalescing)**, както и защитните бариери срещу злонамерени или тежки заявки (**Query Depth Limiting**, **Query Complexity / Cost Analysis** и **Introspection Control**).

---

## 1. Архитектура на GraphQL Изпълнението (Execution Pipeline)

Всяка GraphQL заявка преминава през пет последователни фази преди да върне JSON отговор:

```text
┌────────────────────────────────────────────────────────────────────────────┐
│ 1. PARSING & LEXING (Текст -> Abstract Syntax Tree / AST)                  │
│ Превръща суровата GraphQL заявка в структурирано дърво от възли.           │
└─────────────────────────────────────┬──────────────────────────────────────┘
                                      ▼
┌────────────────────────────────────────────────────────────────────────────┐
│ 2. STATIC VALIDATION & SECURITY GATES (Преди изпълнение!)                  │
│ • Проверка спрямо SDL схемата (типове, аргументи, фрагменти)               │
│ • Max Query Depth Check (напр. <= 6 нива)                                  │
│ • Query Complexity / Cost Budget (напр. <= 1000 точки)                     │
└─────────────────────────────────────┬──────────────────────────────────────┘
                                      ▼
┌────────────────────────────────────────────────────────────────────────────┐
│ 3. EXECUTION & RESOLVER TREE (Обхождане от корена надолу)                  │
│ Извиква полеви резолвъри ниво по ниво (Breadth-First / Tick-by-Tick).      │
└─────────────────────────────────────┬──────────────────────────────────────┘
                                      ▼
┌────────────────────────────────────────────────────────────────────────────┐
│ 4. BATCHING & PER-REQUEST CACHING (DataLoader Layer)                       │
│ Събира всички ключове от текущия цикъл в една заявка: WHERE id IN (...)    │
└─────────────────────────────────────┬──────────────────────────────────────┘
                                      ▼
┌────────────────────────────────────────────────────────────────────────────┐
│ 5. SERIALIZATION & ERROR MASKING                                           │
│ Формира {"data": {...}, "errors": [...]} и скрива вътрешни stack traces.   │
└────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Schema-First Дизайн (SDL) и Типизирани Грешки при Мутации

В GraphQL транспортният HTTP статус почти винаги е `200 OK`, затова бизнес грешките при мутации не бива да разчитат единствено на горния масив `errors`. В продукция се използва **Union Payload Pattern**:

```graphql
scalar DateTime
scalar Decimal

enum OrderStatus {
  PENDING
  CONFIRMED
  SHIPPED
  CANCELLED
}

type Customer {
  id: ID!
  email: String!
  fullName: String!
}

type Order {
  id: ID!
  status: OrderStatus!
  totalAmount: Decimal!
  currency: String!
  customer: Customer!
}

input CreateOrderInput {
  customerId: ID!
  totalAmount: Decimal!
  currency: String!
}

type ValidationError {
  field: String!
  message: String!
}

type CreateOrderSuccess {
  order: Order!
}

type CreateOrderFailure {
  code: String!
  message: String!
  validationErrors: [ValidationError!]!
}

union CreateOrderPayload = CreateOrderSuccess | CreateOrderFailure

type Query {
  order(id: ID!): Order
  orders(first: Int = 20): [Order!]!
}

type Mutation {
  createOrder(input: CreateOrderInput!): CreateOrderPayload!
}
```

### Защо Union Payload е по-добър от хвърляне на изключения?
* **Самодокументиращ се договор:** Клиентът вижда директно в схемата какви бизнес откази са възможни.
* **Типобезопасна обработка (`... on CreateOrderFailure`):** Клиентският код обработва валидационни грешки като нормални типизирани данни, а масивът `errors` се запазва само за неочаквани системни или инфраструктурни сривове.

---

## 3. Проблемът N+1 и Механизмът на DataLoader

Когато клиент поиска списък от N поръчки и за всяка от тях поиска полето `customer`, наивният резолвър изпълнява 1 + N заявки към базата данни:

```text
НАИВЕН ПОДХОД (N + 1 заявки):
  1. SELECT * FROM orders LIMIT 50;             -- 1 заявка (връща 50 поръчки)
  2. SELECT * FROM customers WHERE id = 101;    -- +1 заявка
  3. SELECT * FROM customers WHERE id = 102;    -- +1 заявка
  ...
  51. SELECT * FROM customers WHERE id = 150;   -- Общо: 51 заявки!

DATALOADER ПОДХОД (2 заявки):
  1. SELECT * FROM orders LIMIT 50;             -- 1 заявка (връща 50 поръчки)
  2. [Batch Coalescing: събира уникалните ID-та: {101, 102, ..., 150}]
  3. SELECT * FROM customers WHERE id IN (101, 102, ..., 150); -- Общо: 2 заявки!
```

### Трите железни правила на DataLoader:
1. **Batching (Групиране):** Всички повиквания на `.load(key)` в рамките на един и същи tick / вълна на изпълнение се обединяват в единен списък `keys` и се подават на `batchLoadFn(keys)`.
2. **Строго съответствие по ред и дължина:** `batchLoadFn(keys)` **задължително** връща масив/списък със същата дължина и в същия ред като входните `keys` (ако ключ липсва, на неговата позиция стои `null` или грешка).
3. **Per-Request Живот (Никога глобален Singleton!):** Кешът в DataLoader съществува **само в рамките на една HTTP заявка**, за да не се смесват права за достъп между различни потребители и да не се сервират остарели данни.

---

## 4. Защита на GraphQL Сървъра (Query Protection)

Тъй като клиентът контролира структурата на заявката, без ограничения единичен HTTP `POST` може да свали сървъра чрез циклично влагане (`customer -> orders -> customer -> orders...`):

| Защитен Механизъм | Какво предотвратява | Как работи |
| :--- | :--- | :--- |
| **Query Depth Limiting** | Безкрайно дълбоки рекурсивни заявки (DoS). | Обхожда AST дървото на заявката и отхвърля изпълнението, ако вложеността надвиши прага (напр. `maxDepth = 6`). |
| **Query Complexity / Cost** | Широки заявки с множество скъпи списъци. | Всяко поле има тегло (напр. скалар = `1`, списък `orders(first: 50)` = `1 + 50 * childCost`). Ако общата цена надвиши бюджета (`maxCost = 1000`), заявката се спира преди да стигне до БД. |
| **Disable Introspection** | Разузнаване на вътрешната схема в продукция. | Изключва `__schema` и `__type` заявките в `production` среда. |
| **Persisted Queries** | Произволни ad-hoc заявки от непознати клиенти. | Клиентът изпраща само SHA-256 хеш на предварително одобрена заявка. |

---

## 5. Навигация към Езиковите Имплементации

* 🐍 **Python 3.11+:** [02-01-GraphQL-Schema-DataLoader-And-Protection-Python.md](02-01-GraphQL-Schema-DataLoader-And-Protection-Python.md) — `asyncio` Batching DataLoader, AST Depth & Complexity Guard, интеграция със Strawberry GraphQL & `pytest` тестове.
* 🔷 **C# / .NET 8+:** [02-02-GraphQL-Schema-DataLoader-And-Protection-CSharp.md](02-02-GraphQL-Schema-DataLoader-And-Protection-CSharp.md) — `TaskCompletionSource` Batching DataLoader, Query Depth/Cost Analyzer, интеграция с HotChocolate & `xUnit` тестове.
* 🟨 **JavaScript / Node.js 20+:** [02-03-GraphQL-Schema-DataLoader-And-Protection-JavaScript.md](02-03-GraphQL-Schema-DataLoader-And-Protection-JavaScript.md) — `queueMicrotask` DataLoader, Query Protection Guard, интеграция с Apollo Server 4 & `node:test` тестове.
* ☕ **Java 21+:** [02-04-GraphQL-Schema-DataLoader-And-Protection-Java.md](02-04-GraphQL-Schema-DataLoader-And-Protection-Java.md) — `CompletableFuture` Batching DataLoader, Depth & Cost Validator, интеграция със Spring for GraphQL & `JUnit 5` тестове.
* 🐘 **PHP 8.3+ / Laravel 11+:** [02-05-GraphQL-Schema-DataLoader-And-Protection-PHP-Laravel.md](02-05-GraphQL-Schema-DataLoader-And-Protection-PHP-Laravel.md) — Deferred Batching DataLoader, Query Depth/Complexity Guard, интеграция с Nuwave Lighthouse & `PHPUnit` тестове.

---

[⬅️ Предишна](01-05-RESTful-API-Design-And-Production-PHP-Laravel.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-01-GraphQL-Schema-DataLoader-And-Protection-Python.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
