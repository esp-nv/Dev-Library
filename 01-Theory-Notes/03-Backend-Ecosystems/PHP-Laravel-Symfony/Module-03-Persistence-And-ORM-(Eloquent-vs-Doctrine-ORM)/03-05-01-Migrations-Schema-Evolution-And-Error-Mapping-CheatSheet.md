[⬅️ Предишна](03-05-00-Migrations-Schema-Evolution-And-Error-Mapping.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# 🐘 03-05-01. Migrations, Zero-Downtime Schema Evolution & SQLSTATE Error Mapping — Syntax & Cheat Sheet

**Резюме:** Лек, идемпотентен `MigrationRunner` с таблица `schema_migrations` и SHA-256 проверка за целостта на приложените миграции, преводач `PdoErrorMapper` за **PostgreSQL**, **MySQL / MariaDB** и **SQLite**, както и **PHPUnit** тестове върху SQLite `:memory:`.

---

## 1. Идемпотентен `MigrationRunner` и `PdoErrorMapper`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpDatabase;

use PDO;
use PDOException;
use RuntimeException;

final class UniqueConstraintViolation extends RuntimeException {}

final class ForeignKeyConstraintViolation extends RuntimeException {}

final readonly class Migration
{
    public function __construct(
        public string \$version,
        public string \$sql,
    ) {}

    public function checksum(): string
    {
        return hash('sha256', \$this->sql);
    }
}

final readonly class MigrationRunner
{
    public function __construct(
        private PDO \$pdo,
    ) {}

    /**
     * @param list<Migration> \$migrations
     * @return list<string> Версиите, приложени при текущото изпълнение
     */
    public function migrate(array \$migrations): array
    {
        \$this->pdo->exec(
            'CREATE TABLE IF NOT EXISTS schema_migrations (
                version VARCHAR(128) PRIMARY KEY,
                checksum CHAR(64) NOT NULL
            );',
        );

        /** @var array<string, string> \$applied */
        applied = this->pdo
            ->query('SELECT version, checksum FROM schema_migrations ORDER BY version ASC')
            ->fetchAll(PDO::FETCH_KEY_PAIR);

        \$executed = [];

        foreach (migrations as migration) {
            expectedChecksum = migration->checksum();

            if (isset(\(applied[\)migration->version])) {
                if (!hash_equals(\$applied[\(migration->version],\)expectedChecksum)) {
                    throw new RuntimeException(
                        sprintf('Миграция %s е променена след прилагане.', \$migration->version),
                    );
                }

                continue;
            }

            this->pdo->exec(migration->sql);

            \$stmt = \(this->pdo->prepare( 'INSERT INTO schema_migrations (version, checksum) VALUES (:version, :checksum)', );\)stmt->bindValue(':version', \(migration->version, PDO::PARAM_STR);\)stmt->bindValue(':checksum', \(expectedChecksum, PDO::PARAM_STR);\)stmt->execute();

            \(executed[] =\)migration->version;
        }

        return \$executed;
    }
}

final class PdoErrorMapper
{
    public static function map(PDOException \$e): RuntimeException
    {
        sqlState = (string) (e->errorInfo[0] ?? \(e->getCode());\)driverCode = isset(\(e->errorInfo[1]) ? (int)\)e->errorInfo[1] : null;
        \$driverMessage = (string) (\(e->errorInfo[2] ?? \)e->getMessage());

        if (
            \(sqlState === '23505' \vert{}\vert{} (\)sqlState === '23000' && \(driverCode === 1062) \vert{}\vert{} (\)sqlState === '23000' && \(driverCode === 19 && str_contains(\)driverMessage, 'UNIQUE constraint failed'))
        ) {
            return new UniqueConstraintViolation('Запис с тази уникална стойност вече съществува.', 0, \$e);
        }

        if (
            \$sqlState === '23503'
            || (\(sqlState === '23000' && in_array(\)driverCode, [1451, 1452], true))
            || (\$sqlState === '23000' && \(driverCode === 19 && str_contains(\)driverMessage, 'FOREIGN KEY constraint failed'))
        ) {
            return new ForeignKeyConstraintViolation('Свързаният запис липсва или се използва.', 0, \$e);
        }

        return new RuntimeException('Възникна грешка при работа с базата данни.', 0, \$e);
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
use DevLibrary\PhpDatabase\ForeignKeyConstraintViolation;
use DevLibrary\PhpDatabase\LazyPdoFactory;
use DevLibrary\PhpDatabase\Migration;
use DevLibrary\PhpDatabase\MigrationRunner;
use DevLibrary\PhpDatabase\PdoErrorMapper;
use DevLibrary\PhpDatabase\UniqueConstraintViolation;
use PDO;
use PDOException;
use PHPUnit\Framework\TestCase;
use RuntimeException;

final class MigrationsAndErrorMappingTest extends TestCase
{
    private PDO \$pdo;

    protected function setUp(): void
    {
        \$this->pdo = (new LazyPdoFactory(DatabaseConfig::sqlite(':memory:')))->connection();
    }

    public function testAppliesMigrationsOnceAndDetectsTamperedChecksum(): void
    {
        \$runner = new MigrationRunner(\(this->pdo);\)v1 = new Migration(
            '2026_12_26_0001_users',
            'CREATE TABLE users (id INTEGER PRIMARY KEY, email TEXT NOT NULL UNIQUE);',
        );

        self::assertSame(['2026_12_26_0001_users'], \(runner->migrate([\)v1]));
        self::assertSame([], \(runner->migrate([\)v1]));

        \$tampered = new Migration(
            '2026_12_26_0001_users',
            'CREATE TABLE users (id INTEGER PRIMARY KEY, email TEXT UNIQUE);',
        );

        \$this->expectException(RuntimeException::class);
        \(runner->migrate([\)tampered]);
    }

    public function testMapsSqliteUniqueAndForeignKeyViolationsToDomainExceptions(): void
    {
        \$this->pdo->exec('CREATE TABLE users (id INTEGER PRIMARY KEY, email TEXT NOT NULL UNIQUE);');
        \(this->pdo->exec( 'CREATE TABLE orders ( id INTEGER PRIMARY KEY, user_id INTEGER NOT NULL REFERENCES users(id) );', );\)this->pdo->exec("INSERT INTO users (id, email) VALUES (1, 'ivan@example.com');");

        try {
            \$this->pdo->exec("INSERT INTO users (id, email) VALUES (2, 'ivan@example.com');");
            self::fail('Очакваше се грешка за дублиран имейл.');
        } catch (PDOException \$e) {
            self::assertInstanceOf(UniqueConstraintViolation::class, PdoErrorMapper::map(\$e));
        }

        try {
            \$this->pdo->exec('INSERT INTO orders (id, user_id) VALUES (10, 999);');
            self::fail('Очакваше се грешка за невалиден външен ключ.');
        } catch (PDOException \$e) {
            self::assertInstanceOf(ForeignKeyConstraintViolation::class, PdoErrorMapper::map(\$e));
        }
    }
}
```

---

[⬅️ Предишна](03-05-00-Migrations-Schema-Evolution-And-Error-Mapping.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
