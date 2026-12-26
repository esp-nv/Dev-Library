[⬅️ 08-01-01. Structured Logging, Monolog & Correlation IDs CheatSheet](08-01-01-Structured-Logging-Monolog-And-Correlation-Ids-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-02-01. OpenTelemetry, Metrics & Health Checks CheatSheet](08-02-01-OpenTelemetry-Metrics-And-Health-Checks-CheatSheet.md)

---

# 08-02-00. OpenTelemetry, RED метрики & Health Checks: Концепции

**Цел:** Стандартизирано измерване на натоварването, грешките и латентността (**RED**), разпространение на W3C `traceparent` контекст между услуги и безопасно разделяне на liveness и readiness проверките.

## 1. Трите сигнала на RED метода за всяка услуга

| Сигнал | Тип метрика | Позволени етикети (ниска кардиналност) | Какво показва |
| :--- | :--- | :--- | :--- |
| **Rate** | Counter | `method`, `route` | Брой заявки в секунда |
| **Errors** | Counter | `method`, `route`, `status_class` (`4xx`, `5xx`) | Дял на неуспешните заявки |
| **Duration** | Histogram | `method`, `route` | Разпределение (`p50`, `p95`, `p99`) в секунди или милисекунди |

## 2. W3C Trace Context (`traceparent`) през синхронни и асинхронни граници

```text
Входящ HTTP request:
   traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01
                 │  └──────────── trace_id ───────────┘ └──── span_id ───┘ └─ flags
                 └─ version
   │
   ├── PHP API създава child span за SQL заявка / изходящо HTTP извикване
   └── При запис в Outbox таблица пази traceparent в метаданните,
       за да може worker-ът да продължи същия trace асинхронно!
```

## 3. Liveness срещу Readiness (защо никога не са един и същ маршрут)
* **`/health/live`:** Отговаря на въпроса *„Жив ли е процесът, или е зациклил?“*. Не прави мрежови заявки към БД или Redis — иначе кратък пик в БД ще накара оркестратора да рестартира всички контейнери едновременно.
* **`/health/ready`:** Отговаря на въпроса *„Може ли тази инстанция да обслужва реален трафик?“*. Проверява БД и Redis с кратък timeout и връща `503 Service Unavailable`, за да бъде извадена временно от load balancer-а.

---

[⬅️ 08-01-01. Structured Logging, Monolog & Correlation IDs CheatSheet](08-01-01-Structured-Logging-Monolog-And-Correlation-Ids-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-02-01. OpenTelemetry, Metrics & Health Checks CheatSheet](08-02-01-OpenTelemetry-Metrics-And-Health-Checks-CheatSheet.md)

© 2026 Dev-Library / 08-02-00. OpenTelemetry, RED метрики & Health Checks: Концепции
