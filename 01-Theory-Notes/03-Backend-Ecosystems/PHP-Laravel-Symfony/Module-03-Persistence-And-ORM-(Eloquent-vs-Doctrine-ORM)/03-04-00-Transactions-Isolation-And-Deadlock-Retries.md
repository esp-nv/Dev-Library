[⬅️ Предишна](03-03-01-Fetch-Modes-And-Streaming-Large-Results-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-01-Transactions-Isolation-And-Deadlock-Retries-CheatSheet.md)

---

# 🐘 03-04-00. Transactions, Isolation Levels, Savepoints & Deadlock Retries — Теория & Капани

**Резюме:** Как да управлявате сигурно транзакции в **PDO (`PHP 8.3+`)** чрез `beginTransaction()`, `commit()` и `rollBack()`, как да емулирате вложени транзакции със **`SAVEPOINT`**, кои нива на изолация предотвратяват race conditions и как да повтаряте автоматично транзакции при deadlock (`40P01`, `40001`, MySQL `1213`).

---

## 1. Нива на изолация и кога кое да изберете

| Ниво (`ISOLATION LEVEL`) | По подразбиране в | Предотвратени аномалии | Типичен компромис |
| :--- | :--- | :--- | :--- |
| **`READ COMMITTED`** | PostgreSQL | Dirty reads | Две четения в една транзакция могат да видят различни стойности |
| **`REPEATABLE READ`** | MySQL (InnoDB) | Dirty & non-repeatable reads (в PG и phantom reads) | Изисква retry при serialization конфликт в PostgreSQL (`40001`) |
| **`SERIALIZABLE`** | — | Всички (еквивалентно на серийно изпълнение) | Най-висока честота на конфликти; задължителен retry цикъл |

За финансови баланси и инвентар при `READ COMMITTED` заключвайте засегнатите редове във фиксиран ред (`ORDER BY id ASC FOR UPDATE`), за да избегнете взаимно блокиране (deadlock) между две конкурентни транзакции.

---

## 2. Преходни грешки, при които транзакцията се повтаря

```text
beginTransaction() ─► callback(\$pdo) ─► commit()
                           │
                    PDOException
                           ▼
             if (\$pdo->inTransaction()) rollBack()
                           │
         ┌─────────────────┴─────────────────┐
  40P01 / 40001 / 1213                  Друга грешка
  (и остават опити)                    (напр. 23505)
         ▼                                   ▼
  Кратък backoff + нов опит             Хвърля се веднага
```

* **PostgreSQL:** `40P01` (`deadlock_detected`) и `40001` (`serialization_failure`).
* **MySQL / MariaDB:** SQLSTATE `40001` (често с driver code `$e->errorInfo[1] === 1213` за deadlock или `1205` за lock wait timeout).
* **Важно правило:** Всяка логика вътре в retry блока трябва да е чиста спрямо базата данни — **не** изпращайте имейли, HTTP заявки или съобщения към брокер вътре в транзакцията (използвайте Transactional Outbox или ги изпълнете след успешен `commit()`).

---

## 3. Чести капани при транзакции в PDO

* **Втори `beginTransaction()` без `SAVEPOINT`:** PDO не поддържа истински вложени транзакции — второ извикване хвърля `PDOException: There is already an active transaction`. Проверявайте `$pdo->inTransaction()` и при нужда използвайте `SAVEPOINT sp_n`, `RELEASE SAVEPOINT sp_n` и `ROLLBACK TO SAVEPOINT sp_n`.
* **Имплицитен `COMMIT` при DDL в MySQL:** Изпълнението на `CREATE TABLE`, `ALTER TABLE` или `DROP TABLE` вътре в транзакция в MySQL автоматично я потвърждава (`COMMIT`) и прекъсва атомарността, след което последващ `rollBack()` хвърля грешка.
* **Хващане само на `\PDOException` вместо `\Throwable`:** Ако кодът вътре в транзакцията хвърли `\DomainException` или `\TypeError`, транзакцията остава отворена, освен ако не хващате `\Throwable`, проверите `$pdo->inTransaction()`, извикате `rollBack()` и прехвърлите изключението нагоре.

---

[⬅️ Предишна](03-03-01-Fetch-Modes-And-Streaming-Large-Results-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-01-Transactions-Isolation-And-Deadlock-Retries-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony

