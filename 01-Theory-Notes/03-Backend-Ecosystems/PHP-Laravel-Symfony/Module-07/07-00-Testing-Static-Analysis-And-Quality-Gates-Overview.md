[⬅️ Module 06: Async Workers, Queues & Production Reliability](../Module-06/README.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-01-00. PHPUnit 11 & Pest: Концепции и тестова стратегия](07-01-00-PHPUnit-11-And-Pest-Concepts.md)

---

# 07-00. Module 07 Overview: Testing, Static Analysis & Quality Gates

**Цел:** Изграждане на многослойна, бърза и детерминистична система за качество на **PHP 8.3+** проекти, която улавя логически грешки, типови несъответствия, SQL дефекти и архитектурни нарушения още преди merge.

## 🧭 Карта на модула

| Код | Тема | Какъв клас дефекти улавя |
| :--- | :--- | :--- |
| **07-01** | **PHPUnit 11 & Pest** | Бизнес инварианти, гранични стойности, изключения и договори |
| **07-02** | **Интеграционни тестове с реална БД** | SQL синтаксис, индекси, `UNIQUE` ограничения, транзакции и заключвания |
| **07-03** | **PHPStan & Psalm** | Невалидни типове, възможен `null`, грешни array shapes и generics |
| **07-04** | **Rector** | Остарял синтаксис, мъртъв код, липсващи типови декларации |
| **07-05** | **Deptrac & CI Quality Gates** | Забранени зависимости между слоеве и пропуснати локални проверки |
| **07-96..99** | **Справочен блок** | Оптимизации, cheat sheet, каталог на грешките, интервю въпроси и debugging |

## Ред на изпълнение в CI (Fail-Fast верига)

```text
git push / PR
   │
   ▼
[1] php-cs-fixer --dry-run --diff     (~1–2 s)   ──► Стил и форматиране (PER-CS)
   │
   ▼
[2] phpstan analyse / psalm           (~4–8 s)   ──► Типове, nullability, generics
   │
   ▼
[3] deptrac analyse                   (~2–4 s)   ──► Архитектурни граници между слоеве
   │
   ▼
[4] phpunit --testsuite=unit          (~1–5 s)   ──► Чиста домейн логика (без I/O)
   │
   ▼
[5] paratest --testsuite=integration  (~15–45 s) ──► Реална PostgreSQL / MySQL схема
```

## Принципи за поддържане на здрав test suite
1. **Еднаква входна точка локално и в CI:** Разработчикът пуска същите проверки чрез `composer check`, които блокират сливането на PR.
2. **Нулева толерантност към нестабилни (*flaky*) тестове:** Тест, който зависи от текущия час, мрежата или реда на изпълнение, се изолира с `ClockInterface`, fake адаптер и `--order-by=random`.
3. **Реални граници вместо крехки мокове:** Чистите изчисления се тестват без база данни, а repository и Outbox класовете — срещу реалния SQL двигател от продукция.

---

[⬅️ Module 06: Async Workers, Queues & Production Reliability](../Module-06/README.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-01-00. PHPUnit 11 & Pest: Концепции и тестова стратегия](07-01-00-PHPUnit-11-And-Pest-Concepts.md)

© 2026 Dev-Library / 07-00. Module 07 Overview: Testing, Static Analysis & Quality Gates
