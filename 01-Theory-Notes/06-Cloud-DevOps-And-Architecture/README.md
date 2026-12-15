[⬅️ Назад към Инженерната Библиотека (01-Theory-Notes)](../README.md) | [🏠 Начало](../../README.md) | [▶️ Започни от Системен Дизайн и Софтуерна Архитектура](System-Design-And-Software-Architecture/README.md)

---

# ☁️ 06. Облачна Инфраструктура, DevOps и Системна Архитектура

Добре дошли в **Домейн 06** на **Dev-Library**. Този сектор обхваща проектирането на високомащабируеми разпределени системи (**System Design**), вътрешната архитектура на кода, контейнеризация и оркестрация (**Docker & Kubernetes**), облачни платформи (**AWS & Microsoft Azure**), инфраструктура като код (**Terraform**), **CI/CD** автоматизация, многоплатформен **Cloud SDK Atlas** и техническа оптимизация за търсачки (**Technical SEO & Core Web Vitals**).

---

## 🧭 Карта на Подмодулите

### 1. [System Design & Software Architecture](System-Design-And-Software-Architecture/README.md) (`System-Design-And-Software-Architecture/`)
*Обхваща:* Архитектурни стилове (Монолит, Модулен Монолит, Микросървиси, Event-Driven), хоризонтално скалиране и Load Balancing, CAP теорема, Sharding/Replication на бази данни и архитектурни чертежи.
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

### 3. [Docker & Контейнеризация](Docker-Containerization/README.md) (`Docker-Containerization/`)
*Обхваща:* Контейнери срещу виртуални машини, Images и Layers, оптимизирани Multi-stage `Dockerfile` за ASP.NET Core и Node.js, мрежи, томове (Volumes), мулти-контейнерни среди с `docker-compose.yml` и справочници за дебъгване.

### 4. [Kubernetes Оркестрация](Kubernetes-Orchestration/README.md) (`Kubernetes-Orchestration/`)
*Обхваща:* Архитектура на Kubernetes клъстера (Control Plane и Worker Nodes), `Pod`, `Deployment`, `StatefulSet`, `Service` (ClusterIP, NodePort, LoadBalancer), `Ingress`, `ConfigMap`, `Secret`, самовъзстановяване (Self-Healing) и справочници.

### 5. [CI/CD & GitHub Actions](CI-CD-And-GitHub-Actions/README.md) (`CI-CD-And-GitHub-Actions/`)
*Обхваща:* Автоматизирани Build, Test и Deploy процеси, Workflows, Jobs, Steps, Matrix стратегии, Secrets & OIDC автентикация към облака, кеширане на зависимости и справочници за дебъгване.

### 6. [Amazon Web Services (AWS)](Amazon-AWS/README.md) (`Amazon-AWS/`)
*Обхваща:* Основни изчислителни услуги (EC2, ECS, Lambda), мрежова архитектура (VPC, Subnets, Security Groups, ALB), хранилища и бази данни (S3, RDS, DynamoDB), IAM сигурност, Well-Architected Framework и инженерни справочници (`94`–`99`).

### 7. [Microsoft Azure](Microsoft-Azure/README.md) (`Microsoft-Azure/`)
*Обхваща:* Azure йерархия и Resource Manager, Entra ID & Managed Identities, Compute (App Service, Azure Functions, AKS), Storage Accounts, Azure SQL / Cosmos DB, Virtual Networks и инженерни справочници.

### 8. [Terraform & Infrastructure as Code (IaC)](Terraform-IaC/README.md) (`Terraform-IaC/`)
*Обхваща:* Декларативна инфраструктура с HCL, ресурси и променливи в AWS и Azure, управление на `terraform.tfstate` и Remote Backends (S3 + DynamoDB / Azure Blob), преизползваеми модули, Drift Detection и инженерни справочници (`94`–`99`).

### 9. [☁️ Cloud SDK Multi-Language Atlas (Python, C#, JavaScript & Java)](Cloud-SDK-Multi-Language-Atlas/README.md) (`Cloud-SDK-Multi-Language-Atlas/`)
*Обхваща:* Продукционни имплементации и Cheat Sheets на **Python**, **C#**, **JavaScript (Node.js)** и **Java** за работа с **AWS** и **Azure** услуги от код:
* **00 – 02:** Credential Chains, Object Storage (S3 & Blob Storage), Message Queues (SQS & Service Bus).
* **03 – 05:** Secrets Management (Secrets Manager & Key Vault), Serverless Functions, NoSQL (DynamoDB & Cosmos DB).
* **06 – 10:** Pub/Sub (SNS/EventBridge & Event Grid), IAM/STS & Entra ID, Observability, Redis Caching, Relational Databases & IAM Auth.
* **94 – 99:** Инженерни справочници за пакети, автентикация, Retries, Connection Lifecycle и локални емулатори.

### 10. [Technical SEO, GEO & Core Web Vitals](Technical-SEO-And-Web-Vitals/README.md) (`Technical-SEO-And-Web-Vitals/`)
*Обхваща:* Индексиране от търсачки и AI ботове, структурирани данни (`Schema.org`) и показатели за уеб производителност.
1. **[03-01-00. Technical SEO, GEO & Meta Tags](Technical-SEO-And-Web-Vitals/03-01-00-Technical-SEO-GEO-And-Meta-Tags.md):** Архитектура на обхождането.
2. **[03-01-01. SEO & Schema.org Синтаксис](Technical-SEO-And-Web-Vitals/03-01-01-Syntax-SEO-And-Schema-Org.md):** Готови шаблони за мета тагове и карти на сайта.

---

[⬅️ Назад към Инженерната Библиотека (01-Theory-Notes)](../README.md) | [🏠 Начало](../../README.md) | [▶️ Започни от Системен Дизайн и Софтуерна Архитектура](System-Design-And-Software-Architecture/README.md)

© 2026 Dev-Library / ☁️ 06. Облачна Инфраструктура, DevOps и Системна Архитектура
