[⬅️ Module 07: Testing, Static Analysis & Quality Gates](../Module-07/README.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-01-00. Structured Logging, Monolog & Correlation IDs: Концепции](08-01-00-Structured-Logging-Monolog-And-Correlation-Ids-Concepts.md)

---

# 08-00. Module 08 Overview: Observability, Caching & Performance Profiling

**Цел:** Изграждане на наблюдаема, бърза и предвидима продукционна среда за **PHP 8.3+** приложения чрез структурирани логове, корелация на заявки, **OpenTelemetry** метрики и traces, устойчиво **Redis** кеширане, **OPcache** тунинг и профилиране.

## 🧭 Карта на модула

| Код | Тема | Какъв оперативен проблем решава |
| :--- | :--- | :--- |
| **08-01** | **Structured Logging (Monolog + `X-Request-Id`)** | Бързо проследяване на конкретна заявка без изтичане на лични данни |
| **08-02** | **OpenTelemetry, RED метрики & Health Checks** | Ранно засичане на `5xx` и `p95` пикове и безопасен трафик рутинг |
| **08-03** | **Redis Cache Strategies & Stampede Protection** | Сваляне на товара от БД без срив при изтичане на горещи ключове |
| **08-04** | **OPcache, JIT & Production Tuning** | Елиминиране на излишни дискови проверки и повторна компилация |
| **08-05** | **Profiling with Xdebug & Blackfire** | Точно измерване на CPU, I/O и RAM преди оптимизация |
| **08-96..99** | **Справочен блок** | Оптимизации, cheat sheet, каталог на грешките, интервю въпроси и debugging |

## Поток на диагностика при продукционен инцидент

```text
Аларма по RED метрика (скок на 5xx или p95 > 800 ms на POST /api/orders)
   │
   ▼
Trace по traceparent (показва бавния span: SQL заявка или външен HTTP шлюз)
   │
   ▼
JSON логове по request_id / trace_id (конкретната грешка, код и контекст)
   │
   ▼
Профил (Blackfire / Excimer flamegraph) за потвърждение преди фикс
```

## Основни правила за експлоатация
1. **Един ред = един валиден JSON обект към `php://stdout`:** Контейнерната платформа събира, индексира и ротира логовете извън PHP процеса.
2. **Ниска кардиналност в метриките, висок контекст в логовете:** `route`, `method` и `status_class` влизат в метрики; `request_id`, `trace_id` и `order_id` — в логове и traces.
3. **Измервай преди и след всяка оптимизация:** Без базово измерване (wall time, SQL брой, пикова RAM) промените в кеша и OPcache са догадки.

---

[⬅️ Module 07: Testing, Static Analysis & Quality Gates](../Module-07/README.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-01-00. Structured Logging, Monolog & Correlation IDs: Концепции](08-01-00-Structured-Logging-Monolog-And-Correlation-Ids-Concepts.md)

© 2026 Dev-Library / 08-00. Module 08 Overview: Observability, Caching & Performance Profiling
