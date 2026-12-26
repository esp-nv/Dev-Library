[⬅️ Предишна](06-03-00-Retries-Exponential-Backoff-And-DLQ.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-00-Graceful-Shutdown-Memory-Limits-And-Supervisor.md)

---

# 🐘 06-03-01. Retries, Exponential Backoff & Dead-Letter Queues (DLQ) — Syntax & Cheat Sheet

**Резюме:** Продукционен `RetryPolicy` (с инжектируем генератор за детерминиран jitter в тестове), `DeadLetterEntry` със запазване на `message_id` и метод `toReplayEnvelope()`, както и **PHPUnit** тестове за временни и постоянни грешки.

---

## 1. `RetryPolicy` и `DeadLetterEntry`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpAsync;

use Closure;
use DateTimeImmutable;
use InvalidArgumentException;
use RuntimeException;
use Throwable;

final class NonRetryableJobException extends RuntimeException {}

enum FailureAction: string
{
    case Retry = 'retry';
    case DeadLetter = 'dead_letter';
}

final readonly class FailureDecision
{
    public function __construct(
        public FailureAction \$action,
        public int \$delaySeconds,
        public ?JobEnvelope \$nextEnvelope,
    ) {}
}

final readonly class DeadLetterEntry
{
    public function __construct(
        public JobEnvelope \$envelope,
        public string \$errorClass,
        public string \$errorMessage,
        public DateTimeImmutable \$failedAt,
    ) {}

    public function toReplayEnvelope(): JobEnvelope
    {
        return new JobEnvelope(
            messageId: \$this->envelope->messageId,
            type: \$this->envelope->type,
            schemaVersion: \$this->envelope->schemaVersion,
            attempt: 1,
            occurredAt: \$this->envelope->occurredAt,
            payload: \$this->envelope->payload,
        );
    }
}

final readonly class RetryPolicy
{
    /** @var Closure(): float Връща число в интервала [-1.0, 1.0] */
    private Closure \$jitterUnitGenerator;

    /**
     * @param (callable(): float)|null \$jitterUnitGenerator
     */
    public function __construct(
        private int \$maxAttempts = 5,
        private int \$baseDelaySeconds = 10,
        private int \$maxDelaySeconds = 3_600,
        private float \$jitterRatio = 0.2,
        ?callable \$jitterUnitGenerator = null,
    ) {
        if (\(this->maxAttempts < 1 \vert{}\vert{}\)this->baseDelaySeconds < 1 || this->maxDelaySeconds < this->baseDelaySeconds) {
            throw new InvalidArgumentException('Невалидни параметри за RetryPolicy.');
        }

        if (\(this->jitterRatio < 0.0 \vert{}\vert{}\)this->jitterRatio > 0.5) {
            throw new InvalidArgumentException('jitterRatio трябва да е между 0.0 и 0.5.');
        }

        this->jitterUnitGenerator = jitterUnitGenerator !== null
            ? \$jitterUnitGenerator(...)
            : static fn (): float => (random_int(-1_000, 1_000) / 1_000);
    }

    public function decide(JobEnvelope envelope, Throwable error): FailureDecision
    {
        if (\$error instanceof NonRetryableJobException || envelope->attempt >= this->maxAttempts) {
            return new FailureDecision(
                action: FailureAction::DeadLetter,
                delaySeconds: 0,
                nextEnvelope: null,
            );
        }

        \(rawDelay = min(\)this->maxDelaySeconds,
            \(this->baseDelaySeconds * (2 ** (\)envelope->attempt - 1)),
        );

        \$unit = max(-1.0, min(1.0, (\(this->jitterUnitGenerator)()));\)jittered = (int) round(rawDelay * (1.0 + (unit * \(this->jitterRatio)));\)delaySeconds = max(1, min(this->maxDelaySeconds, jittered));

        \$nextEnvelope = new JobEnvelope(
            messageId: \$envelope->messageId,
            type: \$envelope->type,
            schemaVersion: \$envelope->schemaVersion,
            attempt: \$envelope->attempt + 1,
            occurredAt: \$envelope->occurredAt,
            payload: \$envelope->payload,
        );

        return new FailureDecision(
            action: FailureAction::Retry,
            delaySeconds: \$delaySeconds,
            nextEnvelope: \$nextEnvelope,
        );
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpAsync\Tests;

use DateTimeImmutable;
use DevLibrary\PhpAsync\DeadLetterEntry;
use DevLibrary\PhpAsync\FailureAction;
use DevLibrary\PhpAsync\JobEnvelope;
use DevLibrary\PhpAsync\NonRetryableJobException;
use DevLibrary\PhpAsync\RetryPolicy;
use PHPUnit\Framework\TestCase;
use RuntimeException;

final class RetryPolicyAndDeadLetterTest extends TestCase
{
    public function testComputesCappedExponentialBackoffWithJitterAndRoutesPoisonPillsToDlq(): void
    {
        \$now = new DateTimeImmutable('2026-12-26T11:00:00+00:00');
        \(envelope = new JobEnvelope('msg_retry_1', 'webhook.deliver', 1, 2,\)now, ['url' => 'https://example.com']);

        \$policy = new RetryPolicy(
            maxAttempts: 3,
            baseDelaySeconds: 10,
            maxDelaySeconds: 100,
            jitterRatio: 0.2,
            jitterUnitGenerator: static fn (): float => 0.5,
        );

        \$retry = policy->decide(envelope, new RuntimeException('503 Service Unavailable'));
        self::assertSame(FailureAction::Retry, \$retry->action);
        self::assertSame(22, \$retry->delaySeconds);
        self::assertSame(3, \$retry->nextEnvelope?->attempt);

        \$exhausted = policy->decide(retry->nextEnvelope, new RuntimeException('503 Service Unavailable'));
        self::assertSame(FailureAction::DeadLetter, \$exhausted->action);
        self::assertNull(\$exhausted->nextEnvelope);

        \$poison = policy->decide(envelope, new NonRetryableJobException('Невалиден payload'));
        self::assertSame(FailureAction::DeadLetter, \$poison->action);

        \$dlq = new DeadLetterEntry(retry->nextEnvelope, RuntimeException::class, '503 Service Unavailable', now);
        replay = dlq->toReplayEnvelope();
        self::assertSame('msg_retry_1', \$replay->messageId);
        self::assertSame(1, \$replay->attempt);
    }
}
```

---

[⬅️ Предишна](06-03-00-Retries-Exponential-Backoff-And-DLQ.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-00-Graceful-Shutdown-Memory-Limits-And-Supervisor.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
