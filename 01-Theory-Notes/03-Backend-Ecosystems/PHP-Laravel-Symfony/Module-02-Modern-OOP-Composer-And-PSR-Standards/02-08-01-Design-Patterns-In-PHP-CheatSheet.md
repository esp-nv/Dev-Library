[⬅️ Предишна](02-08-00-Design-Patterns-In-PHP.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-96-Performance-And-Optimizations.md)

---

# 🐘 02-08-01. Design Patterns in PHP 8.3+ — Syntax & Cheat Sheet

**Резюме:** Продукционен пример, комбиниращ **Strategy**, изчерпателен **Factory** с `enum` и `match`, кеширащ **Decorator** и композируема **Specification** за валидация на поръчки в **PHP 8.3+**, плюс **PHPUnit** тестове.

---

## 1. Strategy, Factory, Decorator и Specification в един кохерентен модул

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

enum ShippingMethod: string
{
    case Standard = 'standard';
    case Express = 'express';
}

interface ShippingRateCalculator
{
    public function calculateCents(int \$weightGrams): int;
}

final readonly class StandardShippingCalculator implements ShippingRateCalculator
{
    public function calculateCents(int \$weightGrams): int
    {
        return 500 + intdiv(max(0, \$weightGrams), 1000) * 150;
    }
}

final readonly class ExpressShippingCalculator implements ShippingRateCalculator
{
    public function calculateCents(int \$weightGrams): int
    {
        return 1200 + intdiv(max(0, \$weightGrams), 1000) * 300;
    }
}

final class MemoizedShippingCalculator implements ShippingRateCalculator
{
    /** @var array<int, int> */
    private array \$cache = [];

    public function __construct(
        private readonly ShippingRateCalculator \$inner,
    ) {}

    public function calculateCents(int \$weightGrams): int
    {
        return \$this->cache[\$weightGrams] ??= \$this->inner->calculateCents(\$weightGrams);
    }
}

final readonly class ShippingCalculatorFactory
{
    public function create(ShippingMethod \$method): ShippingRateCalculator
    {
        // Без default: добавянето на нов enum case се хваща веднага от статичен анализ.
        \$calculator = match (\$method) {
            ShippingMethod::Standard => new StandardShippingCalculator(),
            ShippingMethod::Express => new ExpressShippingCalculator(),
        };

        return new MemoizedShippingCalculator(\$calculator);
    }
}

final readonly class OrderContext
{
    public function __construct(
        public int \$totalCents,
        public bool \$hasVerifiedAddress,
    ) {}
}

interface OrderSpecification
{
    public function isSatisfiedBy(OrderContext \$order): bool;
}

final readonly class MinimumOrderTotalSpec implements OrderSpecification
{
    public function __construct(
        private int \$minCents,
    ) {}

    public function isSatisfiedBy(OrderContext \$order): bool
    {
        return \$order->totalCents >= \$this->minCents;
    }
}

final readonly class VerifiedAddressSpec implements OrderSpecification
{
    public function isSatisfiedBy(OrderContext \$order): bool
    {
        return \$order->hasVerifiedAddress;
    }
}

final readonly class AllOfSpecification implements OrderSpecification
{
    /** @var list<OrderSpecification> */
    private array \$specs;

    public function __construct(OrderSpecification ...\$specs)
    {
        \$this->specs = array_values(\$specs);
    }

    public function isSatisfiedBy(OrderContext \$order): bool
    {
        foreach (\$this->specs as \$spec) {
            if (!\$spec->isSatisfiedBy(\$order)) {
                return false;
            }
        }

        return true;
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\AllOfSpecification;
use DevLibrary\PhpOop\MemoizedShippingCalculator;
use DevLibrary\PhpOop\MinimumOrderTotalSpec;
use DevLibrary\PhpOop\OrderContext;
use DevLibrary\PhpOop\ShippingCalculatorFactory;
use DevLibrary\PhpOop\ShippingMethod;
use DevLibrary\PhpOop\ShippingRateCalculator;
use DevLibrary\PhpOop\VerifiedAddressSpec;
use PHPUnit\Framework\TestCase;

final class DesignPatternsInPhpTest extends TestCase
{
    public function testBuildsStrategyViaFactoryAndMemoizesCallsWithDecorator(): void
    {
        \$factory = new ShippingCalculatorFactory();
        \$express = \$factory->create(ShippingMethod::Express);

        self::assertSame(1800, \$express->calculateCents(2500));

        \$calls = 0;
        \$spy = new class (\$calls) implements ShippingRateCalculator {
            public function __construct(private int &\$calls) {}

            public function calculateCents(int \$weightGrams): int
            {
                \$this->calls++;

                return 900;
            }
        };

        \$memoized = new MemoizedShippingCalculator(\$spy);
        self::assertSame(900, \$memoized->calculateCents(1000));
        self::assertSame(900, \$memoized->calculateCents(1000));
        self::assertSame(1, \$calls);
    }

    public function testComposesBusinessRulesWithSpecification(): void
    {
        \$eligibleForFreeExpress = new AllOfSpecification(
            new MinimumOrderTotalSpec(5000),
            new VerifiedAddressSpec(),
        );

        self::assertTrue(\$eligibleForFreeExpress->isSatisfiedBy(new OrderContext(6000, true)));
        self::assertFalse(\$eligibleForFreeExpress->isSatisfiedBy(new OrderContext(6000, false)));
        self::assertFalse(\$eligibleForFreeExpress->isSatisfiedBy(new OrderContext(3000, true)));
    }
}
```

---

[⬅️ Предишна](02-08-00-Design-Patterns-In-PHP.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
