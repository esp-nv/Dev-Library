[⬅️ 03-96. PHP Persistence & ORM Оптимизации: Кое е грешно, защо и как ...](03-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md) | [➡️ 03-98. PHP Persistence & ORM Common Errors, Edge Cases & Fixes](03-98-Common-Errors-And-Fixes.md)

---

# 03-97. PHP Persistence & ORM Category Cheat Sheet: Пълно обобщение по категории & Библиотеки

**Цел:** Бърза синтактична и архитектурна справка на едно място за **PDO**, **транзакции**, **Eloquent** (`Active Record`), **Doctrine ORM** (`Data Mapper` + `UnitOfWork`) и основните пакети за работа с бази данни в **PHP 8.3+**.

## 🧭 Съдържание по категории
* [1. Категория 1: PDO конфигурация, fetch режими и bind типове](#1-категория-1-pdo-конфигурация-fetch-режими-и-bind-типове)
* [2. Категория 2: Prepared Statements и безопасни транзакции](#2-категория-2-prepared-statements-и-безопасни-транзакции)
* [3. Категория 3: Eloquent шаблони (Scopes, Eager Loading, `chunkById`)](#3-категория-3-eloquent-шаблони-scopes-eager-loading-chunkbyid)
* [4. Категория 4: Doctrine ORM атрибути, Repository и `UnitOfWork`](#4-категория-4-doctrine-orm-атрибути-repository-и-unitofwork)
* [5. Категория 5: Важни библиотеки и разширения](#5-категория-5-важни-библиотеки-и-разширения)
* [6. Категория 6: SQL / ORM шаблони за заключване и upsert](#6-категория-6-sql--orm-шаблони-за-заключване-и-upsert)

---

## 1. КАТЕГОРИЯ 1: PDO КОНФИГУРАЦИЯ, FETCH РЕЖИМИ И BIND ТИПОВЕ

| Елемент | Синтаксис и Характеристика | Приложение |
| :--- | :--- | :--- |
| **`PDO::ATTR_ERRMODE`** | `PDO::ERRMODE_EXCEPTION` | Хвърля `PDOException` при всяка SQL грешка вместо тихо `false` |
| **`PDO::ATTR_DEFAULT_FETCH_MODE`** | `PDO::FETCH_ASSOC` | Връща чисти асоциативни масиви без дублирани числови ключове |
| **`PDO::ATTR_EMULATE_PREPARES`** | `false` | Истински server-side prepared statements в драйвера |
| **`PDO::PARAM_INT` / `STR` / `BOOL` / `NULL`** | `$stmt->bindValue(':limit', 50, PDO::PARAM_INT)` | Строго типизиране за `LIMIT`/`OFFSET` и nullable колони |
| **`fetchColumn()`** | `(int) $stmt->fetchColumn()` | Бързо четене на скалар (`COUNT(*)`, `EXISTS`) |

---

## 2. КАТЕГОРИЯ 2: PREPARED STATEMENTS И БЕЗОПАСНИ ТРАНЗАКЦИИ

```php
<?php

declare(strict_types=1);

function transferCents(\PDO pdo, int fromId, int toId, int amountCents): void
{
    \$pdo->beginTransaction();
    try {
        \$debit = \(pdo->prepare( 'UPDATE accounts SET balance_cents = balance_cents - :amount WHERE id = :id AND balance_cents >= :amount' );\)debit->execute([':amount' => amountCents, ':id' => fromId]);
        if (\$debit->rowCount() !== 1) {
            throw new \DomainException('Недостатъчна наличност.');
        }

        credit = pdo->prepare(
            'UPDATE accounts SET balance_cents = balance_cents + :amount WHERE id = :id'
        );
        \(credit->execute([':amount' =>\)amountCents, ':id' => \(toId]);\)pdo->commit();
    } catch (\Throwable \$e) {
        if (\(pdo->inTransaction()) {\)pdo->rollBack();
        }
        throw \$e;
    }
}
```

---

## 3. КАТЕГОРИЯ 3: ELOQUENT ШАБЛОНИ (SCOPES, EAGER LOADING, `CHUNKBYID`)

```php
<?php

declare(strict_types=1);

// Eager loading с ограничени колони
\$orders = Order::query()
    ->select(['id', 'customer_id', 'status', 'total_cents'])
    ->with(['customer:id,name', 'items:id,order_id,sku,qty'])
    ->where('status', 'paid')
    ->latest('id')
    ->cursorPaginate(25);

// Безопасно обхождане на голяма таблица по первичен ключ
Order::query()
    ->where('status', 'pending')
    ->chunkById(200, function (\$chunk): void {
        foreach (chunk as order) {
            // обработка на партидата
        }
    });
```

---

## 4. КАТЕГОРИЯ 4: DOCTRINE ORM АТРИБУТИ, REPOSITORY И `UNITOFWORK`

```php
<?php

declare(strict_types=1);

use Doctrine\ORM\Mapping as ORM;

#[ORM\Entity]
#[ORM\Table(name: 'invoices')]
final class Invoice
{
    #[ORM\Id]
    #[ORM\GeneratedValue]
    #[ORM\Column]
    private ?int \$id = null;

    #[ORM\Version]
    #[ORM\Column(type: 'integer')]
    private int \$version = 1;

    public function __construct(
        #[ORM\Column(length: 32, unique: true)]
        private string \$number,
        #[ORM\Column]
        private int \$totalCents,
    ) {}
}
```

---

## 5. КАТЕГОРИЯ 5: ВАЖНИ БИБЛИОТЕКИ И РАЗШИРЕНИЯ

| Библиотека / Разширение | Инсталация | Импорт и Извикване | За какво се използва |
| :--- | :--- | :--- | :--- |
| **`ext-pdo`** | Вградено в PHP | `new \PDO($dsn, $user, $pass, $opts)` | Унифициран нисконивов достъп до релационни СУБД |
| **`doctrine/dbal`** | `composer require doctrine/dbal` | `$conn->fetchAllAssociative($sql, $params)` | Тънък SQL слой, типове, миграции и schema инспекция |
| **`doctrine/orm`** | `composer require doctrine/orm` | `$em->persist($entity); $em->flush();` | `Data Mapper` ORM с `UnitOfWork`, DQL и оптимистично заключване |
| **`doctrine/migrations`** | `composer require doctrine/migrations` | `bin/console doctrine:migrations:migrate` | Версионирани промени по схемата на базата данни |
| **`illuminate/database`** | `composer require illuminate/database` | `Order::with('items')->get()` | Eloquent `Active Record` ORM и Query Builder |
| **`ramsey/uuid`** | `composer require ramsey/uuid` | `Uuid::uuid7()->toString()` | Времево подредени UUIDv7 идентификатори за по-добри индекси |
| **`phpunit/phpunit`** | `composer require --dev phpunit/phpunit` | `vendor/bin/phpunit tests/PhpDatabase` | Изолирани unit и интеграционни тестове (напр. със SQLite `:memory:`) |

---

## 6. КАТЕГОРИЯ 6: SQL / ORM ШАБЛОНИ ЗА ЗАКЛЮЧВАНЕ И UPSERT

```sql
-- Песимистично заключване на конкретен ред вътре в транзакция
SELECT id, balance_cents
FROM accounts
WHERE id = :id
FOR UPDATE;

-- Идемпотентен UPSERT в PostgreSQL
INSERT INTO daily_metrics (day_utc, orders_count)
VALUES (:day, 1)
ON CONFLICT (day_utc)
DO UPDATE SET orders_count = daily_metrics.orders_count + 1;
```

---

[⬅️ 03-96. PHP Persistence & ORM Оптимизации: Кое е грешно, защо и как ...](03-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md) | [➡️ 03-98. PHP Persistence & ORM Common Errors, Edge Cases & Fixes](03-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 03-97. PHP Persistence & ORM Category Cheat Sheet: Пълно обобщение по категории & Библиотеки
