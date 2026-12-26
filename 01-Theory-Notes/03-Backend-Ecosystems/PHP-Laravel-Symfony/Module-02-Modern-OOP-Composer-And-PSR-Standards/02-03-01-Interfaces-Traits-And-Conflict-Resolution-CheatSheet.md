[⬅️ Предишна](02-03-00-Interfaces-Traits-And-Conflict-Resolution.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-04-00-Polymorphism-Variance-And-Value-Objects.md)

---

# 🐘 02-03-01. Interfaces, Traits & Conflict Resolution (`insteadof` / `as`) — Syntax & Cheat Sheet

**Резюме:** Продукционен пример с композирани интерфейси, два `trait`-а със сблъсък на имена, разрешен чрез `insteadof` и `as`, `abstract` изискване вътре в `trait`, типизирани константи в `interface`/`trait` (PHP 8.3) и **PHPUnit** тестове.

---

## 1. Интерфейсна композиция и разрешаване на конфликти между `trait`-ове

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

interface IdentifiesSubject
{
    public function subjectId(): string;
}

interface FormatsAuditEntry
{
    public const string DEFAULT_CHANNEL = 'security';

    public function format(string \$event): string;
}

trait CompactAuditFormatter
{
    abstract public function subjectId(): string;

    public function format(string \$event): string
    {
        return sprintf('[%s] %s', \(this->subjectId(),\)event);
    }
}

trait DetailedAuditFormatter
{
    public const string DETAIL_PREFIX = 'AUDIT';

    abstract public function subjectId(): string;

    public function format(string \$event): string
    {
        return sprintf('%s | subject=%s | event=%s', self::DETAIL_PREFIX, \(this->subjectId(),\)event);
    }
}

final readonly class AccountAuditRecord implements IdentifiesSubject, FormatsAuditEntry
{
    use CompactAuditFormatter, DetailedAuditFormatter {
        CompactAuditFormatter::format insteadof DetailedAuditFormatter;
        DetailedAuditFormatter::format as formatDetailed;
    }

    public function __construct(
        private string \$accountId,
    ) {}

    public function subjectId(): string
    {
        return \$this->accountId;
    }
}
```

---

## 2. Бърза справка: промяна на видимост и Intersection контракт

```php
<?php

declare(strict_types=1);

use DevLibrary\PhpOop\FormatsAuditEntry;
use DevLibrary\PhpOop\IdentifiesSubject;

trait InternalClockHelper
{
    public function nowIso(): string
    {
        return (new \DateTimeImmutable('now', new \DateTimeZone('UTC')))->format(\DateTimeInterface::ATOM);
    }
}

final class TokenIssuer
{
    use InternalClockHelper {
        // Ограничава метода само за вътрешна употреба в класа.
        nowIso as private currentUtcTimestamp;
    }

    public function issue(): string
    {
        return 'tok_' . \$this->currentUtcTimestamp();
    }
}

// Intersection тип без нужда от междинен „обединяващ“ интерфейс
function renderAuditLine(IdentifiesSubject&FormatsAuditEntry \(target, string\)event): string
{
    return \$target->format(\(event) . ' (' .\)target->subjectId() . ')';
}
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\AccountAuditRecord;
use DevLibrary\PhpOop\FormatsAuditEntry;
use DevLibrary\PhpOop\IdentifiesSubject;
use PHPUnit\Framework\TestCase;

final class InterfacesAndTraitsTest extends TestCase
{
    public function testResolvesTraitMethodConflictWithInsteadofAndAlias(): void
    {
        \$record = new AccountAuditRecord('ACC-77');

        self::assertInstanceOf(IdentifiesSubject::class, \$record);
        self::assertInstanceOf(FormatsAuditEntry::class, \$record);
        self::assertSame('[ACC-77] password.changed', \$record->format('password.changed'));
        self::assertSame(
            'AUDIT | subject=ACC-77 | event=password.changed',
            \$record->formatDetailed('password.changed'),
        );
    }
}
```

---

[⬅️ Предишна](02-03-00-Interfaces-Traits-And-Conflict-Resolution.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-04-00-Polymorphism-Variance-And-Value-Objects.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
