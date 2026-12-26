[⬅️ Предишна](06-02-00-Transactional-Outbox-And-Relay-Polling.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-00-Retries-Exponential-Backoff-And-DLQ.md)

---

# 🐘 06-02-01. Transactional Outbox & Relay Polling — Syntax & Cheat Sheet

**Резюме:** Продукционен `OutboxStore` (атомарен запис на `JobEnvelope` в текущата PDO транзакция), `OutboxRelay` с отложено повторение при срив на брокера и **PHPUnit** тестове върху SQLite `:memory:` (включително проверка на `ROLLBACK` и повторно изпращане).

---

## 1. `OutboxStore` и `OutboxRelay`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpAsync;

use DateTimeImmutable;
use DateTimeZone;
use PDO;
use Throwable;

interface MessagePublisherInterface
{
    public function publish(JobEnvelope \$envelope): void;
}

final readonly class OutboxStore
{
    public function __construct(
        private PDO \$pdo,
    ) {}

    public function enqueue(JobEnvelope \$envelope, ?DateTimeImmutable \$availableAt = null): void
    {
        \$readyAt = (\$availableAt ?? \$envelope->occurredAt)
            ->setTimezone(new DateTimeZone('UTC'))
            ->format(DATE_ATOM);

        \$stmt = \$this->pdo->prepare(
            'INSERT INTO outbox_messages (
                message_id,
                job_type,
                envelope_json,
                available_at,
                attempts,
                published_at,
                last_error
            ) VALUES (
                :message_id,
                :job_type,
                :envelope_json,
                :available_at,
                0,
                NULL,
                NULL
            )',
        );

        \$stmt->bindValue(':message_id', \$envelope->messageId, PDO::PARAM_STR);
        \$stmt->bindValue(':job_type', \$envelope->type, PDO::PARAM_STR);
        \$stmt->bindValue(':envelope_json', \$envelope->toJson(), PDO::PARAM_STR);
        \$stmt->bindValue(':available_at', \$readyAt, PDO::PARAM_STR);
        \$stmt->execute();
    }
}

