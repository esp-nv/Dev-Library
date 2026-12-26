[⬅️ 03-97. PHP Persistence & ORM Category Cheat Sheet: Пълно обобщение ...](03-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md) | [➡️ 03-99. PHP Persistence & ORM Interview Q&A, Скрити Капани & Debugging](03-99-Interview-QA-Traps-And-Debugging.md)

---

# 03-98. PHP Persistence & ORM Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Практически наръчник за диагностициране и фиксиране на най-честите грешки при **PDO**, **SQL транзакции**, **Eloquent** и **Doctrine ORM**, гранични случаи (**Edge Cases** при парични суми, `NULL` сравнения, `ORDER BY` allowlist и затворен `EntityManager`) и йерархията на `Throwable` / `Exception`.

## 🧭 Съдържание на темата
* [1. Грешки при параметри и динамичен SQL (`HY093` / SQL injection в `ORDER BY`)](#1-грешки-при-параметри-и-динамичен-sql-hy093--sql-injection-в-order-by)
* [2. Грешки при транзакции и ORM състояние (`23000`/`23505`, затворен `EntityManager`)](#2-грешки-при-транзакции-и-orm-състояние-2300023505-затворен-entitymanager)
* [3. Гранични случаи (Edge Cases): Парични суми, `NULL`, часови зони и празно `IN ()`](#3-гранични-случаи-edge-cases-парични-суми-null-часови-зони-и-празно-in-)
* [4. Йерархия на изключенията (`Throwable` vs `Exception`) и Exception Chaining (`previous`)](#4-йерархия-на-изключенията-throwable-vs-exception-и-exception-chaining-previous)
* [5. Подробна справка: Кога възниква всяка грешка и в коя фаза?](#5-подробна-справка-кога-възниква-всяка-грешка-и-в-коя-фаза)

---

## 1. ГРЕШКИ ПРИ ПАРАМЕТРИ И ДИНАМИЧЕН SQL (`HY093` / SQL INJECTION В `ORDER BY`)

### 1.1 `SQLSTATE[HY093]: Invalid parameter number`
*   **Причина:** При `ATTR_EMULATE_PREPARES => false` едно и също именовано поле (напр. `:term`) не може да се използва два пъти в една заявка.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО: Повторно ползване на :term при истински prepared statements
// stmt = pdo->prepare('SELECT id FROM users WHERE email LIKE :term OR name LIKE :term');
// \$stmt->execute([':term' => '%ana%']);

// ✅ ПРАВИЛНО: Отделни имена на параметрите
\$stmt = \(pdo->prepare('SELECT id FROM users WHERE email LIKE :email OR name LIKE :name');\)stmt->execute([':email' => '%ana%', ':name' => '%ana%']);
```

### 1.2 Динамично сортиране в `ORDER BY`
*   **Причина:** SQL параметрите (`?` / `:col`) работят само за стойности, не и за имена на колони или посока (`ASC`/`DESC`).
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО: Директна интерполация на потребителски вход
// \$sql = "SELECT id FROM orders ORDER BY {sortColumn direction}";

// ✅ ПРАВИЛНО: Строг allowlist чрез match
\$column = match (\(sortColumn) { 'created_at' => 'created_at', 'total_cents' => 'total_cents', default => 'id', };\)dir = strtoupper(\(direction) === 'ASC' ? 'ASC' : 'DESC';\)sql = "SELECT id FROM orders ORDER BY {column dir}";
```

---

## 2. ГРЕШКИ ПРИ ТРАНЗАКЦИИ И ORM СЪСТОЯНИЕ (`23000`/`23505`, ЗАТВОРЕН `ENTITYMANAGER`)

### `The EntityManager is closed.`
*   **Причина:** След изключение по време на `flush()` Doctrine умишлено затваря `EntityManager`, защото състоянието в паметта може да е несъгласувано с базата.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО: Продължаване със същия затворен EntityManager в worker цикъл
// catch (\Throwable e) em->flush(); }

// ✅ ПРАВИЛНО: Нулиране на EntityManager чрез ManagerRegistry преди следващото съобщение
if (!\(em->isOpen()) {\)managerRegistry->resetManager();
}
```

---

## 3. ГРАНИЧНИ СЛУЧАИ (EDGE CASES): ПАРИЧНИ СУМИ, `NULL`, ЧАСОВИ ЗОНИ И ПРАЗНО `IN ()`

| Граничен случай (Edge Case) | Какво се чупи в Runtime | Как се фиксира правилно |
| :--- | :--- | :--- |
| **Финансови сметки с `float` (`0.1 + 0.2`)** | Двоична грешка в закръглянето (IEEE 754) | Съхранявай сумите като цели стотинки (`BIGINT`) или `DECIMAL` + `ext-bcmath` |
| **Сравнение `WHERE deleted_at = NULL`** | В SQL `NULL = NULL` е `UNKNOWN` и не връща нищо | Използвай `IS NULL` / `IS NOT NULL` |
| **Празен списък за `WHERE id IN (...)`** | Невалиден SQL синтаксис `IN ()` | Върни `[]` веднага чрез guard clause `if ($ids === []) { return []; }` |
| **Локално време вместо `UTC` при смяна на DST** | Повтарящ се или липсващ час в хронологията | Записвай и сравнявай timestamps само в `UTC` (`DateTimeImmutable('now', new DateTimeZone('UTC'))`) |
| **Проверка „има ли запис“ преди `INSERT`** | Race condition между две паралелни заявки | Сложи `UNIQUE` индекс в БД и обработи `SQLSTATE 23000` / `23505` |

---

## 4. ЙЕРАРХИЯ НА ИЗКЛЮЧЕНИЯТА (`THROWABLE` VS `EXCEPTION`) И EXCEPTION CHAINING (`PREVIOUS`)

*   **`Throwable` (корен на йерархията в PHP 7/8):** Разделя се на `Error` (`TypeError`, `ValueError`, `DivisionByZeroError`) и `Exception` (`RuntimeException`, `LogicException`, `PDOException`).
*   **Запазване на оригиналната причина (`$previous`):** Винаги подавай хванатото `PDOException` като трети аргумент, за да не се губи `SQLSTATE` и stack trace-ът в логовете.

```php
<?php

declare(strict_types=1);

final class DuplicateOrderNumberException extends \RuntimeException {}

try {
    \(stmt->execute([':number' =>\)orderNumber]);
} catch (\PDOException \$e) {
    if (in_array(\$e->getCode(), ['23000', '23505'], true)) {
        throw new DuplicateOrderNumberException(
            sprintf('Поръчка %s вече съществува.', \(orderNumber), 0,\)e,
        );
    }
    throw \$e;
}
```

---

## 5. ПОДРОБНА СПРАВКА: КОГА ВЪЗНИКВА ВСЯКА ГРЕШКА И В КОЯ ФАЗА?

| Клас / Код на грешка | Фаза на възникване | При какво възниква (Точна причина) | Пример и как се предотвратява |
| :--- | :--- | :--- | :--- |
| **`ParseError`** | **Компилация на скрипта** | Синтактична грешка в PHP файл | Пускай `php -l` в CI |
| **`PDOException` (`HY093`)** | **Runtime (`execute()`)** | Разминаване в броя или имената на параметрите | Използвай уникални имена за всяко срещане |
| **`PDOException` (`23000` / `23505`)** | **Runtime (`execute()` / `flush()`)** | Нарушен `UNIQUE` или `FOREIGN KEY` constraint | Превеждай към домейн изключение чрез `$previous` |
| **`PDOException` (`40001`)** | **Runtime (конкурентна транзакция)** | Deadlock или serialization failure | Сортирай ID-тата преди `FOR UPDATE` и повтори транзакцията |
| **`OptimisticLockException`** | **Runtime (Doctrine `flush()`)** | Друг процес е сменил `#[ORM\Version]` реда | Презареди записа или върни HTTP `409 Conflict` |
| **`TypeError`** | **Runtime (`strict_types=1`)** | Подаден грешен тип (напр. `string` вместо `int`) | Каствай изрично данните от `PDO::FETCH_ASSOC` |

---

[⬅️ 03-97. PHP Persistence & ORM Category Cheat Sheet: Пълно обобщение ...](03-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md) | [➡️ 03-99. PHP Persistence & ORM Interview Q&A, Скрити Капани & Debugging](03-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 03-98. PHP Persistence & ORM Common Errors, Edge Cases & Fixes (Каталог на грешките)
