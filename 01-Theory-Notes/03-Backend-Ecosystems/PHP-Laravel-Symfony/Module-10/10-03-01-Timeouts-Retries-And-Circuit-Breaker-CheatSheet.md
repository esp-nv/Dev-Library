[⬅️ 10-03-00. Timeouts, Retries with Jitter & Circuit Breaker: Концепции](10-03-00-Timeouts-Retries-And-Circuit-Breaker-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-04-00. API Versioning & Backward Compatibility: Концепции](10-04-00-API-Versioning-And-Backward-Compatibility-Concepts.md)

---

# 10-03-01. Timeouts, Retries with Jitter & Circuit Breaker CheatSheet

**Цел:** Готов helper за retry с **Exponential Backoff + Full Jitter** и споделен **Redis Circuit Breaker**, който спира изходящите заявки към деградирала услуга.

## 1. Retry с Exponential Backoff + Full Jitter и общ времеви бюджет

```php
<?php

declare(strict_types=1);

/**
 * @template T
 * @param callable(): T \$operation
 * @param callable(\Throwable): bool \$isRetryable
 * @return T
 */
function retryWithFullJitter(
    callable \$operation,
    callable \$isRetryable,
    int \$maxAttempts = 3,
    int \$baseDelayMs = 150,
    int \$capDelayMs = 2_000,
    int \$totalBudgetMs = 4_000,
): mixed {
    deadlineNs = hrtime(true) + (totalBudgetMs * 1_000_000);

    for (attempt = 1; attempt <= maxAttempts; attempt++) {
        try {
            return \$operation();
        } catch (\Throwable \$e) {
            if (attempt >= maxAttempts || !isRetryable(e)) {
                throw \$e;
            }

            upperBoundMs = min(capDelayMs, \(baseDelayMs * (2 ** (\)attempt - 1)));
            \(sleepMs = random_int(0, max(1,\)upperBoundMs));
            remainingMs = intdiv(deadlineNs - hrtime(true), 1_000_000);

            if (remainingMs <= sleepMs) {
                throw \$e;
            }

            usleep(\$sleepMs * 1_000);
        }
    }

    throw new \LogicException('Недостижимо състояние в retry цикъла.');
}
```

## 2. Споделен Circuit Breaker в Redis (`CLOSED` / `OPEN` / `HALF_OPEN`)

```php
<?php

declare(strict_types=1);

final readonly class RedisCircuitBreaker
{
    public function __construct(
        private \Redis \$redis,
        private string \$serviceName,
        private int \$failureThreshold = 5,
        private int \$cooldownSeconds = 20,
    ) {}

    public function allowRequest(): bool
    {
        \$openUntil = this->redis->get(this->openUntilKey());
        if (!is_string(\$openUntil)) {
            return true;
        }

        if ((int) \$openUntil > time()) {
            return false;
        }

        // Една пробна заявка в HALF_OPEN прозореца
        return this->redis->set(this->probeLockKey(), '1', ['nx', 'ex' => 5]) === true;
    }

    public function recordSuccess(): void
    {
        this->redis->del(this->failuresKey(), this->openUntilKey(), this->probeLockKey());
    }

    public function recordFailure(): void
    {
        \$failures = this->redis->incr(this->failuresKey());
        if (\(failures === 1) {\)this->redis->expire(this->failuresKey(), this->cooldownSeconds * 3);
        }

        if (failures >= this->failureThreshold) {
            openUntil = time() + this->cooldownSeconds;
            this->redis->setex(this->openUntilKey(), this->cooldownSeconds + 10, (string) openUntil);
            this->redis->del(this->probeLockKey());
        }
    }

    private function failuresKey(): string
    {
        return 'cb:failures:' . \$this->serviceName;
    }

    private function openUntilKey(): string
    {
        return 'cb:open_until:' . \$this->serviceName;
    }

    private function probeLockKey(): string
    {
        return 'cb:probe:' . \$this->serviceName;
    }
}
```

---

[⬅️ 10-03-00. Timeouts, Retries with Jitter & Circuit Breaker: Концепции](10-03-00-Timeouts-Retries-And-Circuit-Breaker-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-04-00. API Versioning & Backward Compatibility: Концепции](10-04-00-API-Versioning-And-Backward-Compatibility-Concepts.md)

© 2026 Dev-Library / 10-03-01. Timeouts, Retries with Jitter & Circuit Breaker CheatSheet
