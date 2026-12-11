[🌐 Домейн: ☁️ 06. Облак, DevOps и Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [▶️ Започни от 🧭 Съдържание на темата](00-00-Intro-Cloud-SDK-Architecture.md)

---

# ☁️ Cloud SDK Multi-Language Atlas (Python, C#, JavaScript & Java)

> **Резюме на модула:** Самостоятелен многоплатформен атлас за работа с облачни услуги (**AWS** и **Microsoft Azure**) от код. Всяка тема съдържа обща теоретична и визуална основа (`-00`), последвана от чисти продукционни имплементации и Cheat Sheets на **🐍 Python**, **🟣 C#**, **🟡 JavaScript (Node.js)** и **☕ Java**.

---

## 🧭 Съдържание на Модула

* **[00-00. Intro & Cloud SDK Architecture (Credential Chains, Async I/O & Retries)](00-00-Intro-Cloud-SDK-Architecture.md)**

* **01. Object Storage (Amazon S3 & Azure Blob Storage — Upload, Download & Pre-Signed URLs)**
  * [📄 01-00. Теория, Buckets vs Containers, Pre-Signed / SAS URLs & Капани](01-00-Object-Storage-Theory.md)
  * [🐍 01-01. Python Имплементация (`boto3` & `azure-storage-blob`) & Cheat Sheet](01-01-Object-Storage-Python.md)
  * [🟣 01-02. C# Имплементация (`AWSSDK.S3` & `Azure.Storage.Blobs`) & Cheat Sheet](01-02-Object-Storage-CSharp.md)
  * [🟡 01-03. JavaScript Имплементация (`@aws-sdk/client-s3` & `@azure/storage-blob`) & Cheat Sheet](01-03-Object-Storage-JavaScript.md)
  * [☕ 01-04. Java Имплементация (`software.amazon.awssdk:s3` & `azure-storage-blob`) & Cheat Sheet](01-04-Object-Storage-Java.md)

* **02. Message Queues (Amazon SQS & Azure Service Bus — Producer & Consumer Workers)**
  * [📄 02-00. Теория, Pub/Sub vs Queue, Visibility Timeout & Dead-Letter Queues](02-00-Message-Queues-Theory.md)
  * [🐍 02-01. Python Имплементация & Cheat Sheet](02-01-Message-Queues-Python.md)
  * [🟣 02-02. C# Имплементация & Cheat Sheet](02-02-Message-Queues-CSharp.md)
  * [🟡 02-03. JavaScript Имплементация & Cheat Sheet](02-03-Message-Queues-JavaScript.md)
  * [☕ 02-04. Java Имплементация & Cheat Sheet](02-04-Message-Queues-Java.md)

* **03. Secrets Management (AWS Secrets Manager & Azure Key Vault)**
  * [📄 03-00. Теория, IAM Roles / Managed Identity, Ротация & Кеширане на Тайни](03-00-Secrets-Management-Theory.md)
  * [🐍 03-01. Python Имплементация & Cheat Sheet](03-01-Secrets-Management-Python.md)
  * [🟣 03-02. C# Имплементация & Cheat Sheet](03-02-Secrets-Management-CSharp.md)
  * [🟡 03-03. JavaScript Имплементация & Cheat Sheet](03-03-Secrets-Management-JavaScript.md)
  * [☕ 03-04. Java Имплементация & Cheat Sheet](03-04-Secrets-Management-Java.md)

* **04. Serverless Functions (AWS Lambda & Azure Functions — HTTP & Event Triggers)**
  * [📄 04-00. Теория, Cold Starts, Execution Context & Stateless Дизайн](04-00-Serverless-Functions-Theory.md)
  * [🐍 04-01. Python Имплементация & Cheat Sheet](04-01-Serverless-Functions-Python.md)
  * [🟣 04-02. C# Имплементация & Cheat Sheet](04-02-Serverless-Functions-CSharp.md)
  * [🟡 04-03. JavaScript Имплементация & Cheat Sheet](04-03-Serverless-Functions-JavaScript.md)
  * [☕ 04-04. Java Имплементация & Cheat Sheet](04-04-Serverless-Functions-Java.md)

* **05. Cloud NoSQL Databases (Amazon DynamoDB & Azure Cosmos DB)**
  * [📄 05-00. Теория, Partition Keys, Throughput & Single-Digit Latency](05-00-Cloud-NoSQL-Theory.md)
  * [🐍 05-01. Python Имплементация & Cheat Sheet](05-01-Cloud-NoSQL-Python.md)
  * [🟣 05-02. C# Имплементация & Cheat Sheet](05-02-Cloud-NoSQL-CSharp.md)
  * [🟡 05-03. JavaScript Имплементация & Cheat Sheet](05-03-Cloud-NoSQL-JavaScript.md)
  * [☕ 05-04. Java Имплементация & Cheat Sheet](05-04-Cloud-NoSQL-Java.md)

* **06. Pub/Sub & Event Routing (`SNS` / `EventBridge` и `Event Grid`)** — включва теория за Fan-out и CloudEvents (`06-00`), както и 4 езикови реализации (`06-01` до `06-04`):
  * 📄 [06-00: Pub/Sub & Event Routing (Теория и Архитектура)](06-00-PubSub-Event-Routing-Theory.md)
  * 🐍 [06-01: Pub/Sub & Event Routing — Python SDK](06-01-PubSub-Event-Routing-Python.md)
  * 🟣 [06-02: Pub/Sub & Event Routing — C# (.NET) SDK](06-02-PubSub-Event-Routing-CSharp.md)
  * 🟡 [06-03: Pub/Sub & Event Routing — JavaScript (Node.js) SDK](06-03-PubSub-Event-Routing-JavaScript.md)
  * ☕ [06-04: Pub/Sub & Event Routing — Java SDK](06-04-PubSub-Event-Routing-Java.md)

* **07. Identity & Access Management (`IAM` / `STS` и `Entra ID`)** — покрива временни токени и AssumeRole (`07-00`), последвани от скриптове на четирите езика (`07-01` до `07-04`):
  * 📄 [07-00: Identity & Access Management (Теория и Архитектура)](07-00-Identity-Access-Management-Theory.md)
  * 🐍 [07-01: Identity & Access Management — Python SDK](07-01-Identity-Access-Management-Python.md)
  * 🟣 [07-02: Identity & Access Management — C# (.NET) SDK](07-02-Identity-Access-Management-CSharp.md)
  * 🟡 [07-03: Identity & Access Management — JavaScript (Node.js) SDK](07-03-Identity-Access-Management-JavaScript.md)
  * ☕ [07-04: Identity & Access Management — Java SDK](07-04-Identity-Access-Management-Java.md)

* **08. Observability & Telemetry (`CloudWatch` и `Azure Monitor`)** — разглежда структурирани логове, персонализирани метрики и OpenTelemetry (`08-00` до `08-04`):
  * 📄 [08-00: Observability & Telemetry (Теория и Архитектура)](08-00-Observability-Telemetry-Theory.md)
  * 🐍 [08-01: Observability & Telemetry — Python SDK](08-01-Observability-Telemetry-Python.md)
  * 🟣 [08-02: Observability & Telemetry — C# (.NET) SDK](08-02-Observability-Telemetry-CSharp.md)
  * 🟡 [08-03: Observability & Telemetry — JavaScript (Node.js) SDK](08-03-Observability-Telemetry-JavaScript.md)
  * ☕ [08-04: Observability & Telemetry — Java SDK](08-04-Observability-Telemetry-Java.md)

* **09. Caching & In-Memory Stores (`ElastiCache` и `Azure Cache for Redis`)** — обхваща шаблона Cache-Aside, TLS и Entra ID автентикация (`09-00` до `09-04`):
  * 📄 [09-00: Caching & In-Memory Stores (Теория и Архитектура)](09-00-Caching-InMemory-Stores-Theory.md)
  * 🐍 [09-01: Caching & In-Memory Stores — Python SDK](09-01-Caching-InMemory-Stores-Python.md)
  * 🟣 [09-02: Caching & In-Memory Stores — C# (.NET) SDK](09-02-Caching-InMemory-Stores-CSharp.md)
  * 🟡 [09-03: Caching & In-Memory Stores — JavaScript (Node.js) SDK](09-03-Caching-InMemory-Stores-JavaScript.md)
  * ☕ [09-04: Caching & In-Memory Stores — Java SDK](09-04-Caching-InMemory-Stores-Java.md)

* **10. Relational Databases & IAM Auth (`Amazon RDS` и `Azure SQL / PostgreSQL`)** — представя безпаролна автентикация с временни токени и Connection Pooling (`10-00` до `10-04`):
  * 📄 [10-00: Relational Databases & IAM Auth (Теория и Архитектура)](10-00-Relational-Databases-IAM-Auth-Theory.md)
  * 🐍 [10-01: Relational Databases & IAM Auth — Python SDK](10-01-Relational-Databases-IAM-Auth-Python.md)
  * 🟣 [10-02: Relational Databases & IAM Auth — C# (.NET) SDK](10-02-Relational-Databases-IAM-Auth-CSharp.md)
  * 🟡 [10-03: Relational Databases & IAM Auth — JavaScript (Node.js) SDK](10-03-Relational-Databases-IAM-Auth-JavaScript.md)
  * ☕ [10-04: Relational Databases & IAM Auth — Java SDK](10-04-Relational-Databases-IAM-Auth-Java.md)

---

## 🗂️ Инженерни справочници (94 – 99)

* 📦 [94: Cloud SDK Packages & Dependencies Matrix](94-Cloud-SDK-Packages-And-Dependencies-Matrix.md) — пълна таблица с официалните модули (`pip`, `NuGet`, `npm`, `Maven`) и BOM конфигурации.
* 🔐 [95: Authentication & Credential Chains Reference](95-Authentication-And-Credential-Chains-Reference.md) — ред на търсене на идентификационни данни, OIDC / Managed Identity и променливи на средата.
* 🔄 [96: Error Handling, Retries & Resilience](96-Error-Handling-Retries-And-Resilience.md) — класификация на грешки, Throttling, Exponential Backoff + Jitter и идемпотентност.
* 🚀 [97: Performance & Connection Lifecycle](97-Performance-And-Connection-Lifecycle.md) — Singleton клиенти, Connection Pooling, Batching и Long Polling оптимизации.
* 🧪 [98: Local Emulators & Testing Guide](98-Local-Emulators-And-Testing-Guide.md) — локално тестване и CI/CD без разходи чрез LocalStack, Azurite и Docker.
* ✅ [99: Multi-Cloud SDK Architecture Checklist](99-Multi-Cloud-SDK-Architecture-Checklist.md) — финален чеклист за сигурност, производителност и готовност за продукция.

---

[🌐 Домейн: ☁️ 06. Облак, DevOps и Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [▶️ Започни от 🧭 Съдържание на темата](00-00-Intro-Cloud-SDK-Architecture.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas (Python, C#, JavaScript & Java)
