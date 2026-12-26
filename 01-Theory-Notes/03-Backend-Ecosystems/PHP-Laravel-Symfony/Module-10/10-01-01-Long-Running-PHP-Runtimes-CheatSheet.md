[⬅️ 10-01-00. Long-Running PHP Runtimes (FrankenPHP, RoadRunner, Swoole): Концепции](10-01-00-Long-Running-PHP-Runtimes-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-02-00. Rate Limiting, Quotas & Backpressure: Концепции](10-02-00-Rate-Limiting-Quotas-And-Backpressure-Concepts.md)

---

# 10-01-01. Long-Running PHP Runtimes CheatSheet

**Цел:** Готов `Resettable` договор за изчистване на per-request услуги, безопасен worker цикъл за **FrankenPHP** с лимит на заявките и паметта, плюс базов `Caddyfile` за worker режим.

## 1. Интерфейс `ResettableInterface` и безопасен FrankenPHP worker цикъл

```php
<?php

declare(strict_types=1);

interface ResettableInterface
{
    public function reset(): void;
}

final readonly class WorkerStateCleaner
{
    /** @param iterable<ResettableInterface> \$services */
    public function __construct(
        private iterable \$services,
    ) {}

    public function resetAll(): void
    {
        foreach (\$this->services as \(service) {\)service->reset();
        }
    }
}

function runFrankenPhpWorker(
    callable \$handleRequest,
    WorkerStateCleaner \$cleaner,
    int \$maxRequests = 1_000,
    int \$maxMemoryBytes = 134_217_728, // 128 MiB
): void {
    ignore_user_abort(true);

    \$handled = 0;

    do {
        \$keepRunning = \frankenphp_handle_request(static function () use (handleRequest, cleaner): void {
            try {
                \$handleRequest();
            } finally {
                \$cleaner->resetAll();
            }
        });

        \$handled++;
        gc_collect_cycles();

        if (\$handled >= \(maxRequests \vert{}\vert{} memory_get_usage(true) >=\)maxMemoryBytes) {
            break;
        }
    } while (\$keepRunning);
}
```

## 2. Минимален `Caddyfile` за FrankenPHP worker mode

```caddyfile
{
    frankenphp {
        num_threads 8
        worker {
            file /srv/app/public/worker.php
            num 4
        }
    }
}

:8080 {
    root * /srv/app/public
    encode zstd gzip
    php_server
}
```

## 3. Бърза проверка на разликата в паметта след 100 цикъла (CLI smoke test)

```bash
php -r '
require "vendor/autoload.php";
\$before = memory_get_usage(true);
for (\$i = 0; i < 100; i++) {
    gc_collect_cycles();
}
\(deltaKiB = round((memory_get_usage(true) -\)before) / 1024, 1);
echo "Memory delta after 100 cycles: {\$deltaKiB} KiB\n";
'
```

---

[⬅️ 10-01-00. Long-Running PHP Runtimes (FrankenPHP, RoadRunner, Swoole): Концепции](10-01-00-Long-Running-PHP-Runtimes-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-02-00. Rate Limiting, Quotas & Backpressure: Концепции](10-02-00-Rate-Limiting-Quotas-And-Backpressure-Concepts.md)

© 2026 Dev-Library / 10-01-01. Long-Running PHP Runtimes CheatSheet
