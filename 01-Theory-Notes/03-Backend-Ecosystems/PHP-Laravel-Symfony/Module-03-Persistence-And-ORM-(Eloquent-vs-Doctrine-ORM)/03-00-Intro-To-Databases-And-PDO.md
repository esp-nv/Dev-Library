[⬅️ Предишна](02-99-Interview-QA-Traps-And-Debugging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-01-00-PDO-Connections-DSN-And-Options.md)

---

# 🐘 03-00. Intro to Databases & PDO — Архитектурна Пътна Карта

**Резюме:** Как **PHP 8.3+** комуникира с релационни бази данни (**PostgreSQL**, **MySQL / MariaDB**, **SQLite**) през нативното разширение **PDO (PHP Data Objects)** — безопасни настройки по подразбиране, реални prepared statements на ниво сървър, транзакции, изолация и разделяне на SQL от домейн логиката чрез **Repository** и **Data Mapper**.

---

## 1. PDO спрямо `mysqli` и ORM слоевете (Doctrine / Eloquent)

| Слой / Инструмент | Поддържани СУБД | Ниво на абстракция | Кога е правилният избор |
| :--- | :--- | :--- | :--- |
| **PDO (`ext-pdo`)** | PostgreSQL, MySQL/MariaDB, SQLite, SQL Server, Oracle | Единен тънък API за връзки, prepared statements и транзакции | Основа под почти всяка PHP библиотека; директен контрол върху SQL и памет |
| **`ext-mysqli`** | Само MySQL / MariaDB | Драйвер-специфично API | Наследен код, обвързан единствено с MySQL функции |
| **Doctrine DBAL / ORM** | Множество СУБД | Query Builder + **Data Mapper** (чисти домейн обекти) | Богат домейн модел в Symfony или модулен монолит |
| **Laravel Eloquent** | Множество СУБД | Query Builder + **Active Record** (моделът знае за таблицата) | Бърза разработка на CRUD и стандартни уеб приложения в Laravel |

Важно уточнение: PDO уеднаквява **PHP интерфейса** за изпълнение на заявки и четене на редове, но **не превежда SQL диалекти**. Заявки с `RETURNING`, `ON CONFLICT` (PostgreSQL) или `ON DUPLICATE KEY UPDATE` (MySQL) остават специфични за избраната база данни.

---

## 2. Базови продукционни правила при работа с PDO

1. **Изключете емулацията на prepared statements (`PDO::ATTR_EMULATE_PREPARES => false`):** Когато емулацията е включена, PHP сглобява низа локално вместо да изпрати шаблона и параметрите отделно към СУБД, а числовите колони често се връщат като `string`.
2. **Хвърляйте изключения при всяка грешка (`PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION`):** От PHP 8.0 това е стойността по подразбиране, но изричното ѝ задаване в конфигурацията предпазва от тихо преглъщане на провалени заявки.
3. **Задайте `PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC`:** По подразбиране PDO ползва `PDO::FETCH_BOTH`, което дублира всяка колона в резултата (веднъж по име и веднъж по числов индекс) и удвоява разхода на памет.
4. **Не отваряйте връзка в конструктора на репозиторито, ако заявката може да не стигне до БД:** Заявки, обслужени от кеш, не бива да плащат за TCP/TLS handshake към PostgreSQL или MySQL.

---

## 3. Пътна карта на Module 03

| Номер | Тема | Файлове |
| :--- | :--- | :--- |
| **03-01** | PDO Connections, DSN, Attributes & Timeouts | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **03-02** | Prepared Statements, Parameter Binding & SQL Injection Defense | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **03-03** | Fetch Modes, Streaming Large Result Sets & Memory Control | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **03-04** | Transactions, Savepoints, Isolation Levels & Deadlock Retries | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **03-05** | Repository Pattern, Data Mapper & Hydration into Readonly DTOs | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **03-06** | N+1 Query Problem, Batch Loading & Keyset Pagination | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **03-07** | Schema Migrations, Constraints & Optimistic Locking | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **03-08** | Integration Testing with SQLite In-Memory & Transactional Rollback | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |

---

[⬅️ Предишна](02-99-Interview-QA-Traps-And-Debugging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-01-00-PDO-Connections-DSN-And-Options.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
