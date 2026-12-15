[🌐 Домейн: ☁️ 06. Облачна Инфраструктура, DevOps и Системна Арх...](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: Системен Дизайн и Софтуерна Архитектура](README.md) | [▶️ Започни от 00-00. Въведение в Software Architecture & Design Patterns](00-00-Software-Architecture-And-Design-Patterns-Intro.md)

---

# 🏛️ Системен Дизайн и Софтуерна Архитектура (System Design & Software Architecture)

Добре дошли в мултиезичния инженерен атлас по **Системен Дизайн и Софтуерна Архитектура**. Директорията обхваща целия спектър от фундаментални принципи за чист код (**SOLID, IoC/DI, Clean & Hexagonal Architecture**) до мащабируеми разпределени системи (**CQRS, Event Sourcing, Saga, Resilience, Distributed Caching, Rate Limiting, Consensus, Observability, Multi-Tenancy и Zero-Trust Security**).

Всяка тема е структурирана като **5-файлов пакет**:
* **`XX-00`** — Архитектурна теория, диаграми, trade-off матрици и анти-шаблони
* **`XX-01`** — Продукционна имплементация на **Python 3.11+** + `pytest` тестове
* **`XX-02`** — Продукционна имплементация на **C# / .NET 8+** + `xUnit` тестове
* **`XX-03`** — Продукционна имплементация на **JavaScript / Node.js 20+ (ESM)** + `node:test` тестове
* **`XX-04`** — Продукционна имплементация на **Java 21+** + `JUnit 5` тестове

---

## 🧭 Пълен Индекс на Модулите (00 – 16)

### 📘 Въведение и Архитектурни Основи

* **[00-00. Въведение в Software Architecture & Design Patterns](00-00-Software-Architecture-And-Design-Patterns-Intro.md)**
  * *Обхваща:* Стратегически архитектурни стилове срещу тактически Design Patterns, атрибути на качеството („-ilities“), Architecture Decision Records (ADR) и инженерни конвенции.

