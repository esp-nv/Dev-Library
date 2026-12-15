[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-00-Creational-Design-Patterns.md)

---

# 🏛️ Software Architecture & Design Patterns (Multi-Language Atlas)

**Резюме:** Пълен инженерен справочник по **софтуерна архитектура и шаблони за проектиране** в **20 тематични модула (100 файла)**. Всяка тема съдържа **теоретична и архитектурна основа (`-00`)**, последвана от продукционни имплементации и изолирани unit тестове на **4 индустриални езика**: **Python 3.11+ (`-01`)**, **C# / .NET 8+ (`-02`)**, **JavaScript / Node.js 20+ (`-03`)** и **Java 21+ (`-04`)**.

---

## 🧭 Структура на Поредицата

| Суфикс | Език / Фокус | Тестов фреймуърк |
| :--- | :--- | :--- |
| **`-00`** | 📖 **Теория, диаграми, компромиси и архитектурни решения** | — |
| **`-01`** | 🐍 **Python 3.11+** (Type Hints, `asyncio`, `dataclasses`, `Protocol`) | `pytest` |
| **`-02`** | 🔷 **C# / .NET 8+** (`records`, `Channels`, `System.Threading`, LINQ) | `xUnit` |
| **`-03`** | 🟨 **JavaScript / Node.js 20+** (ESM, Web Streams, `EventEmitter`, `TypedArray`) | `node:test` |
| **`-04`** | ☕ **Java 21+** (`records`, `Sealed Interfaces`, `Virtual Threads`, `CompletableFuture`) | `JUnit 5` |

---

## 📚 Пълен Каталог на Темите (01 – 20)

### Част I: Класически Шаблони за Проектиране (GoF) и SOLID

