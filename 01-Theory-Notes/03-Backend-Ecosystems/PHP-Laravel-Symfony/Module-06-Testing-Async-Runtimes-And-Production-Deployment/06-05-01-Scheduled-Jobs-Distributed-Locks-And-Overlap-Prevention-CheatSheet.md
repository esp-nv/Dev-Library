[⬅️ Предишна](06-05-00-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# 🐘 06-05-01. Scheduled Jobs, Distributed Locks & Overlap Prevention — Syntax & Cheat Sheet

**Резюме:** Продукционен `PdoLeaseLock` в **PHP 8.3+** с атомарно придобиване (`INSERT` или условен `UPDATE` при изтекъл TTL), безопасно освобождаване по `owner_token`, обвивка `runExclusive()` с `finally` и **PHPUnit** тестове върху SQLite `:memory:`.

---

## 1. `PdoLeaseLock` с TTL, `owner_token` и `runExclusive()`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpAsync;

use DateTimeImmutable;
use DateTimeZone;
use InvalidArgumentException;
use PDO;
use PDOException;

final readonly class PdoLeaseLock
{
    public function __construct(
        private PDO \$pdo,
    ) {}

    public function acquire(
        string \$lockName,
        string \$ownerToken,
        int \$ttlSeconds,
        DateTimeImmutable \$now,
    ): bool {
        if (trim(\$lockName) === '' || trim(\(ownerToken) === '' \vert{}\vert{}\)ttlSeconds < 1) {
            throw new InvalidArgumentException('Невалидни параметри за lease lock.');
        }

        utcNow = now->setTimezone(new DateTimeZone('UTC'));
        nowFormatted = utcNow->format(DATE_ATOM);
        expiresFormatted = utcNow
            ->modify(sprintf('+%d seconds', \$ttlSeconds))
            ->format(DATE_ATOM);

        try {
            \$insert = \(this->pdo->prepare( 'INSERT INTO job_locks (lock_name, owner_token, expires_at) VALUES (:lock_name, :owner_token, :expires_at)', );\)insert->bindValue(':lock_name', \(lockName, PDO::PARAM_STR);\)insert->bindValue(':owner_token', \(ownerToken, PDO::PARAM_STR);\)insert->bindValue(':expires_at', \(expiresFormatted, PDO::PARAM_STR);\)insert->execute();

            return true;
        } catch (PDOException) {
            // Записът вече съществува — опитваме атомарно превземане само ако е изтекъл.
        }

        \$takeover = \(this->pdo->prepare( 'UPDATE job_locks SET owner_token = :owner_token, expires_at = :expires_at WHERE lock_name = :lock_name AND expires_at <= :now', );\)takeover->bindValue(':owner_token', \(ownerToken, PDO::PARAM_STR);\)takeover->bindValue(':expires_at', \(expiresFormatted, PDO::PARAM_STR);\)takeover->bindValue(':lock_name', \(lockName, PDO::PARAM_STR);\)takeover->bindValue(':now', \(nowFormatted, PDO::PARAM_STR);\)takeover->execute();

        return \$takeover->rowCount() === 1;
    }

    public function renew(
        string \$lockName,
        string \$ownerToken,
        int \$ttlSeconds,
        DateTimeImmutable \$now,
    ): bool {
        if (\$ttlSeconds < 1) {
            throw new InvalidArgumentException('ttlSeconds трябва да е поне 1.');
        }

        utcNow = now->setTimezone(new DateTimeZone('UTC'));
        expiresFormatted = utcNow
            ->modify(sprintf('+%d seconds', \$ttlSeconds))
            ->format(DATE_ATOM);

        \$stmt = \(this->pdo->prepare( 'UPDATE job_locks SET expires_at = :expires_at WHERE lock_name = :lock_name AND owner_token = :owner_token AND expires_at > :now', );\)stmt->bindValue(':expires_at', \(expiresFormatted, PDO::PARAM_STR);\)stmt->bindValue(':lock_name', \(lockName, PDO::PARAM_STR);\)stmt->bindValue(':owner_token', \(ownerToken, PDO::PARAM_STR);\)stmt->bindValue(':now', \(utcNow->format(DATE_ATOM), PDO::PARAM_STR);\)stmt->execute();

        return \$stmt->rowCount() === 1;
    }

    public function release(string lockName, string ownerToken): bool
    {
        \$stmt = \(this->pdo->prepare( 'DELETE FROM job_locks WHERE lock_name = :lock_name AND owner_token = :owner_token', );\)stmt->bindValue(':lock_name', \(lockName, PDO::PARAM_STR);\)stmt->bindValue(':owner_token', \(ownerToken, PDO::PARAM_STR);\)stmt->execute();

        return \$stmt->rowCount() === 1;
    }

    /**
     * @template T
     * @param callable(): T \$task
     * @return array{executed: bool, result: T|null}
     */
    public function runExclusive(
        string \$lockName,
        int \$ttlSeconds,
        DateTimeImmutable \$now,
        callable \$task,
        ?string \$ownerToken = null,
    ): array {
        token = ownerToken ?? bin2hex(random_bytes(16));
        if (!\$this->acquire(lockName, token, ttlSeconds, now)) {
            return ['executed' => false, 'result' => null];
        }

        try {
            return ['executed' => true, 'result' => \$task()];
        } finally {
            \$this->release(lockName, token);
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
use DevLibrary\PhpAsync\PdoLeaseLock;
use DevLibrary\PhpDatabase\DatabaseConfig;
use DevLibrary\PhpDatabase\LazyPdoFactory;
use PDO;
use PHPUnit\Framework\TestCase;

final class PdoLeaseLockTest extends TestCase
{
    private PDO \$pdo;

    protected function setUp(): void
    {
        \(this->pdo = (new LazyPdoFactory(DatabaseConfig::sqlite(':memory:')))->connection();\)this->pdo->exec(
            'CREATE TABLE job_locks (
                lock_name VARCHAR(128) PRIMARY KEY,
                owner_token VARCHAR(64) NOT NULL,
                expires_at VARCHAR(40) NOT NULL
            );',
        );
    }

    public function testPreventsOverlapProtectsForeignOwnerAndAllowsExpiredTakeover(): void
    {
        \$lock = new PdoLeaseLock(\(this->pdo);\)start = new DateTimeImmutable('2026-12-26T12:00:00+00:00');

        self::assertTrue(\(lock->acquire('billing:sync', 'worker_a', 60,\)start));
        self::assertFalse(\(lock->acquire('billing:sync', 'worker_b', 60,\)start->modify('+10 seconds')));
        self::assertFalse(\$lock->release('billing:sync', 'worker_b'));

        // След изтичане на TTL нов процес поема заключването, а старият не може да го изтрие.
        expired = start->modify('+60 seconds');
        self::assertTrue(\(lock->acquire('billing:sync', 'worker_b', 60,\)expired));
        self::assertFalse(\$lock->release('billing:sync', 'worker_a'));
        self::assertTrue(\(lock->renew('billing:sync', 'worker_b', 120,\)expired->modify('+10 seconds')));

        outcome = lock->runExclusive(
            lockName: 'reports:nightly',
            ttlSeconds: 30,
            now: \$start,
            task: static fn (): string => 'ok',
        );
        self::assertSame(['executed' => true, 'result' => 'ok'], \$outcome);
    }
}
```

---

[⬅️ Предишна](06-05-00-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
