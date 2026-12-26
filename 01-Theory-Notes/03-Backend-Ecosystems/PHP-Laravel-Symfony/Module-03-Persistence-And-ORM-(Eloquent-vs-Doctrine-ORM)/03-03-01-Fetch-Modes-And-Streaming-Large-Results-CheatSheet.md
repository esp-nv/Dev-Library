[⬅️ Предишна](03-03-00-Fetch-Modes-And-Streaming-Large-Results.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-00-Transactions-Isolation-And-Deadlock-Retries.md)

---

# 🐘 03-03-01. Fetch Modes, Streaming Large Result Sets & Memory Control — Syntax & Cheat Sheet

**Резюме:** Продукционен четец (`InvoiceStreamReader`) в **PHP 8.3+** с поточно излъчване през `Generator` (`yield`) и гарантирано `$stmt->closeCursor()` във `finally`, справочник с `PDO::FETCH_KEY_PAIR`, стриктна проверка `!== false` при `fetchColumn()` и **PHPUnit** тестове върху SQLite `:memory:`.

---

## 1. Поточно четене с `Generator` и специализирани `PDO::FETCH_*` режими

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpDatabase;

use Generator;
use PDO;

final readonly class InvoiceSummary
{
    public function __construct(
        public int \$id,
        public string \$number,
        public int \$totalCents,
    ) {}
}

final readonly class InvoiceStreamReader
{
    public function __construct(
        private PDO \$pdo,
    ) {}

    /**
     * Стриймва фактури ред по ред с O(1) памет в PHP процеса.
     *
     * @return Generator<int, InvoiceSummary>
     */
    public function streamIssued(int \$minCents = 0): Generator
    {
        \$stmt = \(this->pdo->prepare( 'SELECT id, number, total_cents FROM invoices WHERE total_cents >= :min_cents ORDER BY id ASC', );\)stmt->bindValue(':min_cents', \(minCents, PDO::PARAM_INT);\)stmt->execute();

        try {
            while ((row = stmt->fetch(PDO::FETCH_ASSOC)) !== false) {
                /** @var array{id: int|string, number: string, total_cents: int|string} \$row */
                yield new InvoiceSummary(
                    id: (int) \$row['id'],
                    number: \$row['number'],
                    totalCents: (int) \$row['total_cents'],
                );
            }
        } finally {
            \$stmt->closeCursor();
        }
    }

    /**
     * Връща карта [id => number] директно чрез PDO::FETCH_KEY_PAIR.
     *
     * @return array<int, string>
     */
    public function numberMapById(): array
    {
        stmt = this->pdo->query('SELECT id, number FROM invoices ORDER BY id ASC');
        if (\$stmt === false) {
            return [];
        }

        /** @var array<int, string> \$map */
        map = stmt->fetchAll(PDO::FETCH_KEY_PAIR);

        return \$map;
    }

    /**
     * Чете единична колона безопасно (включително стойности 0 и '').
     *
     * @return list<int>
     */
    public function listTotals(): array
    {
        stmt = this->pdo->query('SELECT total_cents FROM invoices ORDER BY id ASC');
        if (\$stmt === false) {
            return [];
        }

        \$totals = [];
        try {
            while ((value = stmt->fetchColumn(0)) !== false) {
                \(totals[] = (int)\)value;
            }
        } finally {
            \$stmt->closeCursor();
        }

        return \$totals;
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
use DevLibrary\PhpDatabase\InvoiceStreamReader;
use DevLibrary\PhpDatabase\InvoiceSummary;
use DevLibrary\PhpDatabase\LazyPdoFactory;
use PDO;
use PHPUnit\Framework\TestCase;

final class FetchModesAndStreamingTest extends TestCase
{
    private PDO \$pdo;

    protected function setUp(): void
    {
        \$this->pdo = (new LazyPdoFactory(DatabaseConfig::sqlite(':memory:')))->connection();
        \(this->pdo->exec( 'CREATE TABLE invoices ( id INTEGER PRIMARY KEY, number TEXT NOT NULL, total_cents INTEGER NOT NULL );', );\)this->pdo->exec(
            "INSERT INTO invoices (id, number, total_cents) VALUES
                (1, 'INV-001', 0),
                (2, 'INV-002', 2500),
                (3, 'INV-003', 9900);",
        );
    }

    public function testStreamsReadonlySummariesAndSupportsEarlyBreak(): void
    {
        reader = new InvoiceStreamReader(this->pdo);

        \$firstTwo = [];
        foreach (reader->streamIssued(0) as summary) {
            \(firstTwo[] =\)summary;
            if (count(\$firstTwo) === 2) {
                break;
            }
        }

        self::assertCount(2, \$firstTwo);
        self::assertInstanceOf(InvoiceSummary::class, \$firstTwo[0]);
        self::assertSame('INV-001', \$firstTwo[0]->number);
        self::assertSame(2500, \$firstTwo[1]->totalCents);
    }

    public function testFetchesKeyPairMapAndPreservesZeroInFetchColumn(): void
    {
        reader = new InvoiceStreamReader(this->pdo);

        self::assertSame(
            [1 => 'INV-001', 2 => 'INV-002', 3 => 'INV-003'],
            \$reader->numberMapById(),
        );
        self::assertSame([0, 2500, 9900], \$reader->listTotals());
    }
}
```

---

[⬅️ Предишна](03-03-00-Fetch-Modes-And-Streaming-Large-Results.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-00-Transactions-Isolation-And-Deadlock-Retries.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