#### 01. Creational Design Patterns (Създаващи шаблони)
* *Обхват:* Factory Method, Abstract Factory, Builder, Singleton (Thread-Safe), Prototype.
* [📖 01-00 Теория](01-00-Creational-Design-Patterns.md) | [🐍 01-01 Python](01-01-Creational-Design-Patterns-Python.md) | [🔷 01-02 C#](01-02-Creational-Design-Patterns-CSharp.md) | [🟨 01-03 JavaScript](01-03-Creational-Design-Patterns-JavaScript.md) | [☕ 01-04 Java](01-04-Creational-Design-Patterns-Java.md)

#### 02. Structural Design Patterns (Структурни шаблони)
* *Обхват:* Adapter, Bridge, Composite, Decorator, Facade, Flyweight, Proxy.
* [📖 02-00 Теория](02-00-Structural-Design-Patterns.md) | [🐍 02-01 Python](02-01-Structural-Design-Patterns-Python.md) | [🔷 02-02 C#](02-02-Structural-Design-Patterns-CSharp.md) | [🟨 02-03 JavaScript](02-03-Structural-Design-Patterns-JavaScript.md) | [☕ 02-04 Java](02-04-Structural-Design-Patterns-Java.md)

#### 03. Behavioral Design Patterns (Поведенчески шаблони)
* *Обхват:* Strategy, Observer, Command, State, Chain of Responsibility, Template Method, Mediator, Visitor, Memento, Iterator.
* [📖 03-00 Теория](03-00-Behavioral-Design-Patterns.md) | [🐍 03-01 Python](03-01-Behavioral-Design-Patterns-Python.md) | [🔷 03-02 C#](03-02-Behavioral-Design-Patterns-CSharp.md) | [🟨 03-03 JavaScript](03-03-Behavioral-Design-Patterns-JavaScript.md) | [☕ 03-04 Java](03-04-Behavioral-Design-Patterns-Java.md)

---

### Част II: Макро-Архитектура, DDD и Данни

#### 04. Clean, Hexagonal & Onion Architecture
* *Обхват:* Dependency Inversion, Ports & Adapters, Domain/Application/Infrastructure изолация, Use Cases.
* [📖 04-00 Теория](04-00-Clean-Hexagonal-And-Onion-Architecture.md) | [🐍 04-01 Python](04-01-Clean-Hexagonal-And-Onion-Architecture-Python.md) | [🔷 04-02 C#](04-02-Clean-Hexagonal-And-Onion-Architecture-CSharp.md) | [🟨 04-03 JavaScript](04-03-Clean-Hexagonal-And-Onion-Architecture-JavaScript.md) | [☕ 04-04 Java](04-04-Clean-Hexagonal-And-Onion-Architecture-Java.md)

#### 05. Domain-Driven Design (DDD) Tactical & Strategic Patterns
* *Обхват:* Bounded Contexts, Aggregates, Entities, Value Objects, Domain Events, Repositories, Domain Services, Specifications.
* [📖 05-00 Теория](05-00-Domain-Driven-Design-Patterns.md) | [🐍 05-01 Python](05-01-Domain-Driven-Design-Patterns-Python.md) | [🔷 05-02 C#](05-02-Domain-Driven-Design-Patterns-CSharp.md) | [🟨 05-03 JavaScript](05-03-Domain-Driven-Design-Patterns-JavaScript.md) | [☕ 05-04 Java](05-04-Domain-Driven-Design-Patterns-Java.md)

#### 06. CQRS & Event Sourcing Patterns
* *Обхват:* Command/Query Separation, Event Store, Append-Only Log, Projections, Snapshots, Eventual Consistency.
* [📖 06-00 Теория](06-00-CQRS-And-Event-Sourcing-Patterns.md) | [🐍 06-01 Python](06-01-CQRS-And-Event-Sourcing-Patterns-Python.md) | [🔷 06-02 C#](06-02-CQRS-And-Event-Sourcing-Patterns-CSharp.md) | [🟨 06-03 JavaScript](06-03-CQRS-And-Event-Sourcing-Patterns-JavaScript.md) | [☕ 06-04 Java](06-04-CQRS-And-Event-Sourcing-Patterns-Java.md)

#### 07. Data Access & Persistence Patterns
* *Обхват:* Repository, Unit of Work, Data Mapper, Active Record, Optimistic/Pessimistic Locking, Read/Write Splitting.
* [📖 07-00 Теория](07-00-Data-Access-And-Persistence-Patterns.md) | [🐍 07-01 Python](07-01-Data-Access-And-Persistence-Patterns-Python.md) | [🔷 07-02 C#](07-02-Data-Access-And-Persistence-Patterns-CSharp.md) | [🟨 07-03 JavaScript](07-03-Data-Access-And-Persistence-Patterns-JavaScript.md) | [☕ 07-04 Java](07-04-Data-Access-And-Persistence-Patterns-Java.md)

---

### Част III: Разпределени Системи, Надеждност и Съобщения

#### 08. Microservices & Distributed Systems Patterns
* *Обхват:* Saga (Orchestration & Choreography), Transactional Outbox, API Gateway, Service Discovery, BFF (Backend for Frontend).
* [📖 08-00 Теория](08-00-Microservices-And-Distributed-Systems-Patterns.md) | [🐍 08-01 Python](08-01-Microservices-And-Distributed-Systems-Patterns-Python.md) | [🔷 08-02 C#](08-02-Microservices-And-Distributed-Systems-Patterns-CSharp.md) | [🟨 08-03 JavaScript](08-03-Microservices-And-Distributed-Systems-Patterns-JavaScript.md) | [☕ 08-04 Java](08-04-Microservices-And-Distributed-Systems-Patterns-Java.md)

#### 09. Resilience & Fault-Tolerance Patterns
* *Обхват:* Circuit Breaker, Retry with Exponential Backoff & Jitter, Bulkhead, Timeout, Fallback, Rate Limiting (Token Bucket).
* [📖 09-00 Теория](09-00-Resilience-And-Fault-Tolerance-Patterns.md) | [🐍 09-01 Python](09-01-Resilience-And-Fault-Tolerance-Patterns-Python.md) | [🔷 09-02 C#](09-02-Resilience-And-Fault-Tolerance-Patterns-CSharp.md) | [🟨 09-03 JavaScript](09-03-Resilience-And-Fault-Tolerance-Patterns-JavaScript.md) | [☕ 09-04 Java](09-04-Resilience-And-Fault-Tolerance-Patterns-Java.md)

#### 10. Event-Driven Architecture & Messaging Patterns
* *Обхват:* Pub/Sub, Competing Consumers, Dead Letter Queue (DLQ), Idempotent Consumer, Message Routing, Claim Check.
* [📖 10-00 Теория](10-00-Event-Driven-Architecture-And-Messaging-Patterns.md) | [🐍 10-01 Python](10-01-Event-Driven-Architecture-And-Messaging-Patterns-Python.md) | [🔷 10-02 C#](10-02-Event-Driven-Architecture-And-Messaging-Patterns-CSharp.md) | [🟨 10-03 JavaScript](10-03-Event-Driven-Architecture-And-Messaging-Patterns-JavaScript.md) | [☕ 10-04 Java](10-04-Event-Driven-Architecture-And-Messaging-Patterns-Java.md)

#### 11. Concurrency & Parallelism Patterns
* *Обхват:* Producer-Consumer, Worker Pool, Actor Model, Reader-Writer Lock, Future/Promise, Structured Concurrency.
* [📖 11-00 Теория](11-00-Concurrency-And-Parallelism-Patterns.md) | [🐍 11-01 Python](11-01-Concurrency-And-Parallelism-Patterns-Python.md) | [🔷 11-02 C#](11-02-Concurrency-And-Parallelism-Patterns-CSharp.md) | [🟨 11-03 JavaScript](11-03-Concurrency-And-Parallelism-Patterns-JavaScript.md) | [☕ 11-04 Java](11-04-Concurrency-And-Parallelism-Patterns-Java.md)

#### 12. Caching & Performance Optimization Patterns
* *Обхват:* Cache-Aside, Read-Through, Write-Through, Write-Behind, Cache Stampede Protection (Singleflight), Bloom Filters.
* [📖 12-00 Теория](12-00-Caching-And-Performance-Optimization-Patterns.md) | [🐍 12-01 Python](12-01-Caching-And-Performance-Optimization-Patterns-Python.md) | [🔷 12-02 C#](12-02-Caching-And-Performance-Optimization-Patterns-CSharp.md) | [🟨 12-03 JavaScript](12-03-Caching-And-Performance-Optimization-Patterns-JavaScript.md) | [☕ 12-04 Java](12-04-Caching-And-Performance-Optimization-Patterns-Java.md)

---

### Част IV: Сигурност, Наблюдаемост и Облачни Системи

#### 13. Security & Identity Architecture Patterns
* *Обхват:* Zero Trust, RBAC / ABAC Policy Engine, OAuth2 / OIDC Token Validation, Envelope Encryption, Secret Rotation.
* [📖 13-00 Теория](13-00-Security-And-Identity-Architecture-Patterns.md) | [🐍 13-01 Python](13-01-Security-And-Identity-Architecture-Patterns-Python.md) | [🔷 13-02 C#](13-02-Security-And-Identity-Architecture-Patterns-CSharp.md) | [🟨 13-03 JavaScript](13-03-Security-And-Identity-Architecture-Patterns-JavaScript.md) | [☕ 13-04 Java](13-04-Security-And-Identity-Architecture-Patterns-Java.md)

#### 14. Observability, Telemetry & Diagnostics Patterns
* *Обхват:* Structured Logging, Distributed Tracing (W3C Trace Context), RED/USE Metrics, Health Checks, Correlation IDs.
* [📖 14-00 Теория](14-00-Observability-Telemetry-And-Diagnostics-Patterns.md) | [🐍 14-01 Python](14-01-Observability-Telemetry-And-Diagnostics-Patterns-Python.md) | [🔷 14-02 C#](14-02-Observability-Telemetry-And-Diagnostics-Patterns-CSharp.md) | [🟨 14-03 JavaScript](14-03-Observability-Telemetry-And-Diagnostics-Patterns-JavaScript.md) | [☕ 14-04 Java](14-04-Observability-Telemetry-And-Diagnostics-Patterns-Java.md)

#### 15. Cloud-Native, Serverless & Multi-Tenancy Patterns
* *Обхват:* Tenant Isolation (Silo, Pool, Bridge), Sidecar, Ambassador, Leader Election, Function Cold-Start Optimization.
* [📖 15-00 Теория](15-00-Cloud-Native-Serverless-And-Multi-Tenancy-Patterns.md) | [🐍 15-01 Python](15-01-Cloud-Native-Serverless-And-Multi-Tenancy-Patterns-Python.md) | [🔷 15-02 C#](15-02-Cloud-Native-Serverless-And-Multi-Tenancy-Patterns-CSharp.md) | [🟨 15-03 JavaScript](15-03-Cloud-Native-Serverless-And-Multi-Tenancy-Patterns-JavaScript.md) | [☕ 15-04 Java](15-04-Cloud-Native-Serverless-And-Multi-Tenancy-Patterns-Java.md)

---

### Част V: Специализирани Модерни Архитектури

#### 16. API Design, Integration & Versioning Patterns
* *Обхват:* REST Richardson Maturity, Idempotency Keys, Cursor Pagination, Webhook Delivery & HMAC Signing, Schema Evolution.
* [📖 16-00 Теория](16-00-API-Design-Integration-And-Versioning-Patterns.md) | [🐍 16-01 Python](16-01-API-Design-Integration-And-Versioning-Patterns-Python.md) | [🔷 16-02 C#](16-02-API-Design-Integration-And-Versioning-Patterns-CSharp.md) | [🟨 16-03 JavaScript](16-03-API-Design-Integration-And-Versioning-Patterns-JavaScript.md) | [☕ 16-04 Java](16-04-API-Design-Integration-And-Versioning-Patterns-Java.md)

#### 17. Data Engineering, Stream Processing & Batch ETL Patterns
* *Обхват:* Lambda & Kappa Architecture, Tumbling/Sliding Windows, Watermarks, Late-Arriving Data, Dead-Letter Quarantine.
* [📖 17-00 Теория](17-00-Data-Engineering-Stream-Processing-And-Batch-ETL-Patterns.md) | [🐍 17-01 Python](17-01-Data-Engineering-Stream-Processing-And-Batch-ETL-Patterns-Python.md) | [🔷 17-02 C#](17-02-Data-Engineering-Stream-Processing-And-Batch-ETL-Patterns-CSharp.md) | [🟨 17-03 JavaScript](17-03-Data-Engineering-Stream-Processing-And-Batch-ETL-Patterns-JavaScript.md) | [☕ 17-04 Java](17-04-Data-Engineering-Stream-Processing-And-Batch-ETL-Patterns-Java.md)

#### 18. AI Engineering, LLM Orchestration & Agentic Patterns
* *Обхват:* RAG (Retrieval-Augmented Generation), Semantic Routing, Tool Calling & ReAct Loop, Guardrails, LLM Fallback & Caching.
* [📖 18-00 Теория](18-00-AI-Engineering-LLM-Orchestration-And-Agentic-Patterns.md) | [🐍 18-01 Python](18-01-AI-Engineering-LLM-Orchestration-And-Agentic-Patterns-Python.md) | [🔷 18-02 C#](18-02-AI-Engineering-LLM-Orchestration-And-Agentic-Patterns-CSharp.md) | [🟨 18-03 JavaScript](18-03-AI-Engineering-LLM-Orchestration-And-Agentic-Patterns-JavaScript.md) | [☕ 18-04 Java](18-04-AI-Engineering-LLM-Orchestration-And-Agentic-Patterns-Java.md)

#### 19. Real-Time Simulation, Spatial Computing & Game Engine Architecture Patterns
* *Обхват:* Entity Component System (ECS), Fixed-Timestep Loop with Accumulator & Interpolation, 2D Quadtree, Client-Side Prediction & Server Reconciliation.
* [📖 19-00 Теория](19-00-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns.md) | [🐍 19-01 Python](19-01-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Python.md) | [🔷 19-02 C#](19-02-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-CSharp.md) | [🟨 19-03 JavaScript](19-03-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-JavaScript.md) | [☕ 19-04 Java](19-04-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Java.md)

#### 20. Evolutionary Architecture, Legacy Modernization & Strangler Fig Patterns
* *Обхват:* Strangler Fig Router, Branch by Abstraction, Anti-Corruption Layer (ACL), Parallel Run / Shadow Traffic, Architectural Fitness Functions.
* [📖 20-00 Теория](20-00-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns.md) | [🐍 20-01 Python](20-01-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Python.md) | [🔷 20-02 C#](20-02-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-CSharp.md) | [🟨 20-03 JavaScript](20-03-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-JavaScript.md) | [☕ 20-04 Java](20-04-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Java.md)

---

[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-00-Creational-Design-Patterns.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

