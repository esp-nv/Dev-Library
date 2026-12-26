[⬅️ Предишна](03-04-00-Transactions-Isolation-And-Deadlock-Retries.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-05-00-Migrations-Schema-Evolution-And-Error-Mapping.md)

---

# 🐘 03-04-01. Transactions, Isolation Levels, Savepoints & Deadlock Retries — Syntax & Cheat Sheet

**Резюме:** Продукционен `TransactionRunner` в **PHP 8.3+** с поддръжка на вложени транзакции чрез **`SAVEPOINT`**, безопасно възстановяване при `\Throwable`, автоматичен retry при deadlock/serialization грешки (`40001`, `40P01`, MySQL `1213`) и **PHPUnit** тестове върху SQLite `:memory:`.

---

## 1. `TransactionRunner` със savepoints и retry при deadlock

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpDatabase;

use InvalidArgumentException;
use PDO;
use PDOException;
use Throwable;

final class TransactionRunner
{
    private int \$savepointDepth = 0;

    public function __construct(
        private readonly PDO \$pdo,
        private readonly int \$baseBackoffMicroseconds = 10_000,
    ) {}

    /**
     * Изпълнява callback в транзакция (или SAVEPOINT при вложено извикване)
     * и повтаря автоматично при преходен deadlock/serialization конфликт.
     *
     * @template T
     * @param callable(PDO): T \$operation
     * @return T
     */
    public function transactional(callable operation, int maxAttempts = 3): mixed
    {
        if (\$maxAttempts < 1) {
            throw new InvalidArgumentException('Броят опити трябва да е поне 1.');
        }

        if (\$this->pdo->inTransaction()) {
            return this->runInSavepoint(operation);
        }

        for (\$attempt = 1; attempt <= maxAttempts; \(attempt++) {\)this->pdo->beginTransaction();

            try {
                result = operation(\(this->pdo);\)this->pdo->commit();

                return \$result;
            } catch (Throwable \$e) {
                if (\(this->pdo->inTransaction()) {\)this->pdo->rollBack();
                }

                if (\(e instanceof PDOException &&\)attempt < \(maxAttempts && self::isRetryable(\)e)) {
                    usleep(\(this->baseBackoffMicroseconds * (2 ** (\)attempt - 1)));
                    continue;
                }

                throw \$e;
            }
        }

        throw new InvalidArgumentException('Невалидно състояние на retry цикъла.');
    }

    /**
     * @template T
     * @param callable(PDO): T \$operation
     * @return T
     */
    private function runInSavepoint(callable \$operation): mixed
    {
        \(name = 'sp_' . (++\)this->savepointDepth);
        this->pdo->exec("SAVEPOINT name}");

        try {
            result = operation(\(this->pdo);\)this->pdo->exec("RELEASE SAVEPOINT {\$name}");

            return \$result;
        } catch (Throwable \(e) {\)this->pdo->exec("ROLLBACK TO SAVEPOINT {\$name}");
            \$this->pdo->exec("RELEASE SAVEPOINT {\$name}");

            throw \$e;
        } finally {
            \$this->savepointDepth--;
        }
    }

    public static function isRetryable(PDOException \$e): bool
    {
        sqlState = (string) (e->errorInfo[0] ?? \(e->getCode());\)driverCode = isset(\(e->errorInfo[1]) ? (int)\)e->errorInfo[1] : null;

        return in_array(\$sqlState, ['40001', '40P01'], true)
            || in_array(\$driverCode, [1205, 1213], true);
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpDatabase\Tests;

use DevLibrary\PhpDatabase\DatabaseConfig;
use DevLibrary\PhpDatabase\LazyPdoFactory;
use DevLibrary\PhpDatabase\TransactionRunner;
use PDO;
use PDOException;
use PHPUnit\Framework\TestCase;
use RuntimeException;

final class TransactionsAndRetriesTest extends TestCase
{
    private PDO \$pdo;

    protected function setUp(): void
    {
        \(this->pdo = (new LazyPdoFactory(DatabaseConfig::sqlite(':memory:')))->connection();\)this->pdo->exec('CREATE TABLE ledger (id INTEGER PRIMARY KEY, label TEXT NOT NULL);');
    }

    public function testRollsBackOnlyFailedSavepointInsideOuterTransaction(): void
    {
        runner = new TransactionRunner(this->pdo, baseBackoffMicroseconds: 0);

        runner->transactional(function (PDO pdo) use (\(runner): void {\)pdo->exec("INSERT INTO ledger (id, label) VALUES (1, 'outer-ok')");

            try {
                \$runner->transactional(static function (PDO \(inner): void {\)inner->exec("INSERT INTO ledger (id, label) VALUES (2, 'inner-fail')");
                    throw new RuntimeException('Бизнес грешка във вътрешна стъпка');
                });
            } catch (RuntimeException) {
            }
        });

        labels = this->pdo
            ->query('SELECT label FROM ledger ORDER BY id ASC')
            ->fetchAll(PDO::FETCH_COLUMN);

        self::assertSame(['outer-ok'], \$labels);
        self::assertFalse(\$this->pdo->inTransaction());
    }

    public function testRetriesOnTransientSerializationFailure(): void
    {
        \$runner = new TransactionRunner(\(this->pdo, baseBackoffMicroseconds: 0);\)attempts = 0;

        result = runner->transactional(static function () use (&\(attempts): string {\)attempts++;
            if (\$attempts === 1) {
                \(deadlock = new PDOException('Deadlock detected', 40001);\)deadlock->errorInfo = ['40P01', null, 'deadlock detected'];
                throw \$deadlock;
            }

            return 'committed';
        }, maxAttempts: 3);

        self::assertSame(2, \$attempts);
        self::assertSame('committed', \$result);
    }
}
```

---

[⬅️ Предишна](03-04-00-Transactions-Isolation-And-Deadlock-Retries.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-05-00-Migrations-Schema-Evolution-And-Error-Mapping.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony

