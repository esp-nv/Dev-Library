[⬅️ Предишна](../02-OOP-And-Type-System/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../04-HTTP-APIs-And-Validation/04-00-Intro-To-HTTP-APIs-And-Validation.md)

---

# 🐘 Module 03 — Databases & PDO (`PHP 8.3+`)

**Резюме:** Пълен практически справочник за работа с релационни бази данни (**PostgreSQL**, **MySQL / MariaDB** и **SQLite**) през **PDO** — от сигурна DSN конфигурация и prepared statements до поточно четене с `Generator`, транзакции със savepoints и идемпотентни миграции.

---

## Съдържание

| Тема | Теория & Капани (`-00`) | Syntax & Cheat Sheet (`-01`) |
| :--- | :--- | :--- |
| **03-00. Въведение** | [03-00-Intro-To-Databases-And-PDO.md](03-00-Intro-To-Databases-And-PDO.md) | — |
| **03-01. Connections, DSN & Timeouts** | [03-01-00-PDO-Connections-DSN-And-Options.md](03-01-00-PDO-Connections-DSN-And-Options.md) | [03-01-01-PDO-Connections-DSN-And-Options-CheatSheet.md](03-01-01-PDO-Connections-DSN-And-Options-CheatSheet.md) |
| **03-02. Prepared Statements & SQLi Defense** | [03-02-00-Prepared-Statements-And-SQL-Injection-Defense.md](03-02-00-Prepared-Statements-And-SQL-Injection-Defense.md) | [03-02-01-Prepared-Statements-And-SQL-Injection-Defense-CheatSheet.md](03-02-01-Prepared-Statements-And-SQL-Injection-Defense-CheatSheet.md) |
| **03-03. Fetch Modes & Streaming** | [03-03-00-Fetch-Modes-And-Streaming-Large-Results.md](03-03-00-Fetch-Modes-And-Streaming-Large-Results.md) | [03-03-01-Fetch-Modes-And-Streaming-Large-Results-CheatSheet.md](03-03-01-Fetch-Modes-And-Streaming-Large-Results-CheatSheet.md) |
| **03-04. Transactions & Deadlock Retries** | [03-04-00-Transactions-Isolation-And-Deadlock-Retries.md](03-04-00-Transactions-Isolation-And-Deadlock-Retries.md) | [03-04-01-Transactions-Isolation-And-Deadlock-Retries-CheatSheet.md](03-04-01-Transactions-Isolation-And-Deadlock-Retries-CheatSheet.md) |
| **03-05. Migrations & SQLSTATE Mapping** | [03-05-00-Migrations-Schema-Evolution-And-Error-Mapping.md](03-05-00-Migrations-Schema-Evolution-And-Error-Mapping.md) | [03-05-01-Migrations-Schema-Evolution-And-Error-Mapping-CheatSheet.md](03-05-01-Migrations-Schema-Evolution-And-Error-Mapping-CheatSheet.md) |



| **03-96** | [PHP Persistence & ORM Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)](03-96-Performance-And-Optimizations.md) | N+1 срещу eager loading, `yield` потоци, keyset пагинация и batch `flush()`/`clear()` |
| **03-97** | [PHP Persistence & ORM Category Cheat Sheet: Пълно обобщение по категории & Библиотеки](03-97-Category-Cheat-Sheet.md) | PDO настройки, транзакции, Eloquent, Doctrine атрибути, заключване и upsert |
| **03-98** | [PHP Persistence & ORM Common Errors, Edge Cases & Fixes (Каталог на грешките)](03-98-Common-Errors-And-Fixes.md) | `HY093`, `ORDER BY` allowlist, затворен `EntityManager`, `Throwable` и chaining |
| **03-99** | [PHP Persistence & ORM Interview Q&A, Скрити Капани & Debugging Techniques](03-99-Interview-QA-Traps-And-Debugging.md) | Top 6 Senior въпроса, DDL auto-commit, detached entities и `EXPLAIN ANALYZE` |

---

## Бърза проверка на примерите

```bash
vendor/bin/phpunit tests/PhpDatabase
```

Всички тестове в модула работят изолирано върху `sqlite::memory:` с включени `PRAGMA foreign_keys = ON` и `PDO::ATTR_EMULATE_PREPARES => false`.

---

[⬅️ Предишна](../02-OOP-And-Type-System/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../04-HTTP-APIs-And-Validation/04-00-Intro-To-HTTP-APIs-And-Validation.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
