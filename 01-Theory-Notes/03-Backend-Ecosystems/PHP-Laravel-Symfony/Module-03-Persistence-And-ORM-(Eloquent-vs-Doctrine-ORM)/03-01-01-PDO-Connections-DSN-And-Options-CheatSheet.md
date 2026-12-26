[⬅️ Предишна](03-01-00-PDO-Connections-DSN-And-Options.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-00-Prepared-Statements-And-SQL-Injection-Defense.md)

---

# 🐘 03-01-01. PDO Connections, DSN, Attributes & Timeouts — Syntax & Cheat Sheet

**Резюме:** Продукционна конфигурация (`DatabaseConfig`) и мързелива фабрика (`LazyPdoFactory`) за **PostgreSQL**, **MySQL (`utf8mb4`)** и **SQLite** с `#[SensitiveParameter]`, безопасни PDO атрибути и **PHPUnit** тестове върху SQLite `:memory:`.

---

## 1. Типизирана конфигурация и мързелива фабрика за `PDO`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpDatabase;

use InvalidArgumentException;
use PDO;
use SensitiveParameter;

final readonly class DatabaseConfig
{
    private function __construct(
        public string \$dsn,
        public ?string \$username,
        #[SensitiveParameter]
        public ?string \$password,
        public int \$connectTimeoutSeconds,
        public bool \$isSqlite,
    ) {}

    public static function postgres(
        string \$host,
        string \$database,
        string \$username,
        #[SensitiveParameter]
        string \$password,
        int \$port = 5432,
        string \$sslMode = 'require',
        int \$connectTimeoutSeconds = 5,
    ): self {
        self::assertPositiveTimeout(\$connectTimeoutSeconds);

        \$dsn = sprintf(
            'pgsql:host=%s;port=%d;dbname=%s;sslmode=%s;connect_timeout=%d',
            \$host,
            \(port,\)database,
            \(sslMode,\)connectTimeoutSeconds,
        );

        return new self(dsn, username, password, connectTimeoutSeconds, isSqlite: false);
    }

    public static function mysql(
        string \$host,
        string \$database,
        string \$username,
        #[SensitiveParameter]
        string \$password,
        int \$port = 3306,
        int \$connectTimeoutSeconds = 5,
    ): self {
        self::assertPositiveTimeout(\$connectTimeoutSeconds);

        \$dsn = sprintf(
            'mysql:host=%s;port=%d;dbname=%s;charset=utf8mb4',
            \$host,
            \(port,\)database,
        );

        return new self(dsn, username, password, connectTimeoutSeconds, isSqlite: false);
    }

    public static function sqlite(string path = ':memory:', int connectTimeoutSeconds = 5): self
    {
        self::assertPositiveTimeout(\$connectTimeoutSeconds);

        return new self(
            dsn: 'sqlite:' . \$path,
            username: null,
            password: null,
            connectTimeoutSeconds: \$connectTimeoutSeconds,
            isSqlite: true,
        );
    }

    private static function assertPositiveTimeout(int \$seconds): void
    {
        if (\(seconds < 1 \vert{}\vert{}\)seconds > 60) {
            throw new InvalidArgumentException('Таймаутът за свързване трябва да е между 1 и 60 секунди.');
        }
    }
}

final class LazyPdoFactory
{
    private ?PDO \$connection = null;

    public function __construct(
        private readonly DatabaseConfig \$config,
    ) {}

    public function connection(): PDO
    {
        if (\$this->connection !== null) {
            return \$this->connection;
        }

        \$pdo = new PDO(
            dsn: \$this->config->dsn,
            username: \$this->config->username,
            password: \$this->config->password,
            options: [
                PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION,
                PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC,
                PDO::ATTR_EMULATE_PREPARES => false,
                PDO::ATTR_PERSISTENT => false,
                PDO::ATTR_TIMEOUT => \$this->config->connectTimeoutSeconds,
            ],
        );

        if (\(this->config->isSqlite) {\)pdo->exec('PRAGMA foreign_keys = ON;');
            \(pdo->exec('PRAGMA busy_timeout = ' . (\)this->config->connectTimeoutSeconds * 1000) . ';');
        }

        this->connection = pdo;

        return \$pdo;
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
use InvalidArgumentException;
use PDO;
use PHPUnit\Framework\TestCase;

final class PdoConnectionsAndOptionsTest extends TestCase
{
    public function testBuildsExpectedDsnStringsAndRejectsInvalidTimeout(): void
    {
        \(pg = DatabaseConfig::postgres('db.internal', 'billing', 'app', 'secret-pass');\)mysql = DatabaseConfig::mysql('db.internal', 'billing', 'app', 'secret-pass');

        self::assertSame(
            'pgsql:host=db.internal;port=5432;dbname=billing;sslmode=require;connect_timeout=5',
            \$pg->dsn,
        );
        self::assertSame(
            'mysql:host=db.internal;port=3306;dbname=billing;charset=utf8mb4',
            \$mysql->dsn,
        );

        \$this->expectException(InvalidArgumentException::class);
        DatabaseConfig::sqlite(':memory:', connectTimeoutSeconds: 0);
    }

    public function testReusesSingleConnectionAndEnablesSqliteForeignKeys(): void
    {
        \$factory = new LazyPdoFactory(DatabaseConfig::sqlite(':memory:'));

        first = factory->connection();
        second = factory->connection();

        self::assertSame(first, second);
        self::assertSame(PDO::ERRMODE_EXCEPTION, \$first->getAttribute(PDO::ATTR_ERRMODE));
        self::assertSame(PDO::FETCH_ASSOC, \$first->getAttribute(PDO::ATTR_DEFAULT_FETCH_MODE));
        self::assertSame(1, (int) \$first->query('PRAGMA foreign_keys;')->fetchColumn());
    }
}
```

---

[⬅️ Предишна](03-00-Intro-To-Databases-And-PDO.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-00-Prepared-Statements-And-SQL-Injection-Defense.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
