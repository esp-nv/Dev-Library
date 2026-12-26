[⬅️ Предишна](06-04-00-Graceful-Shutdown-Memory-Limits-And-Supervisor.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-05-00-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention.md)

---

# 🐘 06-04-01. Graceful Shutdown (`pcntl`), Memory Limits & Supervisor — Syntax & Cheat Sheet

**Резюме:** Продукционен `WorkerStopCondition` (с инжектирани сонди за памет и време за лесно тестване), свързване с `pcntl_async_signals(true)`, конфигурация за **Supervisor** (`/etc/supervisor/conf.d/app-worker.conf`) и **PHPUnit** тестове.

---

## 1. `WorkerStopCondition` и регистрация на `pcntl` сигнали

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpAsync;

use Closure;
use InvalidArgumentException;

final class WorkerStopCondition
{
    private bool \$signalReceived = false;
    private int \$processedJobs = 0;
    private readonly int \$startedAtSeconds;

    /** @var Closure(): int */
    private readonly Closure \$memoryUsageBytes;

    /** @var Closure(): int */
    private readonly Closure \$clockSeconds;

    /**
     * @param (callable(): int)|null \$memoryUsageBytes
     * @param (callable(): int)|null \$clockSeconds
     */
    public function __construct(
        private readonly int \$maxJobs = 1_000,
        private readonly int \$maxMemoryBytes = 201_326_592, // 192 MiB
        private readonly int \$maxUptimeSeconds = 3_600,
        ?callable \$memoryUsageBytes = null,
        ?callable \$clockSeconds = null,
    ) {
        if (\$this->maxJobs < 1 || \$this->maxMemoryBytes < 1 || \$this->maxUptimeSeconds < 1) {
            throw new InvalidArgumentException('Праговете на worker процеса трябва да са положителни.');
        }

        \$this->memoryUsageBytes = \$memoryUsageBytes !== null
            ? \$memoryUsageBytes(...)
            : static fn (): int => memory_get_usage(true);

        \$this->clockSeconds = \$clockSeconds !== null
            ? \$clockSeconds(...)
            : static fn (): int => time();

        \$this->startedAtSeconds = (\$this->clockSeconds)();
    }

    public function installSignalHandlers(): void
    {
        if (!function_exists('pcntl_async_signals') || !function_exists('pcntl_signal')) {
            return;
        }

        pcntl_async_signals(true);

        \$handler = function (): void {
            \$this->requestStop();
        };

        pcntl_signal(\SIGTERM, \$handler);
        pcntl_signal(\SIGINT, \$handler);
    }

    public function requestStop(): void
    {
        \$this->signalReceived = true;
    }

    public function recordProcessedJob(): void
    {
        \$this->processedJobs++;
    }

    public function stopReason(): ?string
    {
        if (\$this->signalReceived) {
            return 'signal';
        }

        if (\$this->processedJobs >= \$this->maxJobs) {
            return 'max_jobs';
        }

        if ((\$this->memoryUsageBytes)() >= \$this->maxMemoryBytes) {
            return 'max_memory';
        }

        if (((\$this->clockSeconds)() - \$this->startedAtSeconds) >= \$this->maxUptimeSeconds) {
            return 'max_uptime';
        }

        return null;
    }
}
```

---

## 2. Конфигурация за Supervisor (`/etc/supervisor/conf.d/app-worker.conf`)

```ini
[program:app-worker]
process_name=%(program_name)s_%(process_num)02d
command=php -d memory_limit=256M /srv/app/bin/worker.php
directory=/srv/app
user=www-data
numprocs=2
autostart=true
autorestart=true
startsecs=5
stopsignal=TERM
stopwaitsecs=90
stopasgroup=true
killasgroup=true
stdout_logfile=/var/log/supervisor/app-worker.log
stderr_logfile=/var/log/supervisor/app-worker.err.log
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpAsync\Tests;

use DevLibrary\PhpAsync\WorkerStopCondition;
use PHPUnit\Framework\TestCase;

final class WorkerStopConditionTest extends TestCase
{
    public function testDetectsSignalJobCountMemoryAndUptimeLimits(): void
    {
        \$memory = 64 * 1_024 * 1_024;
        \$now = 1_000;

        \$guard = new WorkerStopCondition(
            maxJobs: 2,
            maxMemoryBytes: 128 * 1_024 * 1_024,
            maxUptimeSeconds: 60,
            memoryUsageBytes: static function () use (&\$memory): int {
                return \$memory;
            },
            clockSeconds: static function () use (&\$now): int {
                return \$now;
            },
        );

        self::assertNull(\$guard->stopReason());

        \$guard->recordProcessedJob();
        self::assertNull(\$guard->stopReason());

        \$memory = 130 * 1_024 * 1_024;
        self::assertSame('max_memory', \$guard->stopReason());

        \$memory = 64 * 1_024 * 1_024;
        \$now = 1_060;
        self::assertSame('max_uptime', \$guard->stopReason());

        \$now = 1_010;
        \$guard->recordProcessedJob();
        self::assertSame('max_jobs', \$guard->stopReason());

        \$guard->requestStop();
        self::assertSame('signal', \$guard->stopReason());
    }
}
```

---

[⬅️ Предишна](06-04-00-Graceful-Shutdown-Memory-Limits-And-Supervisor.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-05-00-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
