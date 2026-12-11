[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-02-01. Express.js & Middleware — Syntax](01-02-01-Syntax-ExpressJS-Routing-And-Middleware.md) | [➡️ Следваща: 01-03-01. Prisma ORM & PostgreSQL — Syntax](01-03-01-Syntax-Relational-Databases-And-Prisma-ORM.md)

---

# 🟩 01-03-00. Relational Databases & Prisma ORM (Теория)

> **Резюме:** Свързването на Node.js с релационни бази данни като **PostgreSQL** изисква управление на мрежови връзки (Connection Pooling), защита от SQL Injection и синхронизация между обектния модел в JavaScript и таблиците в базата. Този урок разглежда архитектурата на **Prisma ORM**, декларативното моделиране чрез **`schema.prisma`**, жизнения цикъл на миграциите, релационните модели и класическия проблем **N+1 Queries**.

---

## 1. Нива на Абстракция при Работа с Бази Данни в Node.js

При интеграция на Node.js с PostgreSQL съществуват три основни подхода:

| Подход | Примери | Предимства | Недостатъци |
| :--- | :--- | :--- | :--- |
| **Raw SQL Drivers** | `pg` (`node-postgres`) | Максимална скорост, пълен контрол върху SQL | Липса на типов контрол, ръчно мапване на резултати и миграции |
| **Query Builders** | `Knex.js`, `Kysely` | Програмно конструиране на SQL, по-малко „магия“ | Ръчно поддържане на релации и обектни графове |
| **Next-Gen ORM** | **Prisma ORM**, `Drizzle` | Декларативна схема, автоматични миграции, пълно TypeScript/IDE автодовършване | Генерираните заявки понякога са по-тежки при сложни аналитични отчети |

---

## 2. Архитектура на Prisma ORM

За разлика от класическите ORM библиотеки (като Sequelize или TypeORM), които дефинират моделите чрез JavaScript класове и декоратори, **Prisma** използва **Schema-First** архитектура, състояща се от три основни инструмента:

1. **Prisma Schema (`schema.prisma`):** Единен декларативен файл, в който се описват източникът на данни (`datasource`), генераторът (`generator`) и моделите на таблиците (`model`).
2. **Prisma Migrate:** Система за версиониране на базата данни. Сравнява текущото състояние на `schema.prisma` с историята в базата и генерира чисти, детерминистични `.sql` миграционни файлове.
3. **Prisma Client:** Автоматично генериран, строго типизиран клиент (`@prisma/client`), адаптиран конкретно към вашите модели. При всяка промяна в схемата `npx prisma generate` обновява типовете и методите му.

```text
[schema.prisma] ──(prisma migrate dev)──▶ [PostgreSQL Tables (.sql)]
       │
       └──(prisma generate)──────▶ [PrismaClient (Typed JS/TS API)]
```

---

## 3. Connection Pooling и Singleton Инстанция

Отварянето на нова TCP връзка и TLS ръкостискане към PostgreSQL при всяка HTTP заявка отнема десетки милисекунди и бързо изчерпва лимита на сървъра (`max_connections`, стандартно 100 в PostgreSQL).

* **Connection Pool:** `PrismaClient` автоматично поддържа вътрешен пул от отворени връзки, които се преизползват между заявките.
* **Правило за единична инстанция (Singleton):** В приложението трябва да съществува **само една инстанция** на `new PrismaClient()` в отделен модул (напр. `src/config/prisma.js`), която се импортира навсякъде. Създаването на `new PrismaClient()` вътре в Express route handler води до изчерпване на връзките (`Too many clients already`).

---

## 4. Релационно Моделиране и Проблемът N+1

В релационните бази данни връзките между таблиците се изграждат чрез **външни ключове (Foreign Keys)**:

* **1:1 (One-to-One):** Напр. `User` и `Profile` (външният ключ `userId` има ограничение `@unique`).
* **1:N (One-to-Many):** Напр. един `User` има много `Post` записи (`Post` съдържа `authorId` и релация `@relation(fields: [authorId], references: [id])`).
* **N:M (Many-to-Many):** Реализира се чрез свързваща таблица (Join Table) — напр. `Post` и `Tag` през `PostTag` (или имплицитно от Prisma).

### Капанът на N+1 Queries:
Възниква, когато извлечете списък от `N` родителски записа с **1 заявка** (напр. 50 потребителя) и след това в цикъл изпълните по **1 отделна заявка** за всеки от тях, за да заредите постовете му (общо `1 + 50 = 51` заявки към базата).
* **Решение в Prisma:** Използвайте **`include`** или **`select`**, с които Prisma зарежда релационните данни в минимален брой оптимизирани заявки (2 заявки с `WHERE id IN (...)` вместо 51).

---

## 5. Транзакции (ACID) в Prisma

Когато една бизнес операция променя няколко таблици едновременно (напр. превод на средства: намаляване на баланс А + увеличаване на баланс Б + запис в одит лог), тя трябва да се изпълни **атомарно** (или всичко успява, или всичко се отменя с `ROLLBACK`).

Prisma поддържа два вида транзакции:
1. **Sequential Operations (`prisma.$transaction([op1, op2])`):** Изпълнява масив от независими Prisma заявки в една база-данни транзакция.
2. **Interactive Transactions (`prisma.$transaction(async (tx) => { ... })`):** Позволява изпълнение на произволна JavaScript логика, проверки и условни заявки между отделните SQL операции, използвайки транзакционния клиент `tx`.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-02-01. Express.js & Middleware — Syntax](01-02-01-Syntax-ExpressJS-Routing-And-Middleware.md) | [➡️ Следваща: 01-03-01. Prisma ORM & PostgreSQL — Syntax](01-03-01-Syntax-Relational-Databases-And-Prisma-ORM.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