* **01. SOLID Principles & Clean Architecture**
  * 📄 [Теория: 01-00-SOLID-And-Clean-Architecture.md](01-00-SOLID-And-Clean-Architecture.md)
  * 🐍 [Python](01-01-SOLID-And-Clean-Architecture-Python.md) | 🔷 [C#](01-02-SOLID-And-Clean-Architecture-CSharp.md) | 🟨 [JavaScript](01-03-SOLID-And-Clean-Architecture-JavaScript.md) | ☕ [Java](01-04-SOLID-And-Clean-Architecture-Java.md)
  * *Обхваща:* Петте принципа на SOLID, Value Objects & Entities, защита от Anemic Domain Model и изолация на бизнес логиката.

* **02. Inversion of Control (IoC) & Dependency Injection (DI)**
  * 📄 [Теория: 02-00-Inversion-Of-Control-And-Dependency-Injection.md](02-00-Inversion-Of-Control-And-Dependency-Injection.md)
  * 🐍 [Python](02-01-IoC-And-Dependency-Injection-Python.md) | 🔷 [C#](02-02-IoC-And-Dependency-Injection-CSharp.md) | 🟨 [JavaScript](02-03-IoC-And-Dependency-Injection-JavaScript.md) | ☕ [Java](02-04-IoC-And-Dependency-Injection-Java.md)
  * *Обхваща:* DI контейнери, Service Lifetimes (Singleton, Scoped, Transient), Composition Root и избягване на Service Locator анти-шаблона.

* **03. Clean & Hexagonal Architecture (Ports & Adapters)**
  * 📄 [Теория: 03-00-Clean-And-Hexagonal-Architecture.md](03-00-Clean-And-Hexagonal-Architecture.md)
  * 🐍 [Python](03-01-Clean-And-Hexagonal-Architecture-Python.md) | 🔷 [C#](03-02-Clean-And-Hexagonal-Architecture-CSharp.md) | 🟨 [JavaScript](03-03-Clean-And-Hexagonal-Architecture-JavaScript.md) | ☕ [Java](03-04-Clean-And-Hexagonal-Architecture-Java.md)
  * *Обхваща:* Driving vs. Driven Ports & Adapters, The Dependency Rule, Use Cases и тестване без инфраструктура.

---

### ⚙️ Разпределени Системи, Данни и Комуникация

* **04. CQRS & Event Sourcing**
  * 📄 [Теория: 04-00-CQRS-And-Event-Sourcing.md](04-00-CQRS-And-Event-Sourcing.md)
  * 🐍 [Python](04-01-CQRS-And-Event-Sourcing-Python.md) | 🔷 [C#](04-02-CQRS-And-Event-Sourcing-CSharp.md) | 🟨 [JavaScript](04-03-CQRS-And-Event-Sourcing-JavaScript.md) | ☕ [Java](04-04-CQRS-And-Event-Sourcing-Java.md)
  * *Обхваща:* Разделяне на Command и Query моделите, Event Store, възстановяване на състояние (Replay), Snapshots и проекции.

* **05. Resilience & Distributed Patterns**
  * 📄 [Теория: 05-00-Resilience-And-Distributed-Patterns.md](05-00-Resilience-And-Distributed-Patterns.md)
  * 🐍 [Python](05-01-Resilience-And-Distributed-Patterns-Python.md) | 🔷 [C#](05-02-Resilience-And-Distributed-Patterns-CSharp.md) | 🟨 [JavaScript](05-03-Resilience-And-Distributed-Patterns-JavaScript.md) | ☕ [Java](05-04-Resilience-And-Distributed-Patterns-Java.md)
  * *Обхваща:* Circuit Breaker (Closed/Open/Half-Open), Retry с Exponential Backoff & Jitter, Bulkhead изолация и Timeout политики.

* **06. API Gateway & Service Mesh**
  * 📄 [Теория: 06-00-API-Gateway-And-Service-Mesh.md](06-00-API-Gateway-And-Service-Mesh.md)
  * 🐍 [Python](06-01-API-Gateway-And-Service-Mesh-Python.md) | 🔷 [C#](06-02-API-Gateway-And-Service-Mesh-CSharp.md) | 🟨 [JavaScript](06-03-API-Gateway-And-Service-Mesh-JavaScript.md) | ☕ [Java](06-04-API-Gateway-And-Service-Mesh-Java.md)
  * *Обхваща:* North-South срещу East-West трафик, BFF (Backend for Frontend), Reverse Proxy рутиране и Sidecar архитектура.

* **07. Distributed Caching & Consistency**
  * 📄 [Теория: 07-00-Distributed-Caching-And-Consistency.md](07-00-Distributed-Caching-And-Consistency.md)
  * 🐍 [Python](07-01-Distributed-Caching-And-Consistency-Python.md) | 🔷 [C#](07-02-Distributed-Caching-And-Consistency-CSharp.md) | 🟨 [JavaScript](07-03-Distributed-Caching-And-Consistency-JavaScript.md) | ☕ [Java](07-04-Distributed-Caching-And-Consistency-Java.md)
  * *Обхваща:* Cache-Aside, Write-Through, Write-Behind, защита от Cache Stampede / Thundering Herd, TTL Jitter и инвалидация.

* **08. Rate Limiting & Load Shedding**
  * 📄 [Теория: 08-00-Rate-Limiting-And-Load-Shedding.md](08-00-Rate-Limiting-And-Load-Shedding.md)
  * 🐍 [Python](08-01-Rate-Limiting-And-Load-Shedding-Python.md) | 🔷 [C#](08-02-Rate-Limiting-And-Load-Shedding-CSharp.md) | 🟨 [JavaScript](08-03-Rate-Limiting-And-Load-Shedding-JavaScript.md) | ☕ [Java](08-04-Rate-Limiting-And-Load-Shedding-Java.md)
  * *Обхваща:* Token Bucket, Leaky Bucket, Fixed/Sliding Window алгоритми, Backpressure и Priority Load Shedding при претоварване.

* **09. Consensus & Distributed Coordination**
  * 📄 [Теория: 09-00-Consensus-And-Distributed-Coordination.md](09-00-Consensus-And-Distributed-Coordination.md)
  * 🐍 [Python](09-01-Consensus-And-Distributed-Coordination-Python.md) | 🔷 [C#](09-02-Consensus-And-Distributed-Coordination-CSharp.md) | 🟨 [JavaScript](09-03-Consensus-And-Distributed-Coordination-JavaScript.md) | ☕ [Java](09-04-Consensus-And-Distributed-Coordination-Java.md)
  * *Обхваща:* Raft & Paxos консенсус, Leader Election, Distributed Locks с Fencing Tokens, Lease механизми и Split-Brain защита.

* **10. Observability & Distributed Tracing**
  * 📄 [Теория: 10-00-Observability-And-Distributed-Tracing.md](10-00-Observability-And-Distributed-Tracing.md)
  * 🐍 [Python](10-01-Observability-And-Distributed-Tracing-Python.md) | 🔷 [C#](10-02-Observability-And-Distributed-Tracing-CSharp.md) | 🟨 [JavaScript](10-03-Observability-And-Distributed-Tracing-JavaScript.md) | ☕ [Java](10-04-Observability-And-Distributed-Tracing-Java.md)
  * *Обхваща:* Трите стълба (Logs, Metrics, Traces), OpenTelemetry, Context Propagation и корелация между микросървиси.

* **11. API Design & Communication Protocols**
  * 📄 [Теория: 11-00-API-Design-And-Communication-Protocols.md](11-00-API-Design-And-Communication-Protocols.md)
  * 🐍 [Python](11-01-API-Design-And-Communication-Protocols-Python.md) | 🔷 [C#](11-02-API-Design-And-Communication-Protocols-CSharp.md) | 🟨 [JavaScript](11-03-API-Design-And-Communication-Protocols-JavaScript.md) | ☕ [Java](11-04-API-Design-And-Communication-Protocols-Java.md)
  * *Обхваща:* RESTful API, gRPC & Protocol Buffers, GraphQL, WebSockets, пагинация, Idempotency Keys и API версиониране.

* **12. Event-Driven Architecture & Messaging**
  * 📄 [Теория: 12-00-Event-Driven-Architecture-And-Messaging.md](12-00-Event-Driven-Architecture-And-Messaging.md)
  * 🐍 [Python](12-01-Event-Driven-Architecture-And-Messaging-Python.md) | 🔷 [C#](12-02-Event-Driven-Architecture-And-Messaging-CSharp.md) | 🟨 [JavaScript](12-03-Event-Driven-Architecture-And-Messaging-JavaScript.md) | ☕ [Java](12-04-Event-Driven-Architecture-And-Messaging-Java.md)
  * *Обхваща:* Pub/Sub, Event Streaming (Kafka) срещу Message Brokers (RabbitMQ), Dead Letter Queues (DLQ) и At-Least-Once доставка.

* **13. Data Storage & Consistency Patterns**
  * 📄 [Теория: 13-00-Data-Storage-And-Consistency-Patterns.md](13-00-Data-Storage-And-Consistency-Patterns.md)
  * 🐍 [Python](13-01-Data-Storage-And-Consistency-Patterns-Python.md) | 🔷 [C#](13-02-Data-Storage-And-Consistency-Patterns-CSharp.md) | 🟨 [JavaScript](13-03-Data-Storage-And-Consistency-Patterns-JavaScript.md) | ☕ [Java](13-04-Data-Storage-And-Consistency-Patterns-Java.md)
  * *Обхваща:* CAP/PACELC теореми, Sharding (Consistent Hashing), Replication, Saga трансакции и Transactional Outbox шаблон.

---

### 🛡️ Продукционна Зрялост, SaaS и Сигурност

* **14. Observability, Distributed Tracing & Telemetry**
  * 📄 [Теория: 14-00-Observability-Distributed-Tracing-And-Telemetry.md](14-00-Observability-Distributed-Tracing-And-Telemetry.md)
  * 🐍 [Python](14-01-Observability-Distributed-Tracing-And-Telemetry-Python.md) | 🔷 [C#](14-02-Observability-Distributed-Tracing-And-Telemetry-CSharp.md) | 🟨 [JavaScript](14-03-Observability-Distributed-Tracing-And-Telemetry-JavaScript.md) | ☕ [Java](14-04-Observability-Distributed-Tracing-And-Telemetry-Java.md)
  * *Обхваща:* W3C `traceparent` стандарт, RED/USE метрики, SLI/SLO & Error Budgets, Tail-Based Sampling и Structured Logging.

  * 🐍 [Python](15-01-Multi-Tenancy-And-SaaS-Architecture-Patterns-Python.md) | 🔷 [C#](15-02-Multi-Tenancy-And-SaaS-Architecture-Patterns-CSharp.md) | 🟨 [JavaScript](15-03-Multi-Tenancy-And-SaaS-Architecture-Patterns-JavaScript.md) | ☕ [Java](15-04-Multi-Tenancy-And-SaaS-Architecture-Patterns-Java.md)
  * *Обхваща:* Silo, Pool & Bridge модели за изолация на данни, Tenant Context Propagation, Row-Level Security (RLS) и Noisy Neighbor защита.

* **16. Zero-Trust Security, OAuth2/OIDC & API Security Patterns** *(В процес на добавяне на езиковите имплементации)*
  * 📄 [Теория: 16-00-Zero-Trust-Security-And-API-Security-Patterns.md](16-00-Zero-Trust-Security-And-API-Security-Patterns.md)
  * 🐍 Python *(предстои `16-01`)* | 🔷 C# *(предстои `16-02`)* | 🟨 JavaScript *(предстои `16-03`)* | ☕ Java *(предстои `16-04`)*
  * *Обхваща:* Zero-Trust архитектура, OAuth 2.1 + PKCE, строга JWT/JWKS валидация, RBAC срещу ABAC/ReBAC, mTLS и HMAC-SHA256 Webhook защита.

---

[🌐 Домейн: ☁️ 06. Облачна Инфраструктура, DevOps и Системна Арх...](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: Системен Дизайн и Софтуерна Архитектура](README.md) | [▶️ Започни от 00-00. Въведение в Software Architecture & Design Patterns](00-00-Software-Architecture-And-Design-Patterns-Intro.md)

© 2026 Dev-Library / Системен Дизайн и Софтуерна Архитектура (System Design & Architecture)

