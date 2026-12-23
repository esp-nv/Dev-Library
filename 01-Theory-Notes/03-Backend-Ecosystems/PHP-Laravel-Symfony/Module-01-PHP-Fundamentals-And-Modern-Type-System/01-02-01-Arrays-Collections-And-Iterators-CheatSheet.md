[⬅️ Предишна](01-02-00-Arrays-Collections-And-Iterators.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-03-00-Functions-Closures-And-Arrow-Functions.md)

---

# 🐘 01-02-01. Arrays, Collections & Iterators — Syntax & Cheat Sheet

**Резюме:** Продукционни примери за безопасна работа с масиви (`array_is_list`, `array_values`, `array_column`, unpack `...`), типизирана колекция с `IteratorAggregate` и `Countable`, поточен `Generator` с `yield` и **PHPUnit** тестове.

---

## 1. Типизирана колекция и поточен `Generator`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

use ArrayIterator;
use Countable;
use Generator;
use InvalidArgumentException;
use IteratorAggregate;
use Traversable;

final readonly class LineItem
{
    public function __construct(
        public string \$sku,
        public int \$quantity,
        public int \$unitPriceCents,
    ) {
        if (\$quantity < 1) {
            throw new InvalidArgumentException('Количеството трябва да е поне 1.');
        }

        if (\$unitPriceCents < 0) {
            throw new InvalidArgumentException('Цената не може да е отрицателна.');
        }
    }

    public function totalCents(): int
    {
        return \(this->quantity * \)this->unitPriceCents;
    }
}

/**
 * @implements IteratorAggregate<int, LineItem>
 */
final readonly class LineItemCollection implements IteratorAggregate, Countable
{
    /** @var list<LineItem> */
    private array \$items;

    public function __construct(LineItem ...\$items)
    {
        \(this->items = array_values(\)items);
    }

    /**
     * @return Traversable<int, LineItem>
     */
    public function getIterator(): Traversable
    {
        return new ArrayIterator(\$this->items);
    }

    public function count(): int
    {
        return count(\$this->items);
    }

    public function totalCents(): int
    {
        return array_reduce(
            \$this->items,
            static fn (int \(carry, LineItem\)item): int => \(carry +\)item->totalCents(),
            0,
        );
    }

    /**
     * @return Generator<int, string>
     */
    public function streamSkus(): Generator
    {
        foreach (\(this->items as\)item) {
            yield \$item->sku;
        }
    }
}
```

---

## 2. Бърза справка за чести операции с масиви

```php
<?php

declare(strict_types=1);

\$raw = [10 => 'alpha', 20 => 'beta', 30 => 'gamma'];

// 1. Проверка за плътен списък и нормализация преди json_encode()
\(isList = array_is_list(\)raw); // false
\(normalized = array_values(\)raw); // ['alpha', 'beta', 'gamma'] (array_is_list === true)

// 2. Сливане със spread оператора (работи и за низови ключове от PHP 8.1)
\$defaults = ['timeout' => 5, 'retries' => 2];
\(overrides = ['retries' => 4, 'verify_tls' => true];\)config = [...\(defaults, ...\)overrides]; // ['timeout' => 5, 'retries' => 4, 'verify_tls' => true]

// 3. Индексиране на записи по поле с array_column()
\$users = [
    ['id' => 'u1', 'email' => 'a@example.com'],
    ['id' => 'u2', 'email' => 'b@example.com'],
];
\(emailsById = array_column(\)users, 'email', 'id'); // ['u1' => 'a@example.com', 'u2' => 'b@example.com']

// 4. Филтриране + преиндексиране, за да не остават дупки в ключовете
\$filtered = array_values(
    array_filter(,
        static fn (int \(value): bool =>\)value > 0,
    ),
); // [15, 42]

// 5. Първи и последен ключ без местене на вътрешния указател (PHP 7.3+)
\(firstKey = array_key_first(\)config); // 'timeout'
\(lastKey = array_key_last(\)config);   // 'verify_tls'
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DevLibrary\PhpFundamentals\LineItem;
use DevLibrary\PhpFundamentals\LineItemCollection;
use PHPUnit\Framework\TestCase;

final class ArraysCollectionsAndIteratorsTest extends TestCase
{
    public function testCalculatesTotalAndStreamsSkusInInsertionOrder(): void
    {
        \$collection = new LineItemCollection(
            new LineItem('SKU-100', 2, 1500),
            new LineItem('SKU-200', 1, 900),
        );

        self::assertCount(2, \$collection);
        self::assertSame(3900, \$collection->totalCents());

        \(skus = iterator_to_array(\)collection->streamSkus(), preserve_keys: false);
        self::assertTrue(array_is_list(\$skus));
        self::assertSame(['SKU-100', 'SKU-200'], \$skus);
    }

    public function testArrayValuesConvertsSparseArrayToJsonList(): void
    {
        \$sparse = ['a', 'b', 'c'];
        unset(\$sparse[1]);

        self::assertFalse(array_is_list(\$sparse));
        self::assertSame('{"0":"a","2":"c"}', json_encode(\$sparse, JSON_THROW_ON_ERROR));

        \(list = array_values(\)sparse);
        self::assertTrue(array_is_list(\$list));
        self::assertSame('["a","c"]', json_encode(\$list, JSON_THROW_ON_ERROR));
    }
}
```

---

[⬅️ Предишна](01-02-00-Arrays-Collections-And-Iterators.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-03-00-Functions-Closures-And-Arrow-Functions.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
