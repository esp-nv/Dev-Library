[⬅️ Предишна](09-04-Consensus-And-Distributed-Coordination-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-01-Observability-And-Distributed-Tracing-Python.md)

---

# 🔭 10-00. Observability & Distributed Tracing — Теория и Архитектурни Шаблони

**Резюме:** Пълно архитектурно ръководство за наблюдаемост (Observability) и диагностика на разпределени системи в продукция. Покрива разликата между традиционния **Monitoring** и **Observability**, **трите стълба на телеметрията (Logs, Metrics, Traces)** + **Continuous Profiling**, **W3C Trace Context (`traceparent` / `tracestate`)**, жизнения цикъл на **Traces & Spans**, стратегии за **Sampling (Head-Based vs. Tail-Based)**, методологии за мониторинг (**RED**, **USE**, **Four Golden Signals**), **SLI / SLO / Error Budgets** и архитектурата на **OpenTelemetry (OTel Collector)**.

---

## 1. Monitoring срещу Observability

* **Monitoring (Мониторинг):** Отговаря на въпроса *„Работи ли системата и нарушен ли е известен праг?“* (Known Unknowns — напр. CPU > 85%, Disk Full, HTTP 500 > 1%).
* **Observability (Наблюдаемост):** Свойство на системата, което позволява да разберем **вътрешното ѝ състояние само от външните ѝ изходи (телеметрия)** и да диагностицираме напълно нови, неочаквани проблеми (**Unknown Unknowns** — напр. *„Защо плащанията се бавят само за клиенти от регион EU-West с версия на приложението 4.2, когато кешът се презарежда?“*).

---

## 2. Трите Стълба на Телеметрията + Continuous Profiling

За да имаме пълна картина в разпределена микросървисна архитектура, комбинираме четири типа сигнали, свързани чрез общ контекст (`TraceId` и `Resource Attributes`):

| Сигнал | Какво представлява | Силни страни | Ограничения / Рискове |
| :--- | :--- | :--- | :--- |
| **Metrics (Метрики)** | Числови агрегации във времето (Counter, Gauge, Histogram). | Изключително евтини за съхранение; идеални за алерти и табла (Dashboards). | Губят контекста за конкретния потребител; риск от **High Cardinality** експлозия (напр. `user_id` като етикет). |
| **Traces (Трейсове)** | Дървовиден граф на изпълнението на една заявка през множество услуги (**Spans**). | Показват точно къде се губи времето (Latency bottleneck) и причинно-следствената верига. | Скъпи при 100% събиране; изискват **Sampling** и стриктно пренасяне на контекста. |
| **Logs (Логове)** | Неизменяеми структурирани записи (JSON) за дискретни събития. | Най-висока детайлност за конкретна грешка или бизнес състояние. | Огромен обем I/O и разходи за индексиране; без `trace_id` са трудни за корелация. |
| **Profiles (Профили)** | Непрекъснат запис на CPU / Memory / Lock стек-трейсове на ниво код (eBPF / JFR). | Разкриват бавен код, GC налягане или memory leaks директно до ред код. | Изискват специализирани инструменти (Pyroscope, Parca, Datadog Profiler). |

> **Златно правило за корелация:** Всеки структуриран лог ред в продукция **задължително** трябва да съдържа `trace_id` и `span_id`, за да може с един клик от бавен Span да се отворят точните логове на всички замесени микросървиси.

---

## 3. Distributed Tracing и W3C Trace Context

В микросървисна система една външна HTTP заявка минава през API Gateway, Auth Service, Order Service, Kafka и Payment Service.

### 3.1. Йерархия: Trace, Span и SpanContext
* **Trace:** Целият жизнен цикъл на заявката (идентифициран с уникален 128-битов `trace_id`).
* **Span:** Една логическа операция в рамките на Trace-а (напр. HTTP GET, SQL заявка, публикуване в опашка). Всеки Span има:
  * `span_id` (64-битов уникален идентификатор) и `parent_span_id` (за изграждане на дървото).
  * `start_time`, `duration` и `status` (`OK`, `ERROR`, `UNSET`).
  * `attributes` (key-value метаданни, напр. `http.status_code=200`, `db.system=postgresql`).
  * `events` (структурирани логове с timestamp вътре в самия Span, напр. `exception`).
  * `links` (връзки към други трейсове — критично за **batch processing** и **message queues**).

