[⬅️ 07-03-00. PHPStan & Psalm: Концепции за строг статичен анализ](07-03-00-PHPStan-And-Psalm-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-04-00. Rector: Концепции за автоматизиран AST рефакторинг](07-04-00-Rector-Concepts.md)

---

# 07-03-01. PHPStan & Psalm Strict Types CheatSheet

**Цел:** Готови типови анотации (`@template`, `@phpstan-assert`, array shapes), конфигурация на `phpstan.neon` и команди за ежедневна работа и отстраняване на типови грешки.

## 1. Generics, array shapes и `@phpstan-assert` на границата на входа

```php
<?php

declare(strict_types=1);

/**
 * @template T of object
 */
final readonly class PagedSlice
{
    /**
     * @param list<T> \$items
     * @param non-empty-string|null \$nextCursor
     */
    public function __construct(
        public array \$items,
        public ?string \$nextCursor,
    ) {}
}

/**
 * @phpstan-type OrderRow array{
 *     id: positive-int,
 *     email: non-empty-string,
 *     total_cents: non-negative-int
 * }
 */
final class OrderRowHydrator
{
    /**
     * @param array<string, mixed> \$raw
     * @return OrderRow
     */
    public function hydrate(array \$raw): array
    {
        if (!isset(\$raw['id']) || !is_int(\(raw['id']) \vert{}\vert{}\)raw['id'] <= 0) {
            throw new \InvalidArgumentException('Полето id трябва да е положително цяло число.');
        }

        if (!isset(\$raw['email']) || !is_string(\(raw['email']) \vert{}\vert{}\)raw['email'] === '') {
            throw new \InvalidArgumentException('Полето email трябва да е непразен низ.');
        }

        if (!isset(\$raw['total_cents']) || !is_int(\(raw['total_cents']) \vert{}\vert{}\)raw['total_cents'] < 0) {
            throw new \InvalidArgumentException('Полето total_cents не може да е отрицателно.');
        }

        return [
            'id' => \$raw['id'],
            'email' => \$raw['email'],
            'total_cents' => \$raw['total_cents'],
        ];
    }
}
```

## 2. Продукционна конфигурация `phpstan.neon`

```neon
parameters:
    level: 8
    tmpDir: var/cache/phpstan
    checkMissingCallableSignature: true
    reportUnmatchedIgnoredErrors: true
    treatPhpDocTypesAsCertain: false
    paths:
        - src
        - tests
```

## 3. Най-полезни команди

```bash
# Стандартен анализ с кеш и достатъчно памет
vendor/bin/phpstan analyse --memory-limit=512M

# Генериране на baseline при първоначално въвеждане в стар проект
vendor/bin/phpstan analyse --generate-baseline=phpstan-baseline.neon

# Проверка с Psalm (включително taint analysis за сигурност)
vendor/bin/psalm --taint-analysis
```

---

[⬅️ 07-03-00. PHPStan & Psalm: Концепции за строг статичен анализ](07-03-00-PHPStan-And-Psalm-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-04-00. Rector: Концепции за автоматизиран AST рефакторинг](07-04-00-Rector-Concepts.md)

© 2026 Dev-Library / 07-03-01. PHPStan & Psalm Strict Types CheatSheet
