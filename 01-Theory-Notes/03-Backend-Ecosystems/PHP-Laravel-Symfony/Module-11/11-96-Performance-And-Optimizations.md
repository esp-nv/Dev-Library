[⬅️ 11-05-01. Eventual Consistency, Проекции и Replay CheatSheet](11-05-01-Eventual-Consistency-And-Projections-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-97. Distributed Systems, EDA & Multi-Tenancy Category Cheat Sheet](11-97-Category-Cheat-Sheet.md)

---

# 11-96. Distributed Systems, EDA & Multi-Tenancy Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Премахване на типичните тесни места при **PostgreSQL Row-Level Security (RLS)**, партидно обновяване на read проекции, почистване на `idempotency_keys` и `processed_events` без блокиране на продукционните заявки.

## 🧭 Съдържание на темата
* [1. Оптимизация 1: RLS политика с повторна оценка на ред срещу `(SELECT current_setting(...))` и водещ `tenant_id` индекс](#1-оптимизация-1-rls-политика-с-повторна-оценка-на-ред-срещу-select-current_setting-и-водещ-tenant_id-индекс)
* [2. Оптимизация 2: Единичен `INSERT` на събитие при replay срещу партидно обновяване (batch upsert)](#2-оптимизация-2-единичен-insert-на-събитие-при-replay-срещу-партидно-обновяване-batch-upsert)
* [3. Оптимизация 3: Еднократен `DELETE` на милиони изтекли ключове срещу партидно триене с `LIMIT`](#3-оптимизация-3-еднократен-delete-на-милиони-изтекли-ключове-срещу-партидно-триене-с-limit)
* [4. Оптимизация 4: Сравнение на разходите при различните стратегии за дедупликация](#4-оптимизация-4-сравнение-на-разходите-при-различните-стратегии-за-дедупликация)

---

## 1. ОПТИМИЗАЦИЯ 1: RLS ПОЛИТИКА С ПОВТОРНА ОЦЕНКА НА РЕД СРЕЩУ `(SELECT CURRENT_SETTING(...))` И ВОДЕЩ `TENANT_ID` ИНДЕКС

### Блок-схема на плана за изпълнение в PostgreSQL:
```text
❌ ИНДЕКС САМО ПО (created_at DESC) + ДИРЕКТНО current_setting():
   Сканира редовете на всички наематели ──► оценява функцията на всеки ред ──► изхвърля 99% от редовете

✅ ВОДЕЩ ИНДЕКС (tenant_id, created_at DESC, id DESC) + InitPlan ((SELECT ...)):
   InitPlan изчислява tenant_id веднъж за цялата заявка
   ──► Index Only / Index Scan директно в среза на конкретния наемател!
```

```sql
CREATE POLICY orders_tenant_isolation_fast ON orders
    USING (tenant_id = (SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid))
    WITH CHECK (tenant_id = (SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid));
```
*   **Защо е по-добре:** Обвиването в `(SELECT ...)` позволява на планировчика на PostgreSQL да кешира стойността като `InitPlan` веднъж на заявка вместо да я изчислява за всеки проверен ред.

---

## 2. ОПТИМИЗАЦИЯ 2: ЕДИНИЧЕН `INSERT` НА СЪБИТИЕ ПРИ REPLAY СРЕЩУ ПАРТИДНО ОБНОВЯВАНЕ (BATCH UPSERT)

### Блок-схема на пропускателната способност при replay:
```text
❌ 100 000 СЪБИТИЯ × ОТДЕЛЕН COMMIT НА СЪБИТИЕ:
   100 000 мрежови round-trip-а + 100 000 fsync записа в WAL ──► минути до часове

✅ ПАРТИДИ ПО 500 СЪБИТИЯ В ЕДНА ТРАНЗАКЦИЯ:
   200 транзакции ──► минимален брой WAL flush операции и десетки пъти по-бърз replay!
```
*   **Защо е по-добре:** При повторно изграждане на read модел латентността на отделното съобщение не е важна — важна е общата пропускателна способност без претоварване на диска.

---

## 3. ОПТИМИЗАЦИЯ 3: ЕДНОКРАТЕН `DELETE` НА МИЛИОНИ ИЗТЕКЛИ КЛЮЧОВЕ СРЕЩУ ПАРТИДНО ТРИЕНЕ С `LIMIT`

```php
<?php

declare(strict_types=1);

final readonly class IdempotencyPruner
{
    public function __construct(
        private \PDO \$pdo,
    ) {}

    public function pruneExpired(int batchSize = 1₀₀₀, int maxBatches = 50): int
    {
        stmt = this->pdo->prepare(
            'WITH doomed AS (
                 SELECT tenant_id, idempotency_key
                 FROM idempotency_keys
                 WHERE expires_at < NOW()
                 ORDER BY expires_at
                 LIMIT :batch_size
                 FOR UPDATE SKIP LOCKED
             )
             DELETE FROM idempotency_keys target
             USING doomed
             WHERE target.tenant_id = doomed.tenant_id
               AND target.idempotency_key = doomed.idempotency_key'
        );

        \$deletedTotal = 0;

        for (\$i = 0; i < maxBatches; \(i++) {\)stmt->bindValue(':batch_size', \(batchSize, \PDO::PARAM_INT);\)stmt->execute();

            deleted = stmt->rowCount();
            deletedTotal += deleted;

            if (deleted < batchSize) {
                break;
            }
        }

        return \$deletedTotal;
    }
}
```
*   **Защо е по-добре:** Кратките транзакции с `FOR UPDATE SKIP LOCKED` не блокират активните клиентски заявки и позволяват на `autovacuum` да освобождава страниците плавно.

---

## 4. ОПТИМИЗАЦИЯ 4: СРАВНЕНИЕ НА РАЗХОДИТЕ ПРИ РАЗЛИЧНИТЕ СТРАТЕГИИ ЗА ДЕДУПЛИКАЦИЯ

| Стратегия | Сигурност при срив | Цена на запис | Подходящ хоризонт на пазене |
| :--- | :--- | :--- | :--- |
| **PostgreSQL `processed_events` в същата транзакция** | Атомарна с бизнес промяната | 1 PK запис | `7` – `30` дни (или партиционирано по дата) |
| **Само Redis `SET NX EX`** | Риск от разминаване между Redis и БД | Много ниска | Краткотрайно потискане на шум |
| **Монотонна версия (`last_version < EXCLUDED.last_version`)** | Не изисква отделна таблица за стари версии | Нулев допълнителен запис | Постоянна защита от out-of-order събития |

---

[⬅️ 11-05-01. Eventual Consistency, Проекции и Replay CheatSheet](11-05-01-Eventual-Consistency-And-Projections-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-97. Distributed Systems, EDA & Multi-Tenancy Category Cheat Sheet](11-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 11-96. Distributed Systems, EDA & Multi-Tenancy Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