### 3.2. W3C Trace Context Standard (`traceparent`)
За да не се прекъсне веригата между услуги на различни езици (Python -> C# -> Java -> Node.js), контекстът се предава по мрежата (HTTP headers, gRPC metadata, Kafka headers) чрез стандарта **W3C `traceparent`**:

```text
traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01
             │  │                                │                │
             │  │                                │                └─ trace-flags (01 = sampled)
             │  │                                └─ parent-id / span-id (16 hex chars / 64-bit)
             │  └─ trace-id (32 hex chars / 128-bit)
             └─ version (00)
```

---

## 4. Стратегии за Sampling (Контрол на Разходите)

При 50 000 заявки в секунда записването на 100% от трейсовете е икономически и технически невъзможно.

| Стратегия | Как работи | Предимства | Недостатъци |
| :--- | :--- | :--- | :--- |
| **Head-Based Sampling** | Решението дали да се запише Trace-ът се взима в **самия вход (API Gateway)** (напр. 1% вероятност) и се предава чрез `trace-flags`. | Нулева нужда от буфериране в паметта; изключително лека и предвидима. | Може да изпусне редките, но критични грешки (`HTTP 500`) или бавните опашки (P99). |
| **Tail-Based Sampling** | Всички Spans от един `trace_id` се събират в **OTel Collector** и решението се взима **след приключване на заявката**. | Запазва **100% от грешките** и **100% от бавните заявки** (напр. `latency > 500ms`), и семплира само 1% от успешните. | Изисква stateful рутиране по `trace_id` (Load Balancing Exporter) и много RAM в Collector-а. |

---

## 5. Методологии за Метрики и SLI / SLO

### 5.1. Инженерни методи за измерване
* **RED Method (за услуги / API):**
  * **R**ate — брой заявки в секунда (RPS).
  * **E**rrors — брой неуспешни заявки в секунда.
  * **D**uration — разпределение на времето за отговор (хистограми P50, P95, P99 — **никога само средно аритметично!**).
* **USE Method (за инфраструктура / ресурси — CPU, RAM, Disk, Network, Thread Pools):**
  * **U**tilization — процент на заетост на ресурса.
  * **S**aturation — дължина на опашката от чакащи задачи (напр. чакащи заявки за DB connection).
  * **E**rrors — хардуерни или драйверни грешки.

### 5.2. SLI, SLO и Error Budget
* **SLI (Service Level Indicator):** Измеримата метрика (напр. *„Дял на успешните заявки с латентност < 200ms“*).
* **SLO (Service Level Objective):** Целевата стойност за период (напр. *„99.9% от заявките за 30 дни отговарят на SLI“*).
* **Error Budget (Бюджет за грешки):** 100% - SLO = 0.1% (около 43.2 минути на месец). Ако бюджетът се изчерпи твърде бързо (**Burn Rate Alert**), новите feature деплоймънти се замразяват и екипът фокусира усилия върху стабилността.

---

## 6. OpenTelemetry (OTel) Архитектура

**OpenTelemetry** е единният CNCF стандарт, който обединява API, SDK и протокола **OTLP (OpenTelemetry Protocol)**, премахвайки vendor lock-in:

```text
[App: Python/C#/JS/Java] ──(OTLP/gRPC)──► [OTel Collector Agent (Sidecar/DaemonSet)]
                                                     │
                                        (Batching, PII Redaction, Tail Sampling)
                                                     ▼
                                       [OTel Collector Gateway]
                                         ├──► Prometheus / Mimir (Metrics)
                                         ├──► Tempo / Jaeger (Traces)
                                         └──► Loki / Elasticsearch (Logs)
```

---

[⬅️ Предишна](09-04-Consensus-And-Distributed-Coordination-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-01-Observability-And-Distributed-Tracing-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