final readonly class OutboxRelay
{
    public function __construct(
        private PDO \$pdo,
        private MessagePublisherInterface \$publisher,
        private int \$retryDelaySeconds = 30,
    ) {}

    public function relayBatch(DateTimeImmutable \$now, int \$batchSize = 50): int
    {
        \$utcNow = \$now->setTimezone(new DateTimeZone('UTC'));
        \$nowFormatted = \$utcNow->format(DATE_ATOM);

        \$driver = (string) \$this->pdo->getAttribute(PDO::ATTR_DRIVER_NAME);
        \$lockClause = in_array(\$driver, ['pgsql', 'mysql'], true)
            ? ' FOR UPDATE SKIP LOCKED'
            : '';

        \$sql = sprintf(
            'SELECT message_id, envelope_json, attempts
             FROM outbox_messages
             WHERE published_at IS NULL AND available_at <= :now
             ORDER BY available_at ASC, message_id ASC
             LIMIT :limit%s',
            \$lockClause,
        );

        \$stmt = \$this->pdo->prepare(\$sql);
        \$stmt->bindValue(':now', \$nowFormatted, PDO::PARAM_STR);
        \$stmt->bindValue(':limit', max(1, \$batchSize), PDO::PARAM_INT);
        \$stmt->execute();

        /** @var list<array{message_id: string, envelope_json: string, attempts: int|string}> \$rows */
        \$rows = \$stmt->fetchAll(PDO::FETCH_ASSOC);

        \$publishedCount = 0;
        foreach (\$rows as \$row) {
            \$envelope = JobEnvelope::fromJson(\$row['envelope_json']);

            try {
                \$this->publisher->publish(\$envelope);
            } catch (Throwable \$e) {
                \$nextAttempt = ((int) \$row['attempts']) + 1;
                \$nextAvailable = \$utcNow
                    ->modify(sprintf('+%d seconds', \$this->retryDelaySeconds * \$nextAttempt))
                    ->format(DATE_ATOM);

                \$failStmt = \$this->pdo->prepare(
                    'UPDATE outbox_messages
                     SET attempts = :attempts,
                         available_at = :available_at,
                         last_error = :last_error
                     WHERE message_id = :message_id',
                );
                \$failStmt->bindValue(':attempts', \$nextAttempt, PDO::PARAM_INT);
                \$failStmt->bindValue(':available_at', \$nextAvailable, PDO::PARAM_STR);
                \$failStmt->bindValue(':last_error', mb_substr(\$e->getMessage(), 0, 500, 'UTF-8'), PDO::PARAM_STR);
                \$failStmt->bindValue(':message_id', \$row['message_id'], PDO::PARAM_STR);
                \$failStmt->execute();
                continue;
            }

            \$doneStmt = \$this->pdo->prepare(
                'UPDATE outbox_messages
                 SET published_at = :published_at,
                     last_error = NULL
                 WHERE message_id = :message_id',
            );
            \$doneStmt->bindValue(':published_at', \$nowFormatted, PDO::PARAM_STR);
            \$doneStmt->bindValue(':message_id', \$row['message_id'], PDO::PARAM_STR);
            \$doneStmt->execute();
            \$publishedCount++;
        }

        return \$publishedCount;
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
use DevLibrary\PhpAsync\JobEnvelope;
use DevLibrary\PhpAsync\MessagePublisherInterface;
use DevLibrary\PhpAsync\OutboxRelay;
use DevLibrary\PhpAsync\OutboxStore;
use DevLibrary\PhpDatabase\DatabaseConfig;
use DevLibrary\PhpDatabase\LazyPdoFactory;
use PDO;
use PHPUnit\Framework\TestCase;
use RuntimeException;

final class TransactionalOutboxAndRelayTest extends TestCase
{
    private PDO \$pdo;

    protected function setUp(): void
    {
        \$this->pdo = (new LazyPdoFactory(DatabaseConfig::sqlite(':memory:')))->connection();
        \$this->pdo->exec(
            'CREATE TABLE outbox_messages (
                message_id VARCHAR(64) PRIMARY KEY,
                job_type VARCHAR(128) NOT NULL,
                envelope_json TEXT NOT NULL,
                available_at VARCHAR(40) NOT NULL,
                attempts INTEGER NOT NULL DEFAULT 0,
                published_at VARCHAR(40) NULL,
                last_error TEXT NULL
            );',
        );
    }

    public function testDiscardsOutboxRecordOnRollbackAndReschedulesOnBrokerFailure(): void
    {
        \$store = new OutboxStore(\$this->pdo);
        \$now = new DateTimeImmutable('2026-12-26T10:00:00+00:00');

        \$this->pdo->beginTransaction();
        \$store->enqueue(new JobEnvelope('msg_rolled_back', 'order.created', 1, 1, \$now, ['order_id' => 1]));
        \$this->pdo->rollBack();

        \$committed = new JobEnvelope('msg_committed', 'order.created', 1, 1, \$now, ['order_id' => 2]);
        \$this->pdo->beginTransaction();
        \$store->enqueue(\$committed);
        \$this->pdo->commit();

        \$publisher = new class implements MessagePublisherInterface {
            public bool \$failNext = true;

            /** @var list<string> */
            public array \$delivered = [];

            public function publish(JobEnvelope \$envelope): void
            {
                if (\$this->failNext) {
                    throw new RuntimeException('Брокерът е временно недостъпен.');
                }

                \$this->delivered[] = \$envelope->messageId;
            }
        };

        \$relay = new OutboxRelay(\$this->pdo, \$publisher, retryDelaySeconds: 30);

        self::assertSame(0, \$relay->relayBatch(\$now));
        self::assertSame([], \$publisher->delivered);

        \$publisher->failNext = false;
        self::assertSame(0, \$relay->relayBatch(\$now->modify('+10 seconds')));
        self::assertSame(1, \$relay->relayBatch(\$now->modify('+30 seconds')));
        self::assertSame(['msg_committed'], \$publisher->delivered);
    }
}
```

---

[⬅️ Предишна](06-01-01-Job-Envelopes-Idempotency-And-Deduplication-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-00-Retries-Exponential-Backoff-And-DLQ.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
