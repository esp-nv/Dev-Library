[⬅️ Module 07: Testing, Static Analysis & Quality Gates](../Module-07/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ Module 09: Security Hardening, Auth & Deployment](../Module-09/README.md)

---

# 🐘 Module 08: Observability, Caching & Performance Profiling

**Цел:** Изграждане на наблюдаема, бърза и предвидима продукционна среда за **PHP 8.3+** приложения чрез структурирани JSON логове, корелация на заявки, **OpenTelemetry** метрики и traces, устойчиво **Redis** кеширане, **OPcache** тунинг и профилиране.

## 🧭 Карта на файловете

| Код | Файл | Фокус |
| :--- | :--- | :--- |
| **08-00** | [08-00. Module 08 Overview](08-00-Observability-Caching-And-Performance-Profiling-Overview.md) | Обзор на модула и поток на диагностика при инцидент |
| **08-01** | [08-01-00 Концепции](08-01-00-Structured-Logging-Monolog-And-Correlation-Ids-Concepts.md) · [08-01-01 CheatSheet](08-01-01-Structured-Logging-Monolog-And-Correlation-Ids-CheatSheet.md) | Monolog 3 JSON логове, `X-Request-Id` и рекурсивно маскиране |
| **08-02** | [08-02-00 Концепции](08-02-00-OpenTelemetry-Metrics-And-Health-Checks-Concepts.md) · [08-02-01 CheatSheet](08-02-01-OpenTelemetry-Metrics-And-Health-Checks-CheatSheet.md) | OpenTelemetry, RED метрики, `traceparent`, `/health/live` и `/health/ready` |
| **08-03** | [08-03-00 Концепции](08-03-00-Redis-Cache-Strategies-And-Stampede-Protection-Concepts.md) · [08-03-01 CheatSheet](08-03-01-Redis-Cache-Strategies-And-Stampede-Protection-CheatSheet.md) | Redis cache-aside, single-flight NX lock, TTL jitter и версионирани ключове |
| **08-04** | [08-04-00 Концепции](08-04-00-OPcache-JIT-And-Production-Tuning-Concepts.md) · [08-04-01 CheatSheet](08-04-01-OPcache-JIT-And-Production-Tuning-CheatSheet.md) | OPcache, `preload.php`, JIT критерии и `99-prod.ini` |
| **08-05** | [08-05-00 Концепции](08-05-00-Profiling-With-Xdebug-And-Blackfire-Concepts.md) · [08-05-01 CheatSheet](08-05-01-Profiling-With-Xdebug-And-Blackfire-CheatSheet.md) | Wall time срещу CPU time, Xdebug trigger, Blackfire и Excimer |
| **08-96** | [08-96. Performance & Optimizations](08-96-Performance-And-Optimizations.md) | Single-flight lock, `mGet`, `validate_timestamps=0` и trace sampling |
| **08-97** | [08-97. Category Cheat Sheet](08-97-Category-Cheat-Sheet.md) | Обобщение по категории, кеш стратегии и ключови пакети |
| **08-98** | [08-98. Common Errors & Fixes](08-98-Common-Errors-And-Fixes.md) | Кардиналност на метрики, теч на тайни, `KEYS *` и грешен liveness check |
| **08-99** | [08-99. Interview Q&A & Debugging](08-99-Interview-QA-Traps-And-Debugging.md) | Senior въпроси, скрити капани и `redis-cli` / `opcache` команди |

## Препоръчителен ред на четене
1. Започни с [08-00](08-00-Observability-Caching-And-Performance-Profiling-Overview.md) за връзката между метрики, traces, логове и профили.
2. Изгради телеметрията (`08-01` и `08-02`), преди да оптимизираш кеша (`08-03`) и средата (`08-04`, `08-05`).
3. Дръж [08-97](08-97-Category-Cheat-Sheet.md) и [08-98](08-98-Common-Errors-And-Fixes.md) под ръка при настройка на нова услуга.

---

[⬅️ Module 07: Testing, Static Analysis & Quality Gates](../Module-07/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ Module 09: Security Hardening, Auth & Deployment](../Module-09/README.md)

© 2026 Dev-Library / Module 08: Observability, Caching & Performance Profiling
