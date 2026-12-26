[⬅️ Предишна](03-04-01-Transactions-Isolation-And-Deadlock-Retries-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-05-01-Migrations-Schema-Evolution-And-Error-Mapping-CheatSheet.md)

---

# 🐘 03-05-00. Migrations, Zero-Downtime Schema Evolution & SQLSTATE Error Mapping — Теория & Капани

**Резюме:** Как да развивате релационната схема без прекъсване (**Expand → Migrate → Contract**), как да проследявате приложените миграции в собствена таблица `schema_migrations` и как да превеждате суровите `PDOException` / `SQLSTATE` кодове от **PostgreSQL**, **MySQL / MariaDB** и **SQLite** към чисти домейн изключения.

---

## 1. Еволюция на схема без прекъсване (`Expand → Migrate → Contract`)

При rolling deploy старите и новите инстанции на PHP приложението работят едновременно срещу една и съща база данни. Директно преименуване (`RENAME COLUMN`) или добавяне на `NOT NULL` колона без стойност по подразбиране чупи живите заявки:

```text
1. Expand:   Добавяне на новата колона (nullable) + индекс без дълго заключване
2. Migrate:  Двоен запис (стара + нова) ─► backfill на старите редове на партиди ─► четене от новата
3. Contract: Спиране на записа в старата колона ─► изтриване на старата колона в следващ release
```

* **Индекси върху големи таблици:** В PostgreSQL пускайте `CREATE INDEX CONCURRENTLY` **извън** транзакция (в противен случай PostgreSQL хвърля грешка `CREATE INDEX CONCURRENTLY cannot run inside a transaction block`). В MySQL InnoDB използвайте `ALGORITHM=INPLACE, LOCK=NONE`, когато операцията го позволява.
* **Дневник на миграциите:** Записвайте версията (напр. `2026_12_26_0001_create_users`) и SHA-256 checksum на SQL файла в `schema_migrations`, за да хванете веднага редактирана след прилагане миграция.

---

## 2. Превод на `SQLSTATE` и driver кодове към домейн грешки

Приложението не бива да връща сурово `\PDOException` (което издава имена на таблици, колони и ограничения) към HTTP слоя. Мапвайте кодовете на границата на repository класа:

| Домейн грешка | PostgreSQL (`SQLSTATE`) | MySQL / MariaDB (`SQLSTATE` / `errorInfo[1]`) | SQLite (`SQLSTATE` / `errorInfo[1]`) |
| :--- | :--- | :--- | :--- |
| **Нарушена уникалност (`UNIQUE`)** | `23505` | `23000` / `1062` | `23000` / `19` (`UNIQUE constraint failed`) |
| **Нарушен външен ключ (`FOREIGN KEY`)** | `23503` | `23000` / `1451` или `1452` | `23000` / `19` (`FOREIGN KEY constraint failed`) |
| **Липсваща задължителна стойност (`NOT NULL`)** | `23502` | `23000` / `1048` | `23000` / `19` (`NOT NULL constraint failed`) |
| **Нарушено `CHECK` ограничение** | `23514` | `HY000` / `3819` | `23000` / `19` (`CHECK constraint failed`) |

---

## 3. Чести капани при миграции и обработка на грешки

* **Проверка „SELECT дали съществува, после INSERT“ (TOCTOU race):** Между `SELECT` и `INSERT` втора конкурентна заявка може да вмъкне същия имейл. Разчитайте на `UNIQUE` ограничение в базата данни и хващайте грешката за уникалност чрез мапъра (или използвайте `INSERT ... ON CONFLICT DO NOTHING`).
* **Сравняване само на `$e->getCode()` при MySQL и SQLite:** И двете СУБД връщат общия `SQLSTATE` код `23000` за уникалност, външен ключ и `NOT NULL`. Разграничавайте ги по `$e->errorInfo[1]` (driver код) и при SQLite по съобщението в `$e->errorInfo[2]`.
* **Редактиране на вече пусната миграция:** Промяната на стар SQL файл оставя staging/production с различна схема от локалната среда. Всяка корекция се добавя като **нова** последователна миграция.

---

[⬅️ Предишна](03-04-01-Transactions-Isolation-And-Deadlock-Retries-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-05-01-Migrations-Schema-Evolution-And-Error-Mapping-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
