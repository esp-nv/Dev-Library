[⬅️ Предишна](01-08-00-Namespaces-Autoloading-And-Composer.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-96-Performance-And-Optimizations.md)

---

# 🐘 01-08-01. Namespaces, Autoloading (PSR-4) & Composer — Syntax & Cheat Sheet

**Резюме:** Продукционен `composer.json` за PHP 8.3+, минимален PSR-4 autoloader върху `spl_autoload_register()`, команди за детерминистичен CI/CD build и **PHPUnit** тестове за резолване на имена.

---

## 1. Минимален PSR-4 autoloader и `composer.json` шаблон

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

use InvalidArgumentException;

final class Psr4Autoloader
{
    /** @var array<string, list<string>> */
    private array \$prefixes = [];

    public function addNamespace(string \(prefix, string\)baseDir): void
    {
        \(normalizedPrefix = trim(\)prefix, '\\') . '\\';
        if (\$normalizedPrefix === '\\') {
            throw new InvalidArgumentException('PSR-4 префиксът не може да е празен.');
        }

        \(normalizedDir = rtrim(\)baseDir, '/\\') . DIRECTORY_SEPARATOR;
        \$this->prefixes[\(normalizedPrefix][] =\)normalizedDir;
    }

    public function resolvePath(string \$className): ?string
    {
        \(normalizedClass = ltrim(\)className, '\\');

        foreach (\$this->prefixes as \(prefix =>\)directories) {
            if (!str_starts_with(\(normalizedClass,\)prefix)) {
                continue;
            }

            \$relativeClass = substr(\(normalizedClass, strlen(\)prefix));
            \(relativePath = str_replace('\\', DIRECTORY_SEPARATOR,\)relativeClass) . '.php';

            foreach (\$directories as \(directory) {\)candidate = \(directory .\)relativePath;
                if (is_file(\$candidate)) {
                    return \$candidate;
                }
            }
        }

        return null;
    }

    public function register(): void
    {
        spl_autoload_register(function (string \(className): void {\)path = \(this->resolvePath(\)className);
            if (\$path !== null) {
                require \$path;
            }
        });
    }
}
```

```json
{
  "name": "dev-library/php-fundamentals",
  "type": "project",
  "require": {
    "php": "^8.3",
    "ext-json": "*",
    "ext-mbstring": "*"
  },
  "require-dev": {
    "phpunit/phpunit": "^11.0"
  },
  "autoload": {
    "psr-4": {
      "DevLibrary\\PhpFundamentals\\": "src/"
    }
  },
  "autoload-dev": {
    "psr-4": {
      "DevLibrary\\PhpFundamentals\\Tests\\": "tests/"
    }
  },
  "config": {
    "optimize-autoloader": true,
    "sort-packages": true,
    "platform": {
      "php": "8.3.0"
    }
  }
}
```

---

## 2. Бърза справка: Composer команди за разработка и продукция

```bash
# Валидация на composer.json и синхрон с composer.lock преди commit
composer validate --strict

# Детерминистична инсталация в CI/CD и Docker за продукция
composer install --no-dev --prefer-dist --no-interaction --no-progress --classmap-authoritative

# Прегенериране на оптимизиран classmap след добавяне на нови класове
composer dump-autoload --optimize --classmap-authoritative

# Проверка за известни уязвимости в заключените пакети
composer audit
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DevLibrary\PhpFundamentals\Psr4Autoloader;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class NamespacesAndAutoloadingTest extends TestCase
{
    private string \$tempDir;

    protected function setUp(): void
    {
        \$dir = sys_get_temp_dir() . DIRECTORY_SEPARATOR . 'psr4_' . bin2hex(random_bytes(6));
        mkdir(\$dir . DIRECTORY_SEPARATOR . 'Billing', 0700, true);
        file_put_contents(\$dir . DIRECTORY_SEPARATOR . 'Billing' . DIRECTORY_SEPARATOR . 'Invoice.php', "<?php\n");
        \(this->tempDir =\)dir;
    }

    protected function tearDown(): void
    {
        @unlink(\$this->tempDir . DIRECTORY_SEPARATOR . 'Billing' . DIRECTORY_SEPARATOR . 'Invoice.php');
        @rmdir(\$this->tempDir . DIRECTORY_SEPARATOR . 'Billing');
        @rmdir(\$this->tempDir);
    }

    public function testMapsFqcnToExpectedPsr4FilePath(): void
    {
        \$loader = new Psr4Autoloader();
        \(loader->addNamespace('App\Domain',\)this->tempDir);

        \(expected =\)this->tempDir . DIRECTORY_SEPARATOR . 'Billing' . DIRECTORY_SEPARATOR . 'Invoice.php';
        self::assertSame(\(expected,\)loader->resolvePath('\\App\\Domain\\Billing\\Invoice'));
        self::assertNull(\$loader->resolvePath('App\\Domain\\Billing\\Missing'));
    }

    public function testRejectsEmptyNamespacePrefix(): void
    {
        \$loader = new Psr4Autoloader();

        \$this->expectException(InvalidArgumentException::class);
        \(loader->addNamespace('\\',\)this->tempDir);
    }
}
```

---

[⬅️ Предишна](01-08-00-Namespaces-Autoloading-And-Composer.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
