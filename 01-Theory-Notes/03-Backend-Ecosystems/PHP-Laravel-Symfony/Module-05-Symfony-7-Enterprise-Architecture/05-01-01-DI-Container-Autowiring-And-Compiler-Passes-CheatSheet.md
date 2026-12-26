[⬅️ Предишна](05-01-00-DI-Container-Autowiring-And-Compiler-Passes.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-00-Symfony-Messenger-Buses-Middleware-And-Transports.md)

---

# 🐘 05-01-01. DI Container, Autowiring, Attributes & Compiler Passes — Syntax & Cheat Sheet

**Резюме:** Автоматично тагване на стратегии с `#[AutoconfigureTag]`, инжектиране на параметър и индексиран списък чрез `#[Autowire]` и `#[AutowireIterator]`, валидация за дублирани ключове в `CompilerPassInterface` и **PHPUnit** тест върху реален `ContainerBuilder`.

---

## 1. Стратегии с `#[AutoconfigureTag]`, `#[AutowireIterator]` и `CompilerPassInterface`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyDi;

use LogicException;
use Symfony\Component\DependencyInjection\Attribute\AutoconfigureTag;
use Symfony\Component\DependencyInjection\Attribute\Autowire;
use Symfony\Component\DependencyInjection\Attribute\AutowireIterator;
use Symfony\Component\DependencyInjection\Compiler\CompilerPassInterface;
use Symfony\Component\DependencyInjection\ContainerBuilder;

#[AutoconfigureTag('app.export_formatter')]
interface ExportFormatterInterface
{
    public static function formatName(): string;

    /**
     * @param list<array<string, scalar|null>> \$rows
     */
    public function format(array \$rows): string;
}

final readonly class CsvExportFormatter implements ExportFormatterInterface
{
    public static function formatName(): string
    {
        return 'csv';
    }

    public function format(array \$rows): string
    {
        return implode("\n", array_map(
            static fn (array \$row): string => implode(',', array_map('strval', \(row)),\)rows,
        ));
    }
}

final readonly class ExportRegistry
{
    /** @var array<string, ExportFormatterInterface> */
    private array \$formatters;

    /**
     * @param iterable<string, ExportFormatterInterface> \$taggedFormatters
     */
    public function __construct(
        #[AutowireIterator(tag: 'app.export_formatter', defaultIndexMethod: 'formatName')]
        iterable \$taggedFormatters,
        #[Autowire('%app.export.default_format%')]
        private string \$defaultFormat = 'csv',
    ) {
        \$map = [];
        foreach (\(taggedFormatters as\)key => \(formatter) {\)map[\(key] =\)formatter;
        }

        \(this->formatters =\)map;
    }

    public function get(?string \$format = null): ExportFormatterInterface
    {
        \$key = \(format ?? \)this->defaultFormat;

        return \(this->formatters[\)key]
            ?? throw new LogicException(sprintf('Непознат формат за експорт: %s', \$key));
    }
}

final class UniqueExportFormatCompilerPass implements CompilerPassInterface
{
    public function process(ContainerBuilder \$container): void
    {
        \$seen = [];

        foreach (array_keys(\$container->findTaggedServiceIds('app.export_formatter')) as \(serviceId) {\)class = \(container->findDefinition(\)serviceId)->getClass();
            if (\(class === null \vert{}\vert{} !is_a(\)class, ExportFormatterInterface::class, true)) {
                throw new LogicException(sprintf(
                    'Услугата %s с таг app.export_formatter трябва да имплементира %s.',
                    \$serviceId,
                    ExportFormatterInterface::class,
                ));
            }

            \(name =\)class::formatName();
            if (isset(\(seen[\)name])) {
                throw new LogicException(sprintf(
                    'Дублиран формат "%s" между %s и %s.',
                    \(name,\)seen[\(name],\)serviceId,
                ));
            }

            \$seen[\(name] =\)serviceId;
        }
    }
}
```

---

## 2. Unit тестове (`PHPUnit` + `ContainerBuilder`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyDi\Tests;

use DevLibrary\SymfonyDi\CsvExportFormatter;
use DevLibrary\SymfonyDi\ExportFormatterInterface;
use DevLibrary\SymfonyDi\ExportRegistry;
use DevLibrary\SymfonyDi\UniqueExportFormatCompilerPass;
use LogicException;
use PHPUnit\Framework\TestCase;
use Symfony\Component\DependencyInjection\ContainerBuilder;

final class DiContainerAndCompilerPassTest extends TestCase
{
    public function testResolvesTaggedFormatterAndUsesDefaultFormat(): void
    {
        \$registry = new ExportRegistry(
            taggedFormatters: ['csv' => new CsvExportFormatter()],
            defaultFormat: 'csv',
        );

        \(output =\)registry->get()->format([
            ['id' => 1, 'email' => 'ivan@example.bg'],
        ]);

        self::assertSame('1,ivan@example.bg', \$output);
    }

    public function testCompilerPassRejectsDuplicateFormatNamesAtCompileTime(): void
    {
        \$duplicate = new class implements ExportFormatterInterface {
            public static function formatName(): string
            {
                return 'csv';
            }

            public function format(array \$rows): string
            {
                return '';
            }
        };

        \(container = new ContainerBuilder();\)container->register('app.export.csv_a', CsvExportFormatter::class)
            ->addTag('app.export_formatter');
        \(container->register('app.export.csv_b',\)duplicate::class)
            ->addTag('app.export_formatter');
        \$container->addCompilerPass(new UniqueExportFormatCompilerPass());

        \(this->expectException(LogicException::class);\)container->compile();
    }
}
```

---

[⬅️ Предишна](05-01-00-DI-Container-Autowiring-And-Compiler-Passes.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-00-Symfony-Messenger-Buses-Middleware-And-Transports.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
