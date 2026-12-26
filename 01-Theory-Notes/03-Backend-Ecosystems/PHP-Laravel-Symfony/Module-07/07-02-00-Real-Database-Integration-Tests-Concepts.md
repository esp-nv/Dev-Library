[⬅️ 07-01-01. PHPUnit 11 & Pest Testing Strategy CheatSheet](07-01-01-PHPUnit-11-And-Pest-Testing-Strategy-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-02-01. Real Database Integration Tests CheatSheet](07-02-01-Real-Database-Integration-Tests-CheatSheet.md)

---

# 07-02-00. Интеграционни тестове с реална БД: Концепции

**Цел:** Гарантиране, че SQL заявките, миграциите, уникалните ограничения, заключванията и Outbox таблиците се държат в тестовете по същия начин, както в продукция.

## 1. Защо SQLite `:memory:` подвежда при продукционни заявки

| Възможност | SQLite `:memory:` | PostgreSQL / MySQL (продукция) |
| :--- | :--- | :--- |
| **`FOR UPDATE SKIP LOCKED`** | Не се поддържа | Критично за паралелни worker-и и Outbox |
| **`JSONB` и GIN индекси** | Различен синтаксис и типове | Строго бинарно съхранение и индексиране |
| **Типове (`TIMESTAMPTZ`, `NUMERIC`, `UUID`)** | Динамично типизиране (type affinity) | Строга проверка при `INSERT` и `UPDATE` |
| **Грешки при `UNIQUE` / `FOREIGN KEY`** | Различни кодове и съобщения | Реални `SQLSTATE` кодове (`23505`, `23000`) |

## 2. Две стратегии за изолация на данните между тестовете

```text
Стратегия A — Транзакционен Rollback (най-бърза, за 90% от repository тестовете):
   bootstrap: пуска миграциите 1 път
   setUp():   BEGIN
   test():    INSERT / SELECT / UPDATE през същата PDO връзка
   tearDown(): ROLLBACK  (~1–2 ms)

Стратегия B — Truncate (задължителна при 2 паралелни връзки, Outbox relay и DDL):
   setUp():   TRUNCATE TABLE outbox_messages, orders RESTART IDENTITY CASCADE
   test():    Връзка 1 записва и COMMIT-ва; Връзка 2 вижда реалния COMMIT и тества SKIP LOCKED
```

## 3. Изолация при паралелен run (`TEST_TOKEN`)
* Всеки паралелен процес на `paratest` получава собствен `TEST_TOKEN` (`1`, `2`, `3`, `4`).
* Фабриката за тестова връзка избира база `app_test_{TEST_TOKEN}`, създадена и мигрирана еднократно преди тестовете, така че паралелните worker-и никога не си заключват или изтриват редовете взаимно.

---

[⬅️ 07-01-01. PHPUnit 11 & Pest Testing Strategy CheatSheet](07-01-01-PHPUnit-11-And-Pest-Testing-Strategy-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-02-01. Real Database Integration Tests CheatSheet](07-02-01-Real-Database-Integration-Tests-CheatSheet.md)

© 2026 Dev-Library / 07-02-00. Интеграционни тестове с реална БД: Концепции
