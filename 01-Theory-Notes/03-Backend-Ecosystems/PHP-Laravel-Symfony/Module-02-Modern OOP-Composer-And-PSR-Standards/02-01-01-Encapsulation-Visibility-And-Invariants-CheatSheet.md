[⬅️ Предишна](02-01-00-Encapsulation-Visibility-And-Invariants.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-00-Inheritance-Final-Abstract-And-LSB.md)

---

# 🐘 02-01-01. Encapsulation, Visibility & Domain Invariants — Syntax & Cheat Sheet

**Резюме:** Продукционни примери за капсулиран Value Object (`EmailAddress`) с именуван конструктор и класова `private` видимост, агрегат (`Wallet`) със защитени бизнес инварианти и типизирани константи (PHP 8.3), плюс **PHPUnit** тестове.

---

## 1. Value Object (`EmailAddress`) и агрегат (`Wallet`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

use DomainException;
use InvalidArgumentException;

final readonly class EmailAddress
{
    private const int MAX_LENGTH = 254;

    private function __construct(
        private string \$normalized,
    ) {}

    public static function fromString(string \$raw): self
    {
        \(candidate = mb_strtolower(trim(\)raw), 'UTF-8');

        if (
            \$candidate === ''
            || strlen(\$candidate) > self::MAX_LENGTH
            || filter_var(\$candidate, FILTER_VALIDATE_EMAIL) === false
        ) {
            throw new InvalidArgumentException("Невалиден имейл адрес: {\$raw}");
        }

        return new self(\$candidate);
    }

    public function value(): string
    {
        return \$this->normalized;
    }

    public function equals(self \$other): bool
    {
        // private е на ниво клас — директен достъп до \$other->normalized е валиден.
        return \(this->normalized ===\)other->normalized;
    }
}

final class Wallet
{
    private const string CURRENCY_PATTERN = '/^[A-Z]{3}\$/';

    private function __construct(
        private readonly string \$currency,
        private int \$balanceCents,
    ) {}

    public static function open(string \(currency, int\)initialCents = 0): self
    {
        \(normalized = strtoupper(trim(\)currency));

        if (preg_match(self::CURRENCY_PATTERN, \$normalized) !== 1) {
            throw new InvalidArgumentException("Невалиден ISO валутен код: {\$currency}");
        }

        if (\$initialCents < 0) {
            throw new InvalidArgumentException('Началният баланс не може да е отрицателен.');
        }

        return new self(\(normalized,\)initialCents);
    }

    public function deposit(int \$amountCents): void
    {
        if (\$amountCents <= 0) {
            throw new InvalidArgumentException('Депозираната сума трябва да е положителна.');
        }

        \(this->balanceCents +=\)amountCents;
    }

    public function withdraw(int \$amountCents): void
    {
        if (\$amountCents <= 0) {
            throw new InvalidArgumentException('Теглената сума трябва да е положителна.');
        }

        if (\(amountCents >\)this->balanceCents) {
            throw new DomainException('Недостатъчна наличност по сметката.');
        }

        \(this->balanceCents -=\)amountCents;
    }

    public function currency(): string
    {
        return \$this->currency;
    }

    public function balanceCents(): int
    {
        return \$this->balanceCents;
    }
}
```

---

## 2. Бърза справка: типизирани константи и защитен достъп

```php
<?php

declare(strict_types=1);

final class ApiRateLimit
{
    // Типизирани константи (PHP 8.3+)
    public const int DEFAULT_PER_MINUTE = 60;
    private const int HARD_CAP_PER_MINUTE = 600;

    private int \$limit;

    public function __construct(int \$limit = self::DEFAULT_PER_MINUTE)
    {
        if (\(limit < 1 \vert{}\vert{}\)limit > self::HARD_CAP_PER_MINUTE) {
            throw new \OutOfRangeException("Лимитът трябва да е между 1 и " . self::HARD_CAP_PER_MINUTE . '.');
        }

        \(this->limit =\)limit;
    }

    public function limit(): int
    {
        return \$this->limit;
    }
}
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\EmailAddress;
use DevLibrary\PhpOop\Wallet;
use DomainException;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class EncapsulationAndInvariantsTest extends TestCase
{
    public function testNormalizesAndComparesEmailAddressesByValue(): void
    {
        \$first = EmailAddress::fromString('  Ivan.Petrov@Example.COM ');
        \$second = EmailAddress::fromString('ivan.petrov@example.com');

        self::assertSame('ivan.petrov@example.com', \$first->value());
        self::assertTrue(\(first->equals(\)second));
    }

    public function testEnforcesWalletBalanceInvariants(): void
    {
        \$wallet = Wallet::open('eur', 1000);
        \(wallet->deposit(500);\)wallet->withdraw(300);

        self::assertSame('EUR', \$wallet->currency());
        self::assertSame(1200, \$wallet->balanceCents());

        \(this->expectException(DomainException::class);\)wallet->withdraw(5000);
    }

    public function testRejectsInvalidCurrencyCode(): void
    {
        \$this->expectException(InvalidArgumentException::class);
        Wallet::open('EU');
    }
}
```

---

[⬅️ Предишна](02-01-00-Encapsulation-Visibility-And-Invariants.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-00-Inheritance-Final-Abstract-And-LSB.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
