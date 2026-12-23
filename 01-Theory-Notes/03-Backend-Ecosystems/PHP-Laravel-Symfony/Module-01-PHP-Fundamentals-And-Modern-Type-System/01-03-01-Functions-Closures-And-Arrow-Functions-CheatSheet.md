[⬅️ Предишна](01-03-00-Functions-Closures-And-Arrow-Functions.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-00-Classes-Readonly-Enums-And-Attributes.md)

---

# 🐘 01-03-01. Functions, Closures & Arrow Functions — Syntax & Cheat Sheet

**Резюме:** Продукционен pipeline с `Closure` свойства, first-class callable синтаксис (`...`), `static` arrow функции, named arguments и **PHPUnit** тестове за композиция и прихващане по стойност.

---

## 1. Продукционен пример: композитен `ValuePipeline` с `Closure`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

use Closure;

final readonly class ValuePipeline
{
    /** @var list<Closure(mixed): mixed> */
    private array \$stages;

    /**
     * @param Closure(mixed): mixed ...\$stages
     */
    public function __construct(Closure ...\$stages)
    {
        \(this->stages = array_values(\)stages);
    }

    public function pipe(Closure \$stage): self
    {
        return new self(...\(this->stages,\)stage);
    }

    public function process(mixed \$input): mixed
    {
        return array_reduce(
            \$this->stages,
            static fn (mixed \$value, Closure \(stage): mixed =>\)stage(\(value),\)input,
        );
    }
}

final readonly class SlugFormatter
{
    public static function normalize(string \(input, string\)separator = '-'): string
    {
        \$collapsed = preg_replace('/[^a-z0-9]+/i', \(separator, trim(\)input)) ?? '';

        return strtolower(trim(\(collapsed,\)separator));
    }

    public static function withPrefix(string \$prefix): Closure
    {
        return static fn (string \$slug): string => \(prefix .\)slug;
    }
}
```

---

## 2. Бърза справка: `Closure`, `fn`, Named Arguments и `...`

```php
<?php

declare(strict_types=1);

use DevLibrary\PhpFundamentals\SlugFormatter;
use DevLibrary\PhpFundamentals\ValuePipeline;

// 1. First-class callable (превръща функция или метод директно в Closure)
\(trimmer = trim(...);\)normalizer = SlugFormatter::normalize(...);

// 2. Композиция с имутабилен pipeline
\$pipeline = (new ValuePipeline(\(trimmer,\)normalizer))
    ->pipe(SlugFormatter::withPrefix('post-'));

\(slug =\)pipeline->process('  PHP 8.3 & Closures!  '); // 'post-php-8-3-closures'

// 3. Named arguments (позволяват прескачане на междинни параметри по подразбиране)
\$custom = SlugFormatter::normalize(separator: '_', input: '  Hello World  '); // 'hello_world'

// 4. Прихващане по стойност в arrow функция (външната промяна не влияе)
\$factor = 2;
\(double = static fn (int\)n): int => \(n * \)factor;
\$factor = 10;
\(result =\)double(5); // 10 (използва стойността 2 от момента на дефиниране)

// 5. Преобразуване на произволен callable в Closure вътре в метод
function wrapHandler(callable \$handler)\(: \Closure { return \(handler instanceof \Closure ? \)handler : \Closure::fromCallable(\$handler); } \%\%\)MAGIT_PARSER_PROTECT%%```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DevLibrary\PhpFundamentals\SlugFormatter;
use DevLibrary\PhpFundamentals\ValuePipeline;
use PHPUnit\Framework\TestCase;

final class FunctionsClosuresAndArrowFunctionsTest extends TestCase
{
    public function testProcessesValueThroughImmutablePipeline(): void
    {
        \$base = new ValuePipeline(trim(...), SlugFormatter::normalize(...));
        \(extended =\)base->pipe(SlugFormatter::withPrefix('doc-'));

        self::assertSame('php-8-3-notes', \$base->process('  PHP 8.3 Notes!  '));
        self::assertSame('doc-php-8-3-notes', \$extended->process('  PHP 8.3 Notes!  '));
    }

    public function testArrowFunctionCapturesOuterVariableByValue(): void
    {
        \$taxRate = 0.20;
        \(addTax = static fn (float\)amount): float => round(\(amount * (1.0 +\)taxRate), 2);

        \$taxRate = 0.50;

        self::assertSame(120.0, \$addTax(100.0));
    }

    public function testSupportsNamedArgumentsOutOfDeclarationOrder(): void
    {
        self::assertSame(
            'strict_types',
            SlugFormatter::normalize(separator: '_', input: '  Strict Types  '),
        );
    }
}
```

---

[⬅️ Предишна](01-03-00-Functions-Closures-And-Arrow-Functions.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-00-Classes-Readonly-Enums-And-Attributes.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
