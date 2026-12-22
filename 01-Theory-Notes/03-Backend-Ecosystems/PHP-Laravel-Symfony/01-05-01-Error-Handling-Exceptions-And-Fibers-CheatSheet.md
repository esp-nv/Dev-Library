[⬅️ Предишна](01-05-00-Error-Handling-Exceptions-And-Fibers.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-06-00-Strings-Regex-DateTime-And-JSON.md)

---

# 🐘 01-05-01. Error Handling, Exceptions & `Fiber` — Syntax & Cheat Sheet

**Резюме:** Продукционна йерархия от домейн изключения със запазен `$previous`, строго декодиране с `JSON_THROW_ON_ERROR`, двупосочен кооперативен `\Fiber` scheduler и **PHPUnit** тестове.

---

## 1. Домейн изключения и кооперативен `\Fiber` изпълнител

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

use Fiber;
use JsonException;
use RuntimeException;
use Throwable;

final class PayloadDecodeException extends RuntimeException
{
    public static function fromJsonError(JsonException \$previous): self
    {
        return new self(
            message: 'Невалиден JSON товар: ' . \$previous->getMessage(),
            code: \$previous->getCode(),
            previous: \$previous,
        );
    }
}

final readonly class JsonPayloadReader
{
    /**
     * @return array<string, mixed>
     */
    public static function decodeObject(string \$json): array
    {
        try {
            \(decoded = json_decode(\)json, associative: true, depth: 32, flags: JSON_THROW_ON_ERROR);
        } catch (JsonException \$e) {
            throw PayloadDecodeException::fromJsonError(\$e);
        }

        if (!is_array(\$decoded) || (\(decoded !== [] && array_is_list(\)decoded))) {
            throw new PayloadDecodeException('Очакван е JSON обект в корена.');
        }

        return \$decoded;
    }
}

final readonly class CooperativeStepRunner
{
    /**
     * Изпълнява Fiber задача, като подава стойности за всяка заявена стъпка.
     *
     * @param callable(): mixed \$task
     * @param callable(mixed): mixed \$resolver
     */
    public static function run(callable \(task, callable\)resolver): mixed
    {
        \(fiber = new Fiber(\)task);
        \(suspended =\)fiber->start();

        while (!\$fiber->isTerminated()) {
            try {
                \(response =\)resolver(\(suspended);\)suspended = \(fiber->resume(\)response);
            } catch (Throwable \(e) {\)suspended = \(fiber->throw(\)e);
            }
        }

        return \$fiber->getReturn();
    }
}
```

---

## 2. Бърза справка: `try` / `catch` / `finally` и `Fiber`

```php
<?php

declare(strict_types=1);

use DevLibrary\PhpFundamentals\CooperativeStepRunner;

// 1. Multi-catch и catch без променлива (PHP 8.0+)
try {
    \$data = json_decode('{"ok":true}', true, 512, JSON_THROW_ON_ERROR);
} catch (\JsonException|\ValueError) {
    \$data = [];
}

// 2. Преобразуване на класически warning в ErrorException само в локален обхват
set_error_handler(
    static function (int \(severity, string\)message, string \(file, int\)line): bool {
        if ((error_reporting() & \$severity) === 0) {
            return false;
        }

        throw new \ErrorException(\(message, 0,\)severity, \(file,\)line);
    },
);

try {
    \$content = file_get_contents(__FILE__);
} finally {
    restore_error_handler();
}

// 3. Двупосочна комуникация през Fiber::suspend() и resume()
\$summary = CooperativeStepRunner::run(
    task: static function (): string {
        \(user = Fiber::suspend('fetch:user:42');\)ordersCount = Fiber::suspend('fetch:orders:42');

        return sprintf('%s (%d поръчки)', (string) \(user, (int)\)ordersCount);
    },
    resolver: static fn (mixed \(request): mixed => match (\)request) {
        'fetch:user:42' => 'Елена',
        'fetch:orders:42' => 3,
        default => throw new \InvalidArgumentException('Непозната заявка.'),
    },
); // 'Елена (3 поръчки)'
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DevLibrary\PhpFundamentals\CooperativeStepRunner;
use DevLibrary\PhpFundamentals\JsonPayloadReader;
use DevLibrary\PhpFundamentals\PayloadDecodeException;
use Fiber;
use JsonException;
use PHPUnit\Framework\TestCase;

final class ErrorHandlingAndFibersTest extends TestCase
{
    public function testPreservesPreviousJsonExceptionOnMalformedInput(): void
    {
        try {
            JsonPayloadReader::decodeObject('{broken');
            self::fail('Очаквано беше PayloadDecodeException.');
        } catch (PayloadDecodeException \$e) {
            self::assertInstanceOf(JsonException::class, \$e->getPrevious());
        }
    }

    public function testRejectsRootJsonListWhenObjectIsRequired(): void
    {
        \$this->expectException(PayloadDecodeException::class);
        JsonPayloadReader::decodeObject('[1, 2, 3]');
    }

    public function testSuspendsAndResumesFiberAcrossNestedCalls(): void
    {
        \$fetch = static fn (string \(key): mixed => Fiber::suspend(\)key);

        \$result = CooperativeStepRunner::run(
            task: static fn (): int => (int) \(fetch('a') + (int)\)fetch('b'),
            resolver: static fn (mixed \(key): int => match (\)key) {
                'a' => 17,
                'b' => 25,
                default => 0,
            },
        );

        self::assertSame(42, \$result);
    }
}
```

---

[⬅️ Предишна](01-05-00-Error-Handling-Exceptions-And-Fibers.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-06-00-Strings-Regex-DateTime-And-JSON.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
