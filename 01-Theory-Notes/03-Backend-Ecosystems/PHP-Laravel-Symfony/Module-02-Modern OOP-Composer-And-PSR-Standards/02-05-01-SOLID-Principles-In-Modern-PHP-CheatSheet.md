[⬅️ Предишна](02-05-00-SOLID-Principles-In-Modern-PHP.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-06-00-Magic-Methods-And-Serialization-Traps.md)

---

# 🐘 02-05-01. SOLID Principles in Modern PHP 8.3+ — Syntax & Cheat Sheet

**Резюме:** Продукционен пример, обединяващ петте принципа **SOLID** — разделени интерфейси (`DiscountRule`, `ReceiptPublisher`), отворен за разширяване `CheckoutPricer` без `switch`/`match` по вид отстъпка, обърнати зависимости през конструктор и **PHPUnit** тестове с лек in-memory fake.

---

## 1. Разширяема система за ценообразуване и публикуване (SRP, OCP, LSP, ISP, DIP)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

use InvalidArgumentException;

interface DiscountRule
{
    /**
     * Връща отстъпката в най-малка парична единица (>= 0 и <= \$subtotalCents).
     */
    public function discountFor(int \$subtotalCents, string \$customerTier): int;
}

interface ReceiptPublisher
{
    public function publish(string \$orderId, int \$finalCents): void;
}

final readonly class PercentageTierDiscount implements DiscountRule
{
    public function __construct(
        private string \$tier,
        private int \$percent,
    ) {
        if (\$percent < 1 || \$percent > 90) {
            throw new InvalidArgumentException('Процентът трябва да е между 1 и 90.');
        }
    }

    public function discountFor(int \$subtotalCents, string \$customerTier): int
    {
        if (\$subtotalCents <= 0 || \$customerTier !== \$this->tier) {
            return 0;
        }

        return intdiv(\$subtotalCents * \$this->percent, 100);
    }
}

final readonly class FixedThresholdDiscount implements DiscountRule
{
    public function __construct(
        private int \$minSubtotalCents,
        private int \$amountCents,
    ) {
        if (\$minSubtotalCents < 1 || \$amountCents < 1) {
            throw new InvalidArgumentException('Прагът и сумата трябва да са положителни.');
        }
    }

    public function discountFor(int \$subtotalCents, string \$customerTier): int
    {
        if (\$subtotalCents < \$this->minSubtotalCents) {
            return 0;
        }

        return min(\$subtotalCents, \$this->amountCents);
    }
}

final readonly class CheckoutProcessor
{
    /** @var list<DiscountRule> */
    private array \$rules;

    /**
     * @param iterable<DiscountRule> \$rules
     */
    public function __construct(
        iterable \$rules,
        private ReceiptPublisher \$publisher,
    ) {
        \$collected = [];
        foreach (\$rules as \$rule) {
            \$collected[] = \$rule;
        }

        \$this->rules = \$collected;
    }

    public function complete(string \$orderId, int \$subtotalCents, string \$customerTier): int
    {
        if (\$subtotalCents < 0) {
            throw new InvalidArgumentException('Междинната сума не може да е отрицателна.');
        }

        \$totalDiscount = 0;
        foreach (\$this->rules as \$rule) {
            \$totalDiscount += \$rule->discountFor(\$subtotalCents, \$customerTier);
        }

        \$finalCents = max(0, \$subtotalCents - \$totalDiscount);
        \$this->publisher->publish(\$orderId, \$finalCents);

        return \$finalCents;
    }
}
```

---

## 2. Unit тестове (`PHPUnit`) с лек Fake вместо тежък Mock

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\CheckoutProcessor;
use DevLibrary\PhpOop\FixedThresholdDiscount;
use DevLibrary\PhpOop\PercentageTierDiscount;
use DevLibrary\PhpOop\ReceiptPublisher;
use PHPUnit\Framework\TestCase;

final class SolidPrinciplesTest extends TestCase
{
    public function testComposesNewDiscountRulesWithoutModifyingProcessor(): void
    {
        \$recorded = [];
        \$fakePublisher = new class (\$recorded) implements ReceiptPublisher {
            /** @param array<string, int> \$recorded */
            public function __construct(
                private array &\$recorded,
            ) {}

            public function publish(string \$orderId, int \$finalCents): void
            {
                \$this->recorded[\$orderId] = \$finalCents;
            }
        };

        \$processor = new CheckoutProcessor(
            rules: [
                new PercentageTierDiscount('vip', 10),
                new FixedThresholdDiscount(5000, 500),
            ],
            publisher: \$fakePublisher,
        );

        \$final = \$processor->complete('ORD-99', 10000, 'vip');

        self::assertSame(8500, \$final);
        self::assertSame(['ORD-99' => 8500], \$recorded);
    }
}
```

---

[⬅️ Предишна](02-05-00-SOLID-Principles-In-Modern-PHP.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-06-00-Magic-Methods-And-Serialization-Traps.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
