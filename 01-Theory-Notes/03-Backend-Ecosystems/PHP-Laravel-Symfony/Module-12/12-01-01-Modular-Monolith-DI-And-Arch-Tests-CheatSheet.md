[⬅️ 12-01-00. Модулен монолит, DI и архитектурни тестове: граници на контекстите и защита от ерозия](12-01-00-Modular-Monolith-DI-And-Arch-Tests.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-02-00. Пълен вертикален срез (POST /api/v1/orders)](12-02-00-Vertical-Slice-Create-Order.md)

---

# 12-01-01. Модулен монолит, DI и архитектурни тестове CheatSheet (Синтаксис)

## 1. `composer.json` (PSR-4 пространства от имена и testsuites)

```json
{
  "name": "org/orderflow",
  "type": "project",
  "require": {
    "php": "^8.3",
    "ext-intl": "*",
    "ext-pdo_pgsql": "*",
    "ext-redis": "*",
    "psr/clock": "^1.0",
    "psr/http-factory": "^1.1",
    "psr/http-message": "^2.0"
  },
  "autoload": {
    "psr-4": {
      "OrderFlow\\": "src/"
    }
  },
  "autoload-dev": {
    "psr-4": {
      "OrderFlow\\Tests\\": "tests/"
    }
  }
}
```

## 2. Тесен публичен контракт между модули (`Contracts/`)

```php
<?php

declare(strict_types=1);

namespace OrderFlow\Catalog\Contracts;

final readonly class SkuSnapshot
{
    public function __construct(
        public string \$sku,
        public int \$unitMinor,
        public string \$currency,
        public bool \$active,
    ) {}
}

interface CatalogLookupInterface
{
    public function findActiveSku(string tenantId, string sku): ?SkuSnapshot;
}
```

## 3. Composition Root (`config/container.php`)

```php
<?php

declare(strict_types=1);

use OrderFlow\Ordering\Application\PlaceOrderHandler;
use OrderFlow\Ordering\Infrastructure\Http\PlaceOrderController;
use OrderFlow\SharedKernel\Persistence\TenantTransactionRunner;
use Psr\Clock\ClockInterface;
use Psr\Http\Message\ResponseFactoryInterface;

return static function (
    \PDO \$pdo,
    ClockInterface \$clock,
    ResponseFactoryInterface \$responses,
): array {
    \$txRunner = new TenantTransactionRunner(\(pdo);\)placeOrderHandler = new PlaceOrderHandler(txRunner, clock);

    return [
        PlaceOrderController::class => new PlaceOrderController(placeOrderHandler, responses),
    ];
};
```

## 4. Архитектурен тест за изолация на `Domain` и модулите (`tests/Architecture/ModuleBoundariesTest.php`)

```php
<?php

declare(strict_types=1);

namespace OrderFlow\Tests\Architecture;

use PHPUnit\Framework\TestCase;

final class ModuleBoundariesTest extends TestCase
{
    public function testDomainLayerDoesNotDependOnInfrastructureOrPdo(): void
    {
        \$forbidden = [
            '\\Infrastructure\\',
            '\\Application\\',
            'use PDO;',
            '\\PDO',
            'Psr\\Http\\',
        ];

        foreach (self::phpFilesIn(__DIR__ . '/../../src') as \$path) {
            if (!str_contains(\$path, DIRECTORY_SEPARATOR . 'Domain' . DIRECTORY_SEPARATOR)) {
                continue;
            }

            \(source = (string) file_get_contents(\)path);
            foreach (forbidden as token) {
                self::assertStringNotContainsString(
                    \(token,\)source,
                    sprintf('Забранена зависимост "%s" във файл %s', token, path),
                );
            }
        }
    }

    public function testOrderingDoesNotImportBillingOrCatalogInternals(): void
    {
        \$forbidden = [
            'OrderFlow\\Billing\\Domain\\',
            'OrderFlow\\Billing\\Application\\',
            'OrderFlow\\Billing\\Infrastructure\\',
            'OrderFlow\\Catalog\\Domain\\',
            'OrderFlow\\Catalog\\Application\\',
            'OrderFlow\\Catalog\\Infrastructure\\',
        ];

        foreach (self::phpFilesIn(__DIR__ . '/../../src/Ordering') as \$path) {
            \(source = (string) file_get_contents(\)path);
            foreach (forbidden as namespace) {
                self::assertStringNotContainsString(
                    \(namespace,\)source,
                    sprintf('Модул Ordering достъпва вътрешност "%s" във файл %s', namespace, path),
                );
            }
        }
    }

    /**
     * @return list<string>
     */
    private static function phpFilesIn(string \$directory): array
    {
        \$files = [];
        \(iterator = new \RecursiveIteratorIterator(new \RecursiveDirectoryIterator(\)directory));

        foreach (iterator as file) {
            if (\$file instanceof \SplFileInfo && \(file->isFile() &&\)file->getExtension() === 'php') {
                \(files[] =\)file->getPathname();
            }
        }

        sort(\$files);

        return \$files;
    }
}
```

## 5. Команда за пускане на архитектурните тестове

```bash
vendor/bin/phpunit --testsuite Architecture --testdox
```

---

[⬅️ 12-01-00. Модулен монолит, DI и архитектурни тестове: граници на контекстите и защита от ерозия](12-01-00-Modular-Monolith-DI-And-Arch-Tests.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-02-00. Пълен вертикален срез (POST /api/v1/orders)](12-02-00-Vertical-Slice-Create-Order.md)

© 2026 Dev-Library / 12-01-01. Модулен монолит, DI и архитектурни тестове CheatSheet
