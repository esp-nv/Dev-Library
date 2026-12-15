[⬅️ Предишна](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-00-SOLID-And-Clean-Architecture.md)

---

# 🏛️ 00-00. Въведение в Software Architecture & Design Patterns

**Резюме:** Пътна карта и фундаментална рамка за проектиране на **мащабируеми, устойчиви и лесни за поддръжка софтуерни системи**. Разглежда разликата между **Design Patterns (тактически шаблони на ниво код)** и **Architectural Patterns (стратегически шаблони на ниво система)**, ключовите **Quality Attributes (-ilities)**, управлението на архитектурни компромиси (**Trade-off Analysis & ADRs**), както и структурата и инженерните конвенции на мултиезичния атлас (**Python**, **C#**, **JavaScript/Node.js** и **Java**).

---

## 1. Архитектура срещу Шаблони за Дизайн (Strategy vs. Tactics)

Добрата софтуерна инженерия изисква ясно разграничаване между нивата на абстракция, на които се взимат решенията:

```text
┌────────────────────────────────────────────────────────────────────────────┐
│ 1. ARCHITECTURAL STYLES & SYSTEM TOPOLOGIES (Макро ниво)                   │
│    Modular Monolith • Microservices • Event-Driven • Serverless • CQRS     │
└─────────────────────────────────────┬──────────────────────────────────────┘
                                      ▼
┌────────────────────────────────────────────────────────────────────────────┐
│ 2. DISTRIBUTED SYSTEMS & RESILIENCE PATTERNS (Междусървисно ниво)          │
│    Circuit Breaker • Saga • Outbox • Idempotency • Rate Limiting • Caching │
└─────────────────────────────────────┬──────────────────────────────────────┘
                                      ▼
┌────────────────────────────────────────────────────────────────────────────┐
│ 3. OBJECT-ORIENTED & FUNCTIONAL DESIGN PATTERNS (Ниво модул / клас)        │
│    SOLID • Hexagonal (Ports & Adapters) • Strategy • Factory • Decorator   │
└────────────────────────────────────────────────────────────────────────────┘
```

* **Софтуерна архитектура (Стратегия):** Решенията, които трудно се променят по-късно — граници на сървисите (Bounded Contexts), модели за съхранение и консистентност на данните, комуникационни протоколи и стратегии за мащабиране.
* **Шаблони за дизайн / Design Patterns (Тактика):** Доказани, многократно използваеми решения на повтарящи се проблеми вътре в конкретен модул или услуга (напр. изолиране на бизнес логиката от външни зависимости чрез *Ports & Adapters*).

---

## 2. Атрибути на Качеството (Non-Functional Requirements / „-ilities“)

Архитектурните решения никога не се взимат във вакуум — те са директен отговор на **нефункционалните изисквания** на системата:

| Атрибут | Какво измерва | Ключови архитектурни механизми |
| :--- | :--- | :--- |
| **Scalability (Мащабируемост)** | Способност за поемане на растящ трафик и обем данни | Stateless услуги, Horizontal Autoscaling, Sharding, Read Replicas, Caching |
| **Availability & Resilience (Наличност и устойчивост)** | Работа без прекъсване при отказ на компоненти | Multi-AZ разгръщане, Circuit Breaker, Retry с Exponential Backoff, Bulkhead |
| **Consistency vs. Latency** | Баланс между актуалност на данните и бързодействие (CAP / PACELC) | Strong Consistency (ACID) срещу Eventual Consistency (Saga, Outbox, Events) |
| **Maintainability & Evolvability** | Скорост и безопасност при добавяне на нови функционалности | SOLID, Clean/Hexagonal Architecture, Modular Monolith, Contract Testing |
| **Observability (Наблюдаемост)** | Възможност за диагностика на вътрешното състояние отвън | Structured Logs, RED/USE Metrics, W3C Distributed Tracing, SLO & Error Budgets |
| **Security & Isolation** | Защита на данните и изолация между клиенти | Zero-Trust, JWT/OIDC, Row-Level Security (RLS), Tenant Context Propagation |

---

## 3. Архитектурни Компромиси и ADR (Architecture Decision Records)

> **Първи закон на софтуерната архитектура:** *Всичко в софтуерната архитектура е компромис (trade-off). Ако смятате, че сте намерили решение без недостатъци, значи все още не сте ги открили.*

За всяко ключово решение в продукционни проекти се документира кратък **ADR (Architecture Decision Record)**:
1. **Context (Контекст):** Какъв технически или бизнес проблем решаваме и какви са ограниченията (бюджет, екип, SLA)?
2. **Decision (Решение):** Кой шаблон или технология избираме?
3. **Consequences (Последствия):** Какво печелим (напр. по-висока производителност) и каква цена плащаме (напр. eventual consistency и по-сложен debugging)?

---

## 4. Структура на Модула и Инженерни Стандарти

Всяка тема в тази директория е организирана като **5-файлов мултиезичен пакет**, позволяващ директно сравнение на идиоматичните подходи в четирите водещи индустриални екосистеми:

| Суфикс | Език / Платформа | Тестова рамка | Архитектурен фокус на имплементацията |
| :--- | :--- | :--- | :--- |
| **`XX-00`** | **Теория и Архитектура** | — | Концепции, ASCII диаграми, trade-off матрици и анти-шаблони |
| **`XX-01`** | **Python 3.11+** | `pytest` | `dataclasses`, `typing` / `Protocol`, `asyncio`, `contextvars` |
| **`XX-02`** | **C# / .NET 8+** | `xUnit` | `record` типове, интерфейси, `AsyncLocal<T>`, thread-safe колекции |
| **`XX-03`** | **JavaScript / Node.js 20+** | `node:test` | Чист ESM, `AsyncLocalStorage`, zero-dependency модули |
| **`XX-04`** | **Java 21+** | `JUnit 5` | `record` класове, `sealed` интерфейси, `ConcurrentHashMap`, `AutoCloseable` |

### Инженерни правила за кода в примерите:
* **Zero External Magic:** Всички основни шаблони (Circuit Breaker, Token Bucket, Saga Orchestrator, W3C Trace Parser, Tenant Router) са написани с **чиста стандартна библиотека**, за да се вижда точният алгоритъм без скрита магия от фреймуърци.
* **Production Ecosystem Mapping:** Във всеки езиков файл секция 4 свързва чистата имплементация с реалните продукционни библиотеки (напр. *Polly*, *Resilience4j*, *OpenTelemetry*, *Hibernate*, *EF Core*, *Prisma*, *FastAPI*).
* **Self-Contained Unit Tests:** Секция 5 съдържа работещи, изолирани тестове, валидиращи както *happy path*, така и граничните/аварийни сценарии.

---

## 5. Пътна Карта на Темите в Категорията

1. **01 — SOLID Principles & Clean / Hexagonal Architecture** (Ports & Adapters, Dependency Inversion)
2. **02 — Creational Design Patterns** (Factory Method, Abstract Factory, Builder, Singleton, Prototype)
3. **03 — Structural Design Patterns** (Adapter, Decorator, Facade, Proxy, Composite)
4. **04 — Behavioral Design Patterns** (Strategy, Observer, Command, State, Chain of Responsibility)
5. **05 — Domain-Driven Design (DDD) Tactical Patterns** (Entities, Value Objects, Aggregates, Domain Events, Repositories)
6. **06 — Modular Monolith vs. Microservices & Service Decomposition** (Bounded Contexts, Strangler Fig)
7. **07 — API Gateway, BFF & Inter-Service Communication** (REST, gRPC, GraphQL, API Versioning)
8. **08 — Event-Driven Architecture (EDA) & Messaging Patterns** (Pub/Sub, Event Sourcing, Event-Carried State Transfer)
9. **09 — CQRS (Command Query Responsibility Segregation)** (Read/Write Models, Projections)
10. **10 — Distributed Transactions: Saga & Transactional Outbox** (Orchestration vs. Choreography, CDC, Idempotency)
11. **11 — Resilience & Fault Tolerance Patterns** (Circuit Breaker, Retry with Backoff & Jitter, Bulkhead, Timeout)
12. **12 — Rate Limiting, Throttling & Load Shedding** (Token Bucket, Leaky Bucket, Sliding Window)
13. **13 — Distributed Caching & Consistency Patterns** (Cache-Aside, Write-Through, Stampede Protection)
14. **14 — Observability, Distributed Tracing & Telemetry** (W3C Trace Context, RED Metrics, SLO & Error Budgets)
15. **15 — Multi-Tenancy & SaaS Architecture Patterns** (Silo/Pool/Bridge, Tenant Context, RLS, Noisy Neighbor)

---

[⬅️ Предишна](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-00-SOLID-And-Clean-Architecture.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
