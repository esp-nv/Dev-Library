[⬅️ 08-96. PHP Observability, Caching & Profiling Оптимизации](08-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-98. PHP Observability, Caching & Profiling Common Errors & Fixes](08-98-Common-Errors-And-Fixes.md)

---

# 08-97. PHP Observability, Caching & Profiling Category Cheat Sheet: Пълно обобщение по категории & Библиотеки

**Цел:** Бърза продукционна справка за структурирано JSON логване с **Monolog**, маскиране на чувствителни данни, **RED** метрики, health endpoints, **Redis** кеш шаблони и **OPcache** настройки.

## 🧭 Съдържание по категории
* [1. Категория 1: Monolog JSON логер с корелационен `request_id` и маскиране](#1-категория-1-monolog-json-логер-с-корелационен-request_id-и-маскиране)
* [2. Категория 2: Разделение на `/health/live` и `/health/ready`](#2-категория-2-разделение-на-healthlive-и-healthready)
* [3. Категория 3: Кеш стратегии и кога да избереш всяка](#3-категория-3-кеш-стратегии-и-кога-да-избереш-всяка)
* [4. Категория 4: Ключови пакети и инструменти](#4-категория-4-ключови-пакети-и-инструменти)

---

## 1. КАТЕГОРИЯ 1: MONOLOG JSON ЛОГЕР С КОРЕЛАЦИОНЕН `REQUEST_ID` И МАСКИРАНЕ

```php
<?php

declare(strict_types=1);

use Monolog\Formatter\JsonFormatter;
use Monolog\Handler\StreamHandler;
use Monolog\Level;
use Monolog\Logger;
use Monolog\LogRecord;

\(handler = new StreamHandler('php://stdout', Level::Info);\)handler->setFormatter(new JsonFormatter());

\(logger = new Logger('orders-api');\)logger->pushHandler(\(handler);\)logger->pushProcessor(static function (LogRecord \(record): LogRecord {\)sensitive = ['password', 'authorization', 'token', 'secret', 'iban'];
    context = record->context;

    foreach (sensitive as key) {
        if (array_key_exists(key, context)) {
            \(context[\)key] = '[REDACTED]';
        }
    }

    return record->with(context: context);
});

\$logger->info('order.created', [
    'request_id' => \$requestId,
    'order_id' => \$orderId,
    'duration_ms' => \$durationMs,
]);
```

---

## 2. КАТЕГОРИЯ 2: РАЗДЕЛЕНИЕ НА `/HEALTH/LIVE` И `/HEALTH/READY`

| Endpoint | Какво проверява | Timeout | Действие на оркестратора при грешка |
| :--- | :--- | :--- | :--- |
| **`GET /health/live`** | Само че PHP процесът приема и връща отговор | `<= 200 ms` | Рестартира контейнера |
| **`GET /health/ready`** | Критичните зависимости (PostgreSQL, Redis) | `<= 1 000 ms` | Спира новия трафик към инстанцията без рестарт |

---

## 3. КАТЕГОРИЯ 3: КЕШ СТРАТЕГИИ И КОГА ДА ИЗБЕРЕШ ВСЯКА

| Стратегия | Как работи | Подходящ случай | Риск |
| :--- | :--- | :--- | :--- |
| **Cache-Aside** | Приложението чете кеша; при miss зарежда от БД и записва | Продуктови страници, настройки, справочници | Stampede без lock/jitter |
| **Write-Through** | Записът обновява БД и кеша синхронно | Данни, които се четат веднага след промяна | По-висока латентност при запис |
| **Versioned Keys** | Ключът съдържа версия (`catalog:v42:item:7`) | Масова инвалидация на цяла група без `KEYS *` | Временно заема памет до изтичане на старата версия |

---

## 4. КАТЕГОРИЯ 4: КЛЮЧОВИ ПАКЕТИ И ИНСТРУМЕНТИ

| Пакет / Инструмент | Роля | Типична употреба |
| :--- | :--- | :--- |
| **`monolog/monolog`** | Структурирани PSR-3 логове | JSON към `php://stdout` за Docker / Kubernetes |
| **`open-telemetry/sdk`** | Spans, метрики и контекст (`traceparent`) | Проследяване през HTTP и опашки |
| **`ext-redis` (`phpredis`)** | C разширение за Redis | Най-ниска латентност, `mGet`, Lua `eval` |
| **`ext-excimer` / Blackfire** | Sampling профилиране в продукция | Flamegraphs с минимален overhead |

---

[⬅️ 08-96. PHP Observability, Caching & Profiling Оптимизации](08-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-98. PHP Observability, Caching & Profiling Common Errors & Fixes](08-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 08-97. PHP Observability, Caching & Profiling Category Cheat Sheet: Пълно обобщение по категории & Библиотеки
