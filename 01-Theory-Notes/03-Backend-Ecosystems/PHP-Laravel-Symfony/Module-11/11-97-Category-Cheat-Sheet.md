[⬅️ 11-96. Distributed Systems, EDA & Multi-Tenancy Оптимизации](11-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-98. Distributed Systems, EDA & Multi-Tenancy Common Errors & Fixes](11-98-Common-Errors-And-Fixes.md)

---

# 11-97. Distributed Systems, EDA & Multi-Tenancy Category Cheat Sheet: Пълно обобщение по категории

**Цел:** Справочник на задължителните метаданни във всяко домейново събитие, матрица за избор на модел за изолация на наематели и канонично хеширане на JSON тяло за `Idempotency-Key`.

## 🧭 Съдържание по категории
* [1. Категория 1: Задължителни полета в Event Envelope](#1-категория-1-задължителни-полета-в-event-envelope)
* [2. Категория 2: Бърз избор между Idempotency, Saga и Projection](#2-категория-2-бърз-избор-между-idempotency-saga-и-projection)
* [3. Категория 3: Каноничен JSON хеш за `Idempotency-Key`](#3-категория-3-каноничен-json-хеш-за-idempotency-key)

---

## 1. КАТЕГОРИЯ 1: ЗАДЪЛЖИТЕЛНИ ПОЛЕТА В EVENT ENVELOPE

| Поле | Тип | Предназначение |
| :--- | :--- | :--- |
| **`event_id`** | `UUID` | Ключ за дедупликация в `processed_events` |
| **`event_type`** | `string` (напр. `order.placed`) | Логическо име на факта, независимо от името на PHP класа |
| **`schema_version`** | `int` (`>= 1`) | Избира правилната верига от upcaster-и при четене |
| **`tenant_id`** | `UUID` | Задава RLS контекста преди обработка в consumer-а |
| **`aggregate_id`** | `UUID` | Ключ за подредба и партициониране в опашката |
| **`aggregate_version`** | `int` (`>= 1`) | Спира по-стари out-of-order събития в read проекциите |
| **`correlation_id`** | `UUID` | Свързва логовете и span-овете през целия процес |

---

## 2. КАТЕГОРИЯ 2: БЪРЗ ИЗБОР МЕЖДУ IDEMPOTENCY, SAGA И PROJECTION

| Проблем | Механизъм | Ключов инвариант |
| :--- | :--- | :--- |
| **Клиентът повтаря `POST` след timeout** | `Idempotency-Key` | `UNIQUE (tenant_id, idempotency_key)` + проверка на `request_hash` |
| **Процес през 3+ услуги се проваля по средата** | Saga / Process Manager | Всяка компенсация се изпълнява в обратен ред и е идемпотентна |
| **Четенето изисква скъпи JOIN-ове през модули** | Event-driven read проекция | Дедупликация + `WHERE last_version < EXCLUDED.last_version` |

---

## 3. КАТЕГОРИЯ 3: КАНОНИЧЕН JSON ХЕШ ЗА `IDEMPOTENCY-KEY`

```php
<?php

declare(strict_types=1);

function canonicalJsonHash(string \$method, string path, string rawJsonBody): string
{
    decoded = rawJsonBody === ''
        ? []
        : json_decode(\$rawJsonBody, true, 512, JSON_THROW_ON_ERROR);

    \$normalize = static function (mixed \(value) use (&\)normalize): mixed {
        if (!is_array(\$value)) {
            return \$value;
        }

        if (!array_is_list(\$value)) {
            ksort(\$value);
        }

        return array_map(normalize, value);
    };

    \$canonical = json_encode(
        normalize(decoded),
        JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES,
    );

    return hash('sha256', strtoupper(\$method) . "\n" . \(path . "\n" . \)canonical);
}
```

---

[⬅️ 11-96. Distributed Systems, EDA & Multi-Tenancy Оптимизации](11-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-98. Distributed Systems, EDA & Multi-Tenancy Common Errors & Fixes](11-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 11-97. Distributed Systems, EDA & Multi-Tenancy Category Cheat Sheet: Пълно обобщение по категории
