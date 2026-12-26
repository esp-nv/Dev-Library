[⬅️ 12-96. Цялостен бюджет на латентността по слоеве](12-96-Performance-And-Optimizations.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-98. Типични грешки при сглобяване на платформата и бързи корекции](12-98-Common-Errors-And-Fixes.md)

---

# 12-97. Финален сборен справочник на поредицата (`Module 01`–`Module 12`)

**Цел:** Една страница за бърза справка по време на проектиране, code review и дежурство — събира основните решения, инварианти, конфигурации и команди от `Module 01` до `Module 12`.

## 🧭 Съдържание на темата
* [1. Карта на инвариантите по модули (`Module 01`–`Module 12`)](#1-карта-на-инвариантите-по-модули-module-01module-12)
* [2. Златни шаблони за PHP 8.3+](#2-златни-шаблони-за-php-83)
* [3. Златни шаблони за PostgreSQL 16+ (RLS, Idempotency, Outbox)](#3-златни-шаблони-за-postgresql-16-rls-idempotency-outbox)
* [4. Runtime, доставка и експлоатация на един екран](#4-runtime-доставка-и-експлоатация-на-един-екран)
* [5. Бърза команда за ежедневна проверка](#5-бърза-команда-за-ежедневна-проверка)

---

## 1. КАРТА НА ИНВАРИАНТИТЕ ПО МОДУЛИ (`MODULE 01`–`MODULE 12`)

| Модули | Област | Задължителен стандарт в продукция |
| :--- | :--- | :--- |
| **`Module 01`–`03`** | PHP 8.3+, типове и домейн модел | `declare(strict_types=1);`, `final readonly` DTO/Value Objects, пари в минимални единици (`int`), инжектиран `ClockInterface` |
| **`Module 04`–`06`** | HTTP, сигурност и валидация | `tenant_id` само от верифициран JWT, лимит на размера на тялото на proxy слоя, `hash_equals` при сравнение на хешове и подписи |
| **`Module 07`–`08`** | PostgreSQL, индекси и транзакции | Водещ `tenant_id` в съставните индекси, `statement_timeout`, `idle_in_transaction_session_timeout`, `CREATE INDEX CONCURRENTLY` |
| **`Module 09`–`10`** | Runtime, контейнери, CI/CD и наблюдаемост | Multi-stage образ с `USER www-data`, `read_only: true`, `opcache.validate_timestamps=0`, `composer audit --locked`, JSON логове с `trace_id` |
| **`Module 11`** | Разпределени системи, EDA и Multi-Tenancy | `FORCE ROW LEVEL SECURITY` с `set_config(..., true)`, `Idempotency-Key`, Transactional Outbox (`SKIP LOCKED`), `processed_events` |
| **`Module 12`** | Цялостна референтна система (`OrderFlow`) | Модулен монолит с автоматичен тест за границите, Expand–Contract миграции, SLO прагове и проверен restore drill |

---

## 2. ЗЛАТНИ ШАБЛОНИ ЗА PHP 8.3+

```php
<?php

declare(strict_types=1);

// 1. Неизменяем Value Object / команда без скрито състояние
final readonly class MoneyMinor
{
    public function __construct(
        public int $amount,
        public string $currency,
    ) {
        if ($amount <= 0 || strlen($currency) !== 3) {
            throw new \InvalidArgumentException('Invalid monetary amount or currency.');
        }
    }
}

// 2. Стриктна JSON работа без тихо връщане на false/null
$encoded = json_encode($payload, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
$decoded = json_decode($encoded, true, 512, JSON_THROW_ON_ERROR);

// 3. Сравнение на SHA-256 хеш без timing утечка
$matches = hash_equals($storedHash, $incomingHash);
```

---

## 3. ЗЛАТНИ ШАБЛОНИ ЗА POSTGRESQL 16+ (RLS, IDEMPOTENCY, OUTBOX)

```sql
-- 1. Локален tenant контекст за текущата транзакция (безопасен зад PgBouncer)
SELECT set_config('app.tenant_id', :tenant_id, true);

-- 2. RLS политика с InitPlan подзаявка
CREATE POLICY tenant_isolation ON orders
    USING (tenant_id = (SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid))
    WITH CHECK (tenant_id = (SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid));

-- 3. Партидно взимане от outbox_events без блокиране между worker-и
WITH claimed AS (
    SELECT event_id
    FROM outbox_events
    WHERE published_at IS NULL
    ORDER BY occurred_at, event_id
    LIMIT :batch_size
    FOR UPDATE SKIP LOCKED
)
SELECT e.*
FROM outbox_events e
JOIN claimed c ON c.event_id = e.event_id
ORDER BY e.occurred_at, e.event_id;

-- 4. Идемпотентна защита от страна на consumer-а (в същата транзакция с бизнес записа)
INSERT INTO processed_events (consumer_name, event_id)
VALUES (:consumer_name, :event_id)
ON CONFLICT (consumer_name, event_id) DO NOTHING;
```

---

## 4. RUNTIME, ДОСТАВКА И ЕКСПЛОАТАЦИЯ НА ЕДИН ЕКРАН

| Слой | Ключов параметър | Целева стойност |
| :--- | :--- | :--- |
| **Таймаути (отвън навътре)** | Proxy -> PHP-FPM -> PostgreSQL | `15 s` -> `10 s` -> `5 s` |
| **PHP OPcache** | `validate_timestamps` / `memory_consumption` | `0` / `256M` (при неизменяем образ) |
| **Worker жизнен цикъл** | `--max-runtime` / `stop_grace_period` | `300 s` / `30 s` |
| **SLO (`POST /api/v1/orders`)** | Наличност / `p99` / най-старо outbox събитие | `>= 99.95%` / `<= 250 ms` / `<= 5 s` |
| **Миграции** | Последователност при промяна на колона | `Expand` -> `Dual-write` -> `Backfill` -> `Switch reads` -> `Contract` |

---

## 5. БЪРЗА КОМАНДА ЗА ЕЖЕДНЕВНА ПРОВЕРКА

```bash
composer validate --strict \
  && composer audit --locked \
  && vendor/bin/phpstan analyse --level=max \
  && vendor/bin/phpunit --testsuite Unit,Architecture
```

---

[⬅️ 12-96. Цялостен бюджет на латентността по слоеве](12-96-Performance-And-Optimizations.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-98. Типични грешки при сглобяване на платформата и бързи корекции](12-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 12-97. Финален сборен справочник на поредицата (`Module 01`–`Module 12`)
