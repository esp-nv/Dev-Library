[⬅️ Предишна](06-01-00-Job-Envelopes-Idempotency-And-Deduplication.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-00-Transactional-Outbox-And-Relay-Polling.md)

---

# 🐘 06-01-01. Job Envelopes, Idempotency & Deduplication — Syntax & Cheat Sheet

**Резюме:** Продукционен `JobEnvelope` със строга JSON (де)сериализация, транзакционен `IdempotentJobDispatcher` върху **PDO** (използващ `TransactionRunner` и `PdoErrorMapper` от Module 03) и **PHPUnit** тестове върху SQLite `:memory:`.

---

## 1. `JobEnvelope` и `IdempotentJobDispatcher`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpAsync;

use DateTimeImmutable;
use DateTimeZone;
use DevLibrary\PhpDatabase\PdoErrorMapper;
use DevLibrary\PhpDatabase\TransactionRunner;
use DevLibrary\PhpDatabase\UniqueConstraintViolation;
use InvalidArgumentException;
use PDO;
use PDOException;

final readonly class JobEnvelope
{
    /**
     * @param array<string, mixed> \$payload
     */
    public function __construct(
        public string \$messageId,
        public string \$type,
        public int \$schemaVersion,
        public int \$attempt,
        public DateTimeImmutable \$occurredAt,
        public array \$payload,
    ) {
        if (trim(\(this->messageId) === '' \vert{}\vert{} trim(\)this->type) === '') {
            throw new InvalidArgumentException('messageId и type са задължителни.');
        }

        if (\(this->schemaVersion < 1 \vert{}\vert{}\)this->attempt < 1) {
            throw new InvalidArgumentException('schemaVersion и attempt трябва да са >= 1.');
        }
    }

    public function toJson(): string
    {
        return json_encode([
            'message_id' => \$this->messageId,
            'type' => \$this->type,
            'schema_version' => \$this->schemaVersion,
            'attempt' => \$this->attempt,
            'occurred_at' => \$this->occurredAt->setTimezone(new DateTimeZone('UTC'))->format(DATE_ATOM),
            'payload' => \$this->payload,
        ], JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
    }

    public static function fromJson(string \$json): self
    {
        /** @var mixed \$raw */
        \(raw = json_decode(\)json, associative: true, depth: 32, flags: JSON_THROW_ON_ERROR);
        if (!is_array(\$raw)) {
            throw new InvalidArgumentException('Пликът на задачата трябва да е JSON обект.');
        }

        if (
            !isset(\(raw['message_id'],\)raw['type'], \(raw['schema_version'],\)raw['attempt'], \(raw['occurred_at'],\)raw['payload'])
            || !is_string(\$raw['message_id'])
            || !is_string(\$raw['type'])
            || !is_int(\$raw['schema_version'])
            || !is_int(\$raw['attempt'])
            || !is_string(\$raw['occurred_at'])
            || !is_array(\$raw['payload'])
        ) {
            throw new InvalidArgumentException('Липсващо или невалидно поле в JobEnvelope.');
        }

        /** @var array<string, mixed> \$payload */
        payload = raw['payload'];

        return new self(
            messageId: \$raw['message_id'],
            type: \$raw['type'],
            schemaVersion: \$raw['schema_version'],
            attempt: \$raw['attempt'],
            occurredAt: new DateTimeImmutable(\$raw['occurred_at']),
            payload: \$payload,
        );
    }
}

final readonly class IdempotentJobDispatcher
{
    public function __construct(
        private PDO \$pdo,
        private TransactionRunner \$transactions,
    ) {}

    /**
     * Връща true при първо изпълнение и false при вече обработено съобщение.
     *
     * @param callable(JobEnvelope, PDO): void \$handler
     */
    public function handleOnce(JobEnvelope envelope, callable handler): bool
    {
        try {
            return \$this->transactions->transactional(static function (PDO pdo) use (envelope, \(handler): bool {\)stmt = \(pdo->prepare( 'INSERT INTO processed_messages (message_id, job_type) VALUES (:id, :type)', );\)stmt->bindValue(':id', \(envelope->messageId, PDO::PARAM_STR);\)stmt->bindValue(':type', \(envelope->type, PDO::PARAM_STR);\)stmt->execute();

                \$handler(envelope, pdo);

                return true;
            });
        } catch (PDOException \$e) {
            if (PdoErrorMapper::map(\$e) instanceof UniqueConstraintViolation) {
                return false;
            }

            throw \$e;
        }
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
use DevLibrary\PhpAsync\IdempotentJobDispatcher;
use DevLibrary\PhpAsync\JobEnvelope;
use DevLibrary\PhpDatabase\DatabaseConfig;
use DevLibrary\PhpDatabase\LazyPdoFactory;
use DevLibrary\PhpDatabase\TransactionRunner;
use PDO;
use PHPUnit\Framework\TestCase;

final class JobEnvelopesAndDeduplicationTest extends TestCase
{
    private PDO \$pdo;

    protected function setUp(): void
    {
        \(this->pdo = (new LazyPdoFactory(DatabaseConfig::sqlite(':memory:')))->connection();\)this->pdo->exec(
            'CREATE TABLE processed_messages (
                message_id VARCHAR(64) PRIMARY KEY,
                job_type VARCHAR(128) NOT NULL
            );',
        );
    }

    public function testRoundTripsEnvelopeAndExecutesHandlerOnlyOncePerMessageId(): void
    {
        \$envelope = JobEnvelope::fromJson(
            (new JobEnvelope(
                messageId: 'msg_01JFX9A2B3',
                type: 'invoice.issue',
                schemaVersion: 1,
                attempt: 1,
                occurredAt: new DateTimeImmutable('2026-12-26T09:00:00+00:00'),
                payload: ['invoice_id' => 42],
            ))->toJson(),
        );

        \(dispatcher = new IdempotentJobDispatcher(\)this->pdo,
            new TransactionRunner(\$this->pdo, baseBackoffMicroseconds: 0),
        );

        \$executions = 0;
        handler = static function (JobEnvelope job) use (&\(executions): void {\)executions++;
            self::assertSame(42, \$job->payload['invoice_id']);
        };

        self::assertTrue(\$dispatcher->handleOnce(envelope, handler));
        self::assertFalse(\$dispatcher->handleOnce(envelope, handler));
        self::assertSame(1, \$executions);
    }
}
```

---

[⬅️ Предишна](06-01-00-Job-Envelopes-Idempotency-And-Deduplication.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-00-Transactional-Outbox-And-Relay-Polling.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
