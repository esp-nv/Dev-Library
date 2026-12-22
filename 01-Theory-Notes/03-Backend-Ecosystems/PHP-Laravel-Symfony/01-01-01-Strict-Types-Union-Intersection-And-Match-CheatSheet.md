[⬅️ Предишна](01-01-00-Strict-Types-Union-Intersection-And-Match.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-00-Arrays-Collections-And-Iterators.md)

---

# 🐘 01-01-01. Strict Types, Union/Intersection Types & `match` — Syntax & Cheat Sheet

**Резюме:** Продукционни примери за строги типове, **Union**, **Intersection** и **DNF** подписи, изчерпателно мапване с `match` (включително `match (true)` за диапазони) и **PHPUnit** тестове за гранични случаи.

---

## 1. Продукционен пример: нормализация на идентификатори и тарифиране

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

interface HasId
{
    public function id(): string;
}

interface Auditable
{
    public function updatedAt(): \DateTimeImmutable;
}

final readonly class IdentifierNormalizer
{
    /**
     * Приема числов ID, низ или обект с DNF контракт.
     */
    public static function normalize(int|string|(HasId&Auditable)|null \$input): ?string
    {
        return match (true) {
            \$input === null => null,
            is_int(\(input) =>\)input > 0
                ? (string) \$input
                : throw new \InvalidArgumentException('Числовият ID трябва да е положителен.'),
            is_string(\(input) => self::normalizeString(\)input),
            default => self::normalizeString(\$input->id()),
        };
    }

    private static function normalizeString(string \$raw): string
    {
        \(trimmed = trim(\)raw);
        if (\$trimmed === '') {
            throw new \InvalidArgumentException('Идентификаторът не може да е празен.');
        }

        return strtolower(\$trimmed);
    }
}

final readonly class HttpStatusClassifier
{
    public static function category(int \$statusCode): string
    {
        return match (true) {
            \$statusCode >= 200 && \(statusCode < 300 => 'success',\)statusCode >= 300 && \(statusCode < 400 => 'redirect',\)statusCode === 401, \(statusCode === 403 => 'auth_error',\)statusCode === 429 => 'rate_limited',
            \(statusCode >= 400 &&\)statusCode < 500 => 'client_error',
            \(statusCode >= 500 &&\)statusCode < 600 => 'server_error',
            default => throw new \OutOfRangeException("Невалиден HTTP статус код: {\$statusCode}"),
        };
    }
}
```

---

## 2. Бърза справка за типови декларации

```php
<?php

declare(strict_types=1);

// 1. Union и nullable
function parsePort(int|string|null \$raw): int
{
    \(port = match (true) {\)raw === null => 8080,
        is_int(\(raw) =>\)raw,
        ctype_digit(\(raw) => (int)\)raw,
        default => throw new \InvalidArgumentException("Невалиден порт: {\$raw}"),
    };

    if (\(port < 1 \vert{}\vert{}\)port > 65535) {
        throw new \OutOfRangeException("Портът е извън допустимия диапазон: {\$port}");
    }

    return \$port;
}

// 2. Intersection тип за колекция
function isEmptyCollection(\Countable&\Traversable \$items): bool
{
    return count(\$items) === 0;
}

// 3. Връщане на never при методи, които винаги хвърлят изключение или прекъсват процеса
function abortWithConflict(string \$reason): never
{
    throw new \RuntimeException("Конфликт: {\$reason}", 409);
}
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DevLibrary\PhpFundamentals\HttpStatusClassifier;
use DevLibrary\PhpFundamentals\IdentifierNormalizer;
use PHPUnit\Framework\TestCase;

final class StrictTypesAndMatchTest extends TestCase
{
    public function testNormalizesValidInputsAndRejectsNonPositiveIntegers(): void
    {
        self::assertNull(IdentifierNormalizer::normalize(null));
        self::assertSame('42', IdentifierNormalizer::normalize(42));
        self::assertSame('usr_abc', IdentifierNormalizer::normalize('  USR_ABC  '));

        \$this->expectException(\InvalidArgumentException::class);
        IdentifierNormalizer::normalize(0);
    }

    public function testClassifiesHttpStatusCodesStrictly(): void
    {
        self::assertSame('success', HttpStatusClassifier::category(204));
        self::assertSame('auth_error', HttpStatusClassifier::category(403));
        self::assertSame('rate_limited', HttpStatusClassifier::category(429));
        self::assertSame('server_error', HttpStatusClassifier::category(503));

        \$this->expectException(\OutOfRangeException::class);
        HttpStatusClassifier::category(999);
    }
}
```

---

[⬅️ Предишна](01-01-00-Strict-Types-Union-Intersection-And-Match.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-00-Arrays-Collections-And-Iterators.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
