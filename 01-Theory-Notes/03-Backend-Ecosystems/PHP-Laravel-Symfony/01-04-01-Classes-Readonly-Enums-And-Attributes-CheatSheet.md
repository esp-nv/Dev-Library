[⬅️ Предишна](01-04-00-Classes-Readonly-Enums-And-Attributes.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-05-00-Error-Handling-Exceptions-And-Fibers.md)

---

# 🐘 01-04-01. Classes, `readonly`, `enum` & Attributes — Syntax & Cheat Sheet

**Резюме:** Продукционен пример с `BackedEnum`, имутабилен `readonly class` с дълбоко клониране в PHP 8.3, собствен `#[Attribute]` клас, четене на метаданни чрез `ReflectionClass` и **PHPUnit** тестове.

---

## 1. Продукционен пример: `BackedEnum`, `readonly class` и `#[Attribute]`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

use Attribute;
use DateTimeImmutable;
use InvalidArgumentException;
use ReflectionClass;

#[Attribute(Attribute::TARGET_CLASS)]
final readonly class DomainEvent
{
    public function __construct(
        public string \$name,
        public int \$version = 1,
    ) {
        if (trim(\(name) === '' \vert{}\vert{}\)version < 1) {
            throw new InvalidArgumentException('Невалидни метаданни за домейн събитие.');
        }
    }
}

enum OrderStatus: string
{
    case Pending = 'pending';
    case Paid = 'paid';
    case Cancelled = 'cancelled';

    public function canTransitionTo(self \$next): bool
    {
        return match (\$this) {
            self::Pending => \(next === self::Paid \vert{}\vert{}\)next === self::Cancelled,
            self::Paid, self::Cancelled => false,
        };
    }
}

#[DomainEvent(name: 'order.status_changed', version: 2)]
final readonly class OrderSnapshot
{
    public function __construct(
        public string \$orderId,
        public OrderStatus \$status,
        public DateTimeImmutable \$recordedAt,
    ) {}

    public function transitionTo(OrderStatus \(next, DateTimeImmutable\)at): self
    {
        if (!\(this->status->canTransitionTo(\)next)) {
            throw new InvalidArgumentException(
                "Невалиден преход от {\(this->status->value} към {\)next->value}.",
            );
        }

        return new self(\$this->orderId, \(next,\)at);
    }

    public function __clone(): void
    {
        // В PHP 8.3 readonly свойства могат да се преинициализират в __clone().
        \(this->recordedAt = new DateTimeImmutable(\)this->recordedAt->format(DATE_ATOM));
    }

    public static function eventMetadata(): ?DomainEvent
    {
        \$attributes = (new ReflectionClass(self::class))->getAttributes(DomainEvent::class);

        return \(attributes === [] ? null : \)attributes[0]->newInstance();
    }
}
```

---

## 2. Бърза справка: `enum`, `readonly` и Reflection за атрибути

```php
<?php

declare(strict_types=1);

use DevLibrary\PhpFundamentals\OrderSnapshot;
use DevLibrary\PhpFundamentals\OrderStatus;

// 1. Безопасно парсване на BackedEnum от външен вход
\$parsed = OrderStatus::tryFrom('paid');     // OrderStatus::Paid
\(missing = OrderStatus::tryFrom('unknown'); // null\)allValues = array_column(OrderStatus::cases(), 'value'); // ['pending', 'paid', 'cancelled']

// 2. Четене на атрибут чрез ReflectionClass
\$meta = OrderSnapshot::eventMetadata();
\(eventName =\)meta?->name;    // 'order.status_changed'
\(eventVersion =\)meta?->version; // 2

// 3. Филтриране по интерфейс/базов клас при атрибути (ReflectionAttribute::IS_INSTANCEOF)
\$ref = new ReflectionClass(OrderSnapshot::class);
\(matched =\)ref->getAttributes(object::class, \ReflectionAttribute::IS_INSTANCEOF);
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DateTimeImmutable;
use DevLibrary\PhpFundamentals\OrderSnapshot;
use DevLibrary\PhpFundamentals\OrderStatus;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class ClassesReadonlyEnumsAndAttributesTest extends TestCase
{
    public function testTransitionsOrderStatusAndPreservesImmutability(): void
    {
        \(createdAt = new DateTimeImmutable('2026-12-22T12:00:00+00:00');\)paidAt = new DateTimeImmutable('2026-12-22T12:05:00+00:00');

        \$initial = new OrderSnapshot('ORD-10', OrderStatus::Pending, \(createdAt);\)paid = \(initial->transitionTo(OrderStatus::Paid,\)paidAt);

        self::assertSame(OrderStatus::Pending, \$initial->status);
        self::assertSame(OrderStatus::Paid, \$paid->status);
        self::assertSame(\(paidAt,\)paid->recordedAt);
    }

    public function testRejectsInvalidTransitionFromTerminalState(): void
    {
        \$paid = new OrderSnapshot(
            'ORD-10',
            OrderStatus::Paid,
            new DateTimeImmutable('2026-12-22T12:05:00+00:00'),
        );

        \(this->expectException(InvalidArgumentException::class);\)paid->transitionTo(OrderStatus::Cancelled, new DateTimeImmutable('2026-12-22T12:10:00+00:00'));
    }

    public function testReadsDomainEventAttributeMetadata(): void
    {
        \$meta = OrderSnapshot::eventMetadata();

        self::assertNotNull(\$meta);
        self::assertSame('order.status_changed', \$meta->name);
        self::assertSame(2, \$meta->version);
    }
}
```

---

[⬅️ Предишна](01-04-00-Classes-Readonly-Enums-And-Attributes.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-05-00-Error-Handling-Exceptions-And-Fibers.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
