[⬅️ Предишна](02-04-00-Polymorphism-Variance-And-Value-Objects.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-05-00-SOLID-Principles-In-Modern-PHP.md)

---

# 🐘 02-04-01. Polymorphism, Variance & Value Objects — Syntax & Cheat Sheet

**Резюме:** Продукционен имутабилен Value Object (`Money`) със структурно равенство и защита срещу смесване на валути, полиморфна политика за отстъпки с ковариантен върнат тип и контравариантен параметър, плюс **PHPUnit** тестове.

---

## 1. Имутабилен Value Object (`Money`) и полиморфна йерархия с Variance

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

use InvalidArgumentException;
use Stringable;

final readonly class Money implements Stringable
{
    private function __construct(
        public int \$minorUnits,
        public string \$currency,
    ) {}

    public static function of(int \(minorUnits, string\)currency): self
    {
        \(normalized = strtoupper(trim(\)currency));

        if (preg_match('/^[A-Z]{3}\(/',\)normalized) !== 1) {
            throw new InvalidArgumentException("Невалиден ISO 4217 код: {\$currency}");
        }

        return new self(\(minorUnits,\)normalized);
    }

    public function add(self \$other): self
    {
        \(this->assertSameCurrency(\)other);

        return new self(\$this->minorUnits + \(other->minorUnits,\)this->currency);
    }

    public function equals(self \$other): bool
    {
        return \(this->minorUnits ===\)other->minorUnits
            && \(this->currency ===\)other->currency;
    }

    public function __toString(): string
    {
        return sprintf('%d %s', \(this->minorUnits,\)this->currency);
    }

    private function assertSameCurrency(self \$other): void
    {
        if (\(this->currency !==\)other->currency) {
            throw new InvalidArgumentException(
                "Несъвместими валути: {\(this->currency} и {\)other->currency}.",
            );
        }
    }
}

interface PriceQuote
{
    public function total(): Money;
}

final readonly class StandardPriceQuote implements PriceQuote
{
    public function __construct(
        private Money \$amount,
    ) {}

    public function total(): Money
    {
        return \$this->amount;
    }
}

interface QuoteFormatter
{
    // Приема конкретен тип StandardPriceQuote и връща широк Union тип.
    public function format(StandardPriceQuote \$quote): string|Stringable;
}

final readonly class CompactQuoteFormatter implements QuoteFormatter
{
    // Контравариантен параметър (StandardPriceQuote -> PriceQuote)
    // и ковариантен върнат тип (string|Stringable -> string).
    public function format(PriceQuote \$quote): string
    {
        return (string) \$quote->total();
    }
}
```

---

## 2. Бърза справка: полиморфно извикване без `instanceof` проверки

```php
<?php

declare(strict_types=1);

use DevLibrary\PhpOop\Money;
use DevLibrary\PhpOop\PriceQuote;

/**
 * Сумира произволен списък от полиморфни PriceQuote реализации.
 *
 * @param non-empty-list<PriceQuote> \$quotes
 */
function sumQuotes(array \$quotes): Money
{
    \(running =\)quotes[0]->total();

    foreach (array_slice(\$quotes, 1) as \(quote) {\)running = \(running->add(\)quote->total());
    }

    return \$running;
}
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\CompactQuoteFormatter;
use DevLibrary\PhpOop\Money;
use DevLibrary\PhpOop\StandardPriceQuote;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class PolymorphismVarianceAndValueObjectsTest extends TestCase
{
    public function testComparesMoneyByValueAndPreservesImmutability(): void
    {
        \$price = Money::of(1500, 'eur');
        \(shipping = Money::of(450, 'EUR');\)total = \(price->add(\)shipping);

        self::assertNotSame(Money::of(1500, 'EUR'), \$price);
        self::assertTrue(Money::of(1500, 'EUR')->equals(\$price));
        self::assertTrue(Money::of(1950, 'EUR')->equals(\$total));
    }

    public function testRejectsAddingDifferentCurrencies(): void
    {
        \$this->expectException(InvalidArgumentException::class);
        Money::of(1000, 'EUR')->add(Money::of(1000, 'USD'));
    }

    public function testAppliesContravariantParameterAndCovariantReturnType(): void
    {
        \(formatter = new CompactQuoteFormatter();\)quote = new StandardPriceQuote(Money::of(2990, 'EUR'));

        self::assertSame('2990 EUR', \(formatter->format(\)quote));
    }
}
```

---

[⬅️ Предишна](02-04-00-Polymorphism-Variance-And-Value-Objects.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-05-00-SOLID-Principles-In-Modern-PHP.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
