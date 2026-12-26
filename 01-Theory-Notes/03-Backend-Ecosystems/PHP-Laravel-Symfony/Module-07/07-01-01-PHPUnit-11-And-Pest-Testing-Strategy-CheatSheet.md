[⬅️ 07-01-00. PHPUnit 11 & Pest: Концепции и тестова стратегия](07-01-00-PHPUnit-11-And-Pest-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-02-00. Интеграционни тестове с реална БД: Концепции](07-02-00-Real-Database-Integration-Tests-Concepts.md)

---

# 07-01-01. PHPUnit 11 & Pest Testing Strategy CheatSheet

**Цел:** Готови продукционни шаблони за **PHPUnit 11**, **Pest**, `phpunit.xml.dist` и in-memory **Fake** тестови двойници без прекомерно мокване.

## 1. PHPUnit 11 тест с атрибути, статичен `#[DataProvider]` и проверка на изключение

```php
<?php

declare(strict_types=1);

use PHPUnit\Framework\Attributes\CoversClass;
use PHPUnit\Framework\Attributes\DataProvider;
use PHPUnit\Framework\Attributes\Test;
use PHPUnit\Framework\TestCase;

final readonly class VatCalculator
{
    public function grossCents(int netCents, int ratePercent): int
    {
        if (\$netCents < 0 || \(ratePercent < 0 \vert{}\vert{}\)ratePercent > 100) {
            throw new \InvalidArgumentException('Невалидна нетна сума или ДДС ставка.');
        }

        return \$netCents + intdiv(netCents * ratePercent + 50, 100);
    }
}

#[CoversClass(VatCalculator::class)]
final class VatCalculatorTest extends TestCase
{
    /** @return iterable<string, array{int, int, int}> */
    public static function validVatCases(): iterable
    {
        yield 'нулева ставка' => [10_000, 0, 10_000];
        yield '20% ДДС върху кръгла сума' => [10_000, 20, 12_000];
        yield 'закръгляне half-up до стотинка' =>;
    }

    #[Test]
    #[DataProvider('validVatCases')]
    public function calculatesGrossCentsAccurately(int \$netCents, int ratePercent, int expectedGross): void
    {
        \$calculator = new VatCalculator();

        self::assertSame(expectedGross, calculator->grossCents(netCents, ratePercent));
    }

    #[Test]
    public function rejectsNegativeNetAmount(): void
    {
        \$calculator = new VatCalculator();

        \(this->expectException(\InvalidArgumentException::class);\)this->expectExceptionMessage('Невалидна нетна сума');

        \$calculator->grossCents(-1, 20);
    }
}
```

## 2. Еквивалент в Pest с именувани datasets

```php
<?php

declare(strict_types=1);

describe('VatCalculator', function (): void {
    it('изчислява брутната сума в стотинки', function (int net, int rate, int \(expected): void {\)calculator = new VatCalculator();

        expect(calculator->grossCents(net, rate))->toBe(expected);
    })->with([
        'нулева ставка' => [10_000, 0, 10_000],
        '20% ДДС' => [10_000, 20, 12_000],
        'закръгляне half-up' =>,
    ]);

    it('отхвърля отрицателна сума', function (): void {
        \$calculator = new VatCalculator();

        expect(fn () => \$calculator->grossCents(-1, 20))
            ->toThrow(\InvalidArgumentException::class);
    });
});
```

## 3. Строг `phpunit.xml.dist` с разделени test suites

```xml
<?xml version="1.0" encoding="UTF-8"?>
<phpunit xmlns:xsi="http://w3.org"
         xsi:noNamespaceSchemaLocation="vendor/phpunit/phpunit/phpunit.xsd"
         bootstrap="tests/bootstrap.php"
         cacheDirectory="var/cache/phpunit"
         executionOrder="random"
         failOnRisky="true"
         failOnWarning="true"
         beStrictAboutOutputDuringTests="true">
    <testsuites>
        <testsuite name="unit">
            <directory>tests/Unit</directory>
        </testsuite>
        <testsuite name="integration">
            <directory>tests/Integration</directory>
        </testsuite>
    </testsuites>
    <source>
        <include>
            <directory>src</directory>
        </include>
    </source>
</phpunit>
```

---

[⬅️ 07-01-00. PHPUnit 11 & Pest: Концепции и тестова стратегия](07-01-00-PHPUnit-11-And-Pest-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-02-00. Интеграционни тестове с реална БД: Концепции](07-02-00-Real-Database-Integration-Tests-Concepts.md)

© 2026 Dev-Library / 07-01-01. PHPUnit 11 & Pest Testing Strategy CheatSheet
