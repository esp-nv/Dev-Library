[⬅️ Назад към Инженерната Библиотека (01-Theory-Notes)](../README.md) | [🏠 Начало](../../README.md) | [▶️ Започни от Системен Дизайн и Софтуерна Архитектура](System-Design-And-Software-Architecture/README.md)

---

# ☁️ 06. Облачна Инфраструктура, DevOps и Системна Архитектура

Добре дошли в **Домейн 06** на **Dev-Library**. Този сектор обхваща проектирането на високомащабируеми разпределени системи (**System Design**), контейнеризация и оркестрация (**Docker & Kubernetes**), облачни платформи (**AWS & Microsoft Azure**), CI/CD автоматизация и техническа оптимизация за търсачки (**Technical SEO & Core Web Vitals**).

## 🧭 Карта на Подмодулите

### **[01. System Design & Software Architecture (`System-Design-And-Software-Architecture/`)](System-Design-And-Software-Architecture/README.md)**
  * *Обхваща:* Архитектурни стилове (Монолит, Модулен Монолит, Микросървиси, Event-Driven), хоризонтално скалиране и Load Balancing, CAP теорема, Sharding/Replication на бази данни и архитектурни чертежи.
  1. **[01-01. Architectural Styles & Patterns](System-Design-And-Software-Architecture/01-01-Architectural-Styles-And-Patterns.md):** Layered, Clean Architecture, Hexagonal, CQRS и Microservices.
  2. **[01-02. Scalability & Load Balancing](System-Design-And-Software-Architecture/01-02-Scalability-And-Load-Balancing.md):** Scale Up vs. Scale Out, Reverse Proxies, CDN и Stateless дизайн.
  3. **[01-03. Architectural Attributes & Trade-Offs](System-Design-And-Software-Architecture/01-03-Architectural-Attributes-And-TradeOffs.md):** Availability, Reliability, Latency vs. Throughput и CAP теорема.
  4. **[01-04. System Design Interview Process](System-Design-And-Software-Architecture/01-04-System-Design-Interview-Process.md):** Структуриран подход за проектиране на системи от нулата.
  5. **[01-05. Deep Dive: Microservices Communication](System-Design-And-Software-Architecture/01-05-Deep-Dive-Microservices-Communication.md):** Синхронна (REST/gRPC) срещу асинхронна (Message Brokers) комуникация.
  6. **[01-06. Advanced Database Scaling & Sharding](System-Design-And-Software-Architecture/01-06-Advanced-Database-Scaling-Sharding-Strategies.md):** Master-Slave репликация, Partitioning и Consistent Hashing.
  7. **[01-07. System Design Global Cheat Sheet](System-Design-And-Software-Architecture/01-07-System-Design-Global-Cheat-Sheet.md):** Бърз справочник с метрики, числа и архитектурни решения.

### 2. [Вътрешна Архитектура на Кода и Софтуерни Шаблони](Internal-Code-Architecture-And-Patterns/README.md) (`Internal-Code-Architecture-And-Patterns/`)
*Обхваща:* Микро-архитектура на приложението, чист код и разделяне на отговорностите в C# / ASP.NET Core.
1. **[00-Intro. Вътрешна Архитектура на Кода](Internal-Code-Architecture-And-Patterns/00-Intro-Internal-Code-Architecture.md):** От трислоен модел към Dependency Inversion.
2. **[01-00 / 01-01. SOLID Принципи](Internal-Code-Architecture-And-Patterns/01-00-SOLID-Principles.md):** Практически правила и рефакторинг на класове.
3. **[02-00 / 02-01. Clean Architecture, Onion & Hexagonal](Internal-Code-Architecture-And-Patterns/02-00-Clean-Onion-Hexagonal-Architecture.md):** Слоеве `Domain`, `Application`, `Infrastructure` и `WebApi`.
4. **[03-00 / 03-01. Domain-Driven Design (DDD)](Internal-Code-Architecture-And-Patterns/03-00-Domain-Driven-Design-DDD.md):** Entities, Value Objects, Aggregates и Domain Events.
5. **[04-00 / 04-01. CQRS & MediatR](Internal-Code-Architecture-And-Patterns/04-00-CQRS-And-MediatR.md):** Разделяне на команди и заявки.
6. **[96 – 99. Инженерни Справочници](Internal-Code-Architecture-And-Patterns/97-Category-Cheat-Sheet.md):** Шаблони, анти-шаблони и въпроси за интервю.

### 3. [Technical SEO, GEO & Core Web Vitals](Technical-SEO-And-Web-Vitals/README.md) (`Technical-SEO-And-Web-Vitals/`)
*Обхваща:* Индексиране от търсачки и AI ботове, структурирани данни и показатели за уеб производителност.
1. **[03-01-00. Technical SEO, GEO & Meta Tags](Technical-SEO-And-Web-Vitals/03-01-00-Technical-SEO-GEO-And-Meta-Tags.md):** Архитектура на обхождането.
2. **[03-01-01. SEO & Schema.org Синтаксис](Technical-SEO-And-Web-Vitals/03-01-01-Syntax-SEO-And-Schema-Org.md):** Готови шаблони за мета тагове и карти на сайта.

### 4. [Docker & Контейнеризация](Docker-Containerization/README.md) (`Docker-Containerization/`)
*Обхваща:* Контейнери срещу виртуални машини, Images и Layers, оптимизирани Multi-stage `Dockerfile` за ASP.NET Core и Node.js, мрежи, томове (Volumes) и мулти-контейнерни среди с `docker-compose.yml`.

### 5. [Kubernetes Оркестрация](Kubernetes-Orchestration/README.md) (`Kubernetes-Orchestration/`)
*Обхваща:* Архитектура на Kubernetes клъстера (Control Plane и Worker Nodes), `Pod`, `Deployment`, `Service` (ClusterIP, NodePort, LoadBalancer), `Ingress`, `ConfigMap`, `Secret` и самовъзстановяване (Self-Healing).


### 6. Cloud Платформи — AWS & Azure *(Планирано разширение)*
*Обхваща:* Изчислителни услуги, обектни хранилища, управлявани бази данни и сигурност.


---

[⬅️ Назад към Инженерната Библиотека (01-Theory-Notes)](../README.md) | [🏠 Начало](../../README.md) | [▶️ Започни от Системен Дизайн и Софтуерна Архитектура](System-Design-And-Software-Architecture/README.md)

© 2026 Dev-Library / ☁️ 06. Облачна Инфраструктура, DevOps и Системна Архитектура
