[⬅️ 07-96. PHP Testing, Static Analysis & Quality Gates Оптимизации: Кое е грешно, защо и как ...](07-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-98. PHP Testing, Static Analysis & Quality Gates Common Errors, Edge Cases & Fixes](07-98-Common-Errors-And-Fixes.md)

---

# 07-97. PHP Testing, Static Analysis & Quality Gates Category Cheat Sheet: Пълно обобщение по категории & Библиотеки

**Цел:** Бърза синтактична и архитектурна справка на едно място за **PHPUnit 11**, **PHPStan**, **Rector**, **Deptrac**, **PSR-20 Clock** и CI quality gates за **PHP 8.3+**.

## 🧭 Съдържание по категории
* [1. Категория 1: PHPUnit 11 атрибути и основни проверки](#1-категория-1-phpunit-11-атрибути-и-основни-проверки)
* [2. Категория 2: Параметризиран тест с `#[DataProvider]`](#2-категория-2-параметризиран-тест-с-dataprovider)
* [3. Категория 3: PHPStan конфигурация (`phpstan.neon`)](#3-категория-3-phpstan-конфигурация-phpstanneon)
* [4. Категория 4: Архитектурни граници с `deptrac.yaml`](#4-категория-4-архитектурни-граници-с-deptracyaml)
* [5. Категория 5: Важни инструменти и библиотеки](#5-категория-5-важни-инструменти-и-библиотеки)
* [6. Категория 6: Единна CI команда за проверка преди merge](#6-категория-6-единна-ci-команда-за-проверка-преди-merge)

---

## 1. КАТЕГОРИЯ 1: PHPUNIT 11 АТРИБУТИ И ОСНОВНИ ПРОВЕРКИ

| Атрибут / Метод | Синтаксис | Приложение |
| :--- | :--- | :--- |
| **`#[Test]`** | `#[Test] public function rejectsNegativeAmount(): void` | Маркира тестов метод без нужда от префикс `test` |
| **`#[DataProvider]`** | `#[DataProvider('invalidEmails')]` | Пуска един тест върху много входни случаи с именувани ключове |
| **`#[CoversClass]`** | `#[CoversClass(InvoiceCalculator::class)]` | Изрично посочва кой клас се покрива от теста |
| **`assertSame()`** | `$this->assertSame(1250, $totalCents)` | Стриктно сравнение (`===`) по стойност и тип |
| **`expectException()`** | `$this->expectException(\DomainException::class)` | Проверява очаквано изключение преди извикването |

---

## 2. КАТЕГОРИЯ 2: ПАРАМЕТРИЗИРАН ТЕСТ С `#[DATAPROVIDER]`

```php
<?php

declare(strict_types=1);

use PHPUnit\Framework\Attributes\DataProvider;
use PHPUnit\Framework\TestCase;

final class DiscountCalculatorTest extends TestCase
{
    /** @return iterable<string, array{int, int, int}> */
    public static function cases(): iterable
    {
        yield 'без отстъпка' =>;
        yield '10 процента' =>;
        yield 'пълна отстъпка' =>;
    }

    #[DataProvider('cases')]
    public function testAppliesPercentageDiscount(int \$priceCents, int percent, int expected): void
    {
        self::assertSame(\$expected, applyDiscount(priceCents, percent));
    }
}
```

---

## 3. КАТЕГОРИЯ 3: PHPSTAN КОНФИГУРАЦИЯ (`PHPSTAN.NEON`)

```neon
parameters:
    level: 8
    tmpDir: var/cache/phpstan
    checkMissingCallableSignature: true
    reportUnmatchedIgnoredErrors: true
    paths:
        - src
        - tests
```

---

## 4. КАТЕГОРИЯ 4: АРХИТЕКТУРНИ ГРАНИЦИ С `DEPTRAC.YAML`

```yaml
deptrac:
  paths:
    - ./src
  layers:
    - name: Domain
      collectors:
        - type: directory
          value: src/Domain/.*
    - name: Application
      collectors:
        - type: directory
          value: src/Application/.*
    - name: Infrastructure
      collectors:
        - type: directory
          value: src/Infrastructure/.*
  ruleset:
    Domain: []
    Application:
      - Domain
    Infrastructure:
      - Application
      - Domain
```

---

## 5. КАТЕГОРИЯ 5: ВАЖНИ ИНСТРУМЕНТИ И БИБЛИОТЕКИ

| Пакет | Инсталация | Основна команда | За какво се използва |
| :--- | :--- | :--- | :--- |
| **`phpunit/phpunit`** | `composer require --dev phpunit/phpunit` | `vendor/bin/phpunit` | Unit и интеграционни тестове |
| **`brianium/paratest`** | `composer require --dev brianium/paratest` | `vendor/bin/paratest` | Паралелно изпълнение на PHPUnit тестове |
| **`phpstan/phpstan`** | `composer require --dev phpstan/phpstan` | `vendor/bin/phpstan analyse` | Статичен анализ на типове и договори |
| **`rector/rector`** | `composer require --dev rector/rector` | `vendor/bin/rector process --dry-run` | Автоматичен рефакторинг и надграждане на PHP версии |
| **`qossmic/deptrac`** | `composer require --dev qossmic/deptrac` | `vendor/bin/deptrac analyse` | Проверка на архитектурните зависимости между слоеве |
| **`friendsofphp/php-cs-fixer`** | `composer require --dev friendsofphp/php-cs-fixer` | `vendor/bin/php-cs-fixer fix --dry-run --diff` | Единен стил на кода (PER-CS / PSR-12) |

---

## 6. КАТЕГОРИЯ 6: ЕДИННА CI КОМАНДА ЗА ПРОВЕРКА ПРЕДИ MERGE

```bash
vendor/bin/php-cs-fixer fix --dry-run --diff \
  && vendor/bin/phpstan analyse \
  && vendor/bin/deptrac analyse \
  && vendor/bin/phpunit
```

---

[⬅️ 07-96. PHP Testing, Static Analysis & Quality Gates Оптимизации: Кое е грешно, защо и как ...](07-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-98. PHP Testing, Static Analysis & Quality Gates Common Errors, Edge Cases & Fixes](07-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 07-97. PHP Testing, Static Analysis & Quality Gates Category Cheat Sheet: Пълно обобщение по категории & Библиотеки
