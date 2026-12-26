[⬅️ 07-04-00. Rector: Концепции за автоматизиран AST рефакторинг](07-04-00-Rector-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-05-00. Deptrac & CI Quality Gates: Концепции](07-05-00-Deptrac-And-CI-Quality-Gates-Concepts.md)

---

# 07-04-01. Rector Automated Refactoring CheatSheet

**Цел:** Готова конфигурация `rector.php` за PHP 8.3+, пример на автоматична трансформация и команди за безопасно прилагане по директории.

## 1. Конфигурация `rector.php`

```php
<?php

declare(strict_types=1);

use Rector\Config\RectorConfig;
use Rector\Php83\Rector\ClassConst\AddTypeToConstRector;

return RectorConfig::configure()
    ->withPaths([
        __DIR__ . '/src',
        __DIR__ . '/tests',
    ])
    ->withSkip([
        __DIR__ . '/src/Migrations',
        AddTypeToConstRector::class => [
            __DIR__ . '/src/Legacy',
        ],
    ])
    ->withPhpSets(php83: true)
    ->withPreparedSets(
        deadCode: true,
        codeQuality: true,
        typeDeclarations: true,
    );
```

## 2. Пример: преди и след Rector (`php83` + `typeDeclarations`)

```php
<?php

declare(strict_types=1);

// ПРЕДИ: ръчни свойства, липсващи типове на константи и върнат тип
final class RetryPolicyLegacy
{
    public const DEFAULT_MAX_ATTEMPTS = 3;

    private int \$maxAttempts;

    public function __construct(int \$maxAttempts)
    {
        this->maxAttempts = maxAttempts;
    }

    public function maxAttempts()
    {
        return \$this->maxAttempts;
    }
}

// СЛЕД Rector: типизирана константа, promoted property и явен return тип
final class RetryPolicyModern
{
    public const int DEFAULT_MAX_ATTEMPTS = 3;

    public function __construct(
        private readonly int \$maxAttempts,
    ) {}

    public function maxAttempts(): int
    {
        return \$this->maxAttempts;
    }
}
```

## 3. Команди за работа

```bash
# Преглед на diff без промяна на файлове (задължително за CI)
vendor/bin/rector process --dry-run

# Поетапно прилагане само върху една подпапка
vendor/bin/rector process src/Billing

# Пълно прилагане с незабавно подравняване на стила и проверка
vendor/bin/rector process && vendor/bin/php-cs-fixer fix && vendor/bin/phpstan analyse
```

---

[⬅️ 07-04-00. Rector: Концепции за автоматизиран AST рефакторинг](07-04-00-Rector-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-05-00. Deptrac & CI Quality Gates: Концепции](07-05-00-Deptrac-And-CI-Quality-Gates-Concepts.md)

© 2026 Dev-Library / 07-04-01. Rector Automated Refactoring CheatSheet
