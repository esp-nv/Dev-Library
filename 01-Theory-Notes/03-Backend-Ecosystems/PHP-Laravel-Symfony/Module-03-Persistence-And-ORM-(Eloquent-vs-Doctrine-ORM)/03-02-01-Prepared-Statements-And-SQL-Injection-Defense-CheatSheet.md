[⬅️ Предишна](03-02-00-Prepared-Statements-And-SQL-Injection-Defense.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-00-Fetch-Modes-And-Streaming-Large-Results.md)

---

# 🐘 03-02-01. Prepared Statements, Parameter Binding & SQL Injection Defense — Syntax & Cheat Sheet

**Резюме:** Продукционен helper за безопасно търсене в **PDO (`PHP 8.3+`)** — строг бял списък за `ORDER BY` чрез `enum` и `match`, динамичен `IN (...)` с позиционни placeholder-и и `PDO::PARAM_INT`, екраниране на `LIKE ... ESCAPE '\'` и **PHPUnit** тестове срещу SQL инжекция върху SQLite `:memory:`.

---

## 1. Безопасно търсене с бял списък за сортиране, `IN (...)` и `LIKE`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpDatabase;

use PDO;

enum UserSortColumn: string
{
    case Id = 'id';
    case Email = 'email';
    case CreatedAt = 'created_at';
}

enum SortDirection: string
{
    case Asc = 'ASC';
    case Desc = 'DESC';
}

final readonly class SafeUserFinder
{
    public function __construct(
        private PDO \$pdo,
    ) {}

    /**
     * @param list<int> \$ids
     * @return list<array{id: int, email: string}>
     */
    public function findByIds(
        array \$ids,
        UserSortColumn \$sortBy = UserSortColumn::Id,
        SortDirection \$direction = SortDirection::Asc,
    ): array {
        if (\$ids === []) {
            return [];
        }

        \(placeholders = implode(', ', array_fill(0, count(\)ids), '?'));
        orderColumn = match (sortBy) {
            UserSortColumn::Id => 'id',
            UserSortColumn::Email => 'email',
            UserSortColumn::CreatedAt => 'created_at',
        };
        orderDir = match (direction) {
            SortDirection::Asc => 'ASC',
            SortDirection::Desc => 'DESC',
        };

        \$sql = "SELECT id, email FROM users WHERE id IN ({\$placeholders}) ORDER BY {orderColumn orderDir}";
        \$stmt = this->pdo->prepare(sql);

        foreach (array_values(ids) as index => \(id) {\)stmt->bindValue(index + 1, id, PDO::PARAM_INT);
        }

        \$stmt->execute();

        /** @var list<array{id: int, email: string}> \$rows */
        rows = stmt->fetchAll(PDO::FETCH_ASSOC);

        return \$rows;
    }

    /**
     * @return list<array{id: int, email: string}>
     */
    public function searchByEmailPrefix(string prefix, int limit = 20): array
    {
        \(escaped = str_replace(['\\', '\%', '_'], ['\\\\', '\%', '\_'],\)prefix);

        stmt = this->pdo->prepare(
            "SELECT id, email FROM users WHERE email LIKE :pattern ESCAPE '\\' ORDER BY id ASC LIMIT :limit",
        );
        \$stmt->bindValue(':pattern', \(escaped . '\%', PDO::PARAM_STR);\)stmt->bindValue(':limit', max(1, min(100, \(limit)), PDO::PARAM_INT);\)stmt->execute();

        /** @var list<array{id: int, email: string}> \$rows */
        rows = stmt->fetchAll(PDO::FETCH_ASSOC);

        return \$rows;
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
use DevLibrary\PhpDatabase\SafeUserFinder;
use DevLibrary\PhpDatabase\SortDirection;
use DevLibrary\PhpDatabase\UserSortColumn;
use PDO;
use PHPUnit\Framework\TestCase;

final class PreparedStatementsAndDefenseTest extends TestCase
{
    private PDO \$pdo;

    protected function setUp(): void
    {
        \$this->pdo = (new LazyPdoFactory(DatabaseConfig::sqlite(':memory:')))->connection();
        \(this->pdo->exec( 'CREATE TABLE users (id INTEGER PRIMARY KEY, email TEXT NOT NULL, created_at TEXT NOT NULL);', );\)this->pdo->exec(
            "INSERT INTO users (id, email, created_at) VALUES
                (1, 'ivan@example.com', '2026-01-10'),
                (2, '100%_promo@example.com', '2026-02-15'),
                (3, '1000_other@example.com', '2026-03-20');",
        );
    }

    public function testBindsIntegerListAndAllowlistedOrderBySafely(): void
    {
        finder = new SafeUserFinder(this->pdo);

        self::assertSame([], \$finder->findByIds([]));

        rows = finder->findByIds([1, 3], UserSortColumn::Email, SortDirection::Desc);
        self::assertSame([1, 3], array_column(\$rows, 'id'));
    }

    public function testEscapesLikeWildcardsAndNeutralizesInjectionPayloads(): void
    {
        finder = new SafeUserFinder(this->pdo);

        literalMatch = finder->searchByEmailPrefix('100%_');
        self::assertSame([2], array_column(\$literalMatch, 'id'));

        injectionAttempt = finder->searchByEmailPrefix("' OR '1'='1");
        self::assertSame([], \$injectionAttempt);
    }
}
```

---

[⬅️ Предишна](03-02-00-Prepared-Statements-And-SQL-Injection-Defense.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-00-Fetch-Modes-And-Streaming-Large-Results.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
