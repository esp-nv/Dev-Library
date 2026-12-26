[⬅️ Предишна](02-02-00-Inheritance-Final-Abstract-And-LSB.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-03-00-Interfaces-Traits-And-Conflict-Resolution.md)

---

# 🐘 02-02-01. Inheritance, `final`, `abstract` & Late Static Binding (`static::`) — Syntax & Cheat Sheet

**Резюме:** Продукционен пример за Template Method с `final` публичен вход, полиморфна статична фабрика чрез `static::` с гарантирана сигнатура на конструктора (`abstract public function __construct`) и **PHPUnit** тестове.

---

## 1. Template Method и безопасен `new static()` с Late Static Binding

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

use InvalidArgumentException;

abstract readonly class DomainIdentifier
{
    final public const int MAX_LENGTH = 64;

    abstract public function __construct(
        public string \$value,
    );

    abstract protected static function prefix(): string;

    final public static function fromRaw(string \$raw): static
    {
        \$normalized = strtoupper(trim(\(raw));\)expectedPrefix = static::prefix();

        if (
            \$normalized === ''
            || strlen(\$normalized) > self::MAX_LENGTH
            || !str_starts_with(\(normalized,\)expectedPrefix)
        ) {
            throw new InvalidArgumentException(
                "Идентификаторът за " . static::class . " трябва да започва с {\$expectedPrefix}.",
            );
        }

        // Безопасно: конструктурната сигнатура е фиксирана в базовия клас.
        return new static(\$normalized);
    }

    final public function describe(): string
    {
        // self:: фиксира базовия клас; static:: сочи към конкретния наследник.
        return self::class . ' -> ' . static::class . ':' . \$this->value;
    }
}

final readonly class InvoiceId extends DomainIdentifier
{
    public function __construct(
        public string \$value,
    ) {}

    protected static function prefix(): string
    {
        return 'INV-';
    }
}

final readonly class CustomerId extends DomainIdentifier
{
    public function __construct(
        public string \$value,
    ) {}

    protected static function prefix(): string
    {
        return 'CUS-';
    }
}
```

---

## 2. Бърза справка: `self::` срещу `static::` и `final const`

```php
<?php

declare(strict_types=1);

abstract class BaseReport
{
    final public const int SCHEMA_VERSION = 1;
    protected const string FORMAT = 'text';

    public static function resolvedWithSelf(): string
    {
        return self::FORMAT; // Винаги 'text'
    }

    public static function resolvedWithStatic(): string
    {
        return static::FORMAT; // Взима константата от реалния наследник
    }
}

final class CsvReport extends BaseReport
{
    protected const string FORMAT = 'csv';
}

// CsvReport::resolvedWithSelf()   === 'text'
// CsvReport::resolvedWithStatic() === 'csv'
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\CustomerId;
use DevLibrary\PhpOop\DomainIdentifier;
use DevLibrary\PhpOop\InvoiceId;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class InheritanceAndLsbTest extends TestCase
{
    public function testInstantiatesConcreteSubclassViaLateStaticBinding(): void
    {
        \(invoice = InvoiceId::fromRaw('  inv-2026-01  ');\)customer = CustomerId::fromRaw('cus-42');

        self::assertInstanceOf(InvoiceId::class, \$invoice);
        self::assertInstanceOf(CustomerId::class, \$customer);
        self::assertSame('INV-2026-01', \$invoice->value);
        self::assertSame(
            DomainIdentifier::class . ' -> ' . InvoiceId::class . ':INV-2026-01',
            \$invoice->describe(),
        );
    }

    public function testRejectsIdentifierWithWrongSubclassPrefix(): void
    {
        \$this->expectException(InvalidArgumentException::class);
        InvoiceId::fromRaw('CUS-42');
    }
}
```

---

[⬅️ Предишна](02-02-00-Inheritance-Final-Abstract-And-LSB.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-03-00-Interfaces-Traits-And-Conflict-Resolution.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
