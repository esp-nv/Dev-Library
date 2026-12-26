[⬅️ 06-96. PHP Async Workers & Queues Оптимизации: Кое е грешно, защо и как ...](06-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md) | [➡️ 06-98. PHP Async Workers & Queues Common Errors, Edge Cases & Fixes](06-98-Common-Errors-And-Fixes.md)

---

# 06-97. PHP Async Workers & Queues Category Cheat Sheet: Пълно обобщение по категории & Библиотеки

**Цел:** Бърза синтактична и архитектурна справка на едно място за **Transactional Outbox**, идемпотентни consumer-и, **Retry / Exponential Backoff / DLQ**, **Graceful Shutdown (`pcntl`)**, **Supervisor** и разпределени lease заключвания за `cron` задачи в **PHP 8.3+**.

## 🧭 Съдържание по категории
* [1. Категория 1: Схема на `outbox_messages` и `processed_messages`](#1-категория-1-схема-на-outbox_messages-и-processed_messages)
* [2. Категория 2: Експоненциален backoff с jitter](#2-категория-2-експоненциален-backoff-с-jitter)
* [3. Категория 3: Graceful shutdown с `pcntl_async_signals(true)`](#3-категория-3-graceful-shutdown-с-pcntl_async_signals-true)
* [4. Категория 4: Разпределен lease lock (`owner_token` + UTC TTL)](#4-категория-4-разпределен-lease-lock-owner_token--utc-ttl)
* [5. Категория 5: Важни разширения, инструменти и библиотеки](#5-категория-5-важни-разширения-инструменти-и-библиотеки)
* [6. Категория 6: Продукционна конфигурация за Supervisor](#6-категория-6-продукционна-конфигурация-за-supervisor)

---

## 1. КАТЕГОРИЯ 1: СХЕМА НА `OUTBOX_MESSAGES` И `PROCESSED_MESSAGES`

```sql
CREATE TABLE outbox_messages (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    message_id UUID NOT NULL UNIQUE,
    topic VARCHAR(120) NOT NULL,
    payload_json JSONB NOT NULL,
    attempts INT NOT NULL DEFAULT 0,
    next_attempt_at TIMESTAMPTZ NOT NULL,
    last_error TEXT NULL,
    published_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_outbox_pending
    ON outbox_messages (next_attempt_at, id)
    WHERE published_at IS NULL;

CREATE TABLE processed_messages (
    consumer_name VARCHAR(80) NOT NULL,
    message_id UUID NOT NULL,
    processed_at TIMESTAMPTZ NOT NULL,
    PRIMARY KEY (consumer_name, message_id)
);
```

---

## 2. КАТЕГОРИЯ 2: ЕКСПОНЕНЦИАЛЕН BACKOFF С JITTER

```php
<?php

declare(strict_types=1);

function computeBackoffSeconds(
    int \$attempt,
    int \$baseSeconds = 5,
    int \(capSeconds = 900, ): int {\)exp = min(capSeconds, baseSeconds * (2 ** max(0, \$attempt - 1)));
    \(jitter = random_int(0, max(1, intdiv(\)exp, 4)));

    return min(\$capSeconds, exp + jitter);
}
```

---

## 3. КАТЕГОРИЯ 3: GRACEFUL SHUTDOWN С `PCNTL_ASYNC_SIGNALS(TRUE)`

```php
<?php

declare(strict_types=1);

\$shouldStop = false;

if (function_exists('pcntl_async_signals')) {
    pcntl_async_signals(true);
    \$handler = static function () use (&\(shouldStop): void {\)shouldStop = true;
    };
    pcntl_signal(SIGTERM, \$handler);
    pcntl_signal(SIGINT, \$handler);
}

while (!\$shouldStop) {
    // Изпълнява цялата текуща задача докрай, преди да провери \$shouldStop отново
    if (!\$runner->processNext()) {
        usleep(100_000);
    }
}
```

---

## 4. КАТЕГОРИЯ 4: РАЗПРЕДЕЛЕН LEASE LOCK (`OWNER_TOKEN` + UTC TTL)

```sql
-- Освобождаване само от процеса, който реално притежава заключването
DELETE FROM job_locks
WHERE job_name = :job_name
  AND owner_token = :owner_token;
```

---

## 5. КАТЕГОРИЯ 5: ВАЖНИ РАЗШИРЕНИЯ, ИНСТРУМЕНТИ И БИБЛИОТЕКИ

| Инструмент / Разширение | Инсталация | Основен API / Команда | За какво се използва |
| :--- | :--- | :--- | :--- |
| **`ext-pcntl`** | Вградено (Linux/macOS CLI) | `pcntl_async_signals(true)`, `pcntl_signal()` | Чисто прихващане на `SIGTERM` и `SIGINT` при deploy |
| **`ext-redis` / `predis/predis`** | `pecl install redis` | `SET key token NX PX 30000` | Бързи опашки, rate limiters и краткотрайни lease заключвания |
| **`symfony/messenger`** | `composer require symfony/messenger` | `bin/console messenger:consume async` | Worker loop, retry стратегии, middleware и DLQ (`failed`) |
| **`enqueue/enqueue`** | `composer require enqueue/enqueue` | `PsrContext`, `PsrConsumer` | Преносим слой за RabbitMQ, SQS, Kafka и Redis |
| **`Supervisor`** | `apt install supervisor` | `supervisorctl status / restart` | Управление на броя worker процеси и автоматичен рестарт |
| **`systemd`** | Вградено в Linux | `systemctl restart app-worker@*.service` | Алтернатива на Supervisor с нативни resource limits |

---

## 6. КАТЕГОРИЯ 6: ПРОДУКЦИОННА КОНФИГУРАЦИЯ ЗА SUPERVISOR

```ini
[program:app-worker]
process_name=%(program_name)s_%(process_num)02d
command=php /srv/app/bin/console messenger:consume async --time-limit=3600 --memory-limit=256M
numprocs=4
autostart=true
autorestart=true
stopasgroup=true
killasgroup=true
stopsignal=SIGTERM
stopwaitsecs=90
redirect_stderr=true
stdout_logfile=/var/log/supervisor/app-worker.log
```

---

[⬅️ 06-96. PHP Async Workers & Queues Оптимизации: Кое е грешно, защо и как ...](06-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md) | [➡️ 06-98. PHP Async Workers & Queues Common Errors, Edge Cases & Fixes](06-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 06-97. PHP Async Workers & Queues Category Cheat Sheet: Пълно обобщение по категории & Библиотеки
