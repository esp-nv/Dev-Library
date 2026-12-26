[⬅️ Module 06: Queues, Async Workers & Outbox](../Module-06/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ Module 08: Observability, Caching & Performance Profiling](../Module-08/README.md)

---

# 🐘 Module 07: Testing, Static Analysis & Quality Gates

**Цел:** Изграждане на надеждна пирамида от автоматизирани тестове, строг статичен анализ и автоматични проверки преди сливане (*quality gates*) за **PHP 8.3+** проекти.

## 🧭 Карта на файловете

| Код | Файл | Фокус |
| :--- | :--- | :--- |
| **07-00** | `07-00-Testing-Static-Analysis-And-Quality-Gates-Overview.md` | Обзор на модула и стратегия за тестване |
| **07-01** | `07-01-00` / `07-01-01` | Unit тестове с PHPUnit / Pest, data providers и тестови двойници |
| **07-02** | `07-02-00` / `07-02-01` | Интеграционни тестове с реална база данни и транзакционна изолация |
| **07-03** | `07-03-00` / `07-03-01` | Contract и HTTP API тестове на границите на услугата |
| **07-04** | `07-04-00` / `07-04-01` | Статичен анализ (PHPStan / Psalm), типови договори и архитектурни правила |
| **07-05** | `07-05-00` / `07-05-01` | CI pipeline, паралелно изпълнение и quality gates преди merge |
| **07-96** | `07-96-Performance-And-Optimizations.md` | Ускоряване на тестовия пакет и оптимизации с блок-схеми |
| **07-97** | `07-97-Category-Cheat-Sheet.md` | Обобщена справка по категории и инструменти |
| **07-98** | `07-98-Common-Errors-And-Fixes.md` | Каталог на честите грешки (flaky тестове, прекалено mock-ване) и решения |
| **07-99** | `07-99-Interview-QA-Traps-And-Debugging.md` | Интервю въпроси, скрити капани и команди за диагностика |

## Препоръчителен ред на четене
1. Започни с **`07-00`** за общата архитектура на тестовата пирамида.
2. Мини последователно през концепциите (`*-00`) и готовите шаблони (`*-01`) от `07-01` до `07-05`.
3. Ползвай **`07-96`–`07-99`** като ежедневна справка при преглед на код и подготовка за интервю.

---

[⬅️ Module 06: Queues, Async Workers & Outbox](../Module-06/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ Module 08: Observability, Caching & Performance Profiling](../Module-08/README.md)

© 2026 Dev-Library / Module 07: Testing, Static Analysis & Quality Gates
