[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](00-00-REST-And-GraphQL-Theory.md)

---

# 🌐 REST API & GraphQL (Multi-Language Backend Atlas)

**Резюме:** Пълен продукционен справочник за проектиране, валидация, защита и оптимизация на **RESTful API** и **GraphQL** сървиси в **5 бекенд екосистеми**. Включва **обща архитектурна теория (`00-00`)** и изолирани практически модули за **Python (FastAPI & Strawberry)**, **C# (ASP.NET Core & HotChocolate)**, **JavaScript (Node.js & Apollo)**, **Java (Spring Boot & Spring for GraphQL)** и **PHP (Laravel & Lighthouse)**.

---

## 🧭 Структура на Модула

| Папка / Файл | Език / Фреймуърк | Основен фокус |
| :--- | :--- | :--- |
| **`00-00-REST-And-GraphQL-Theory.md`** | 📖 **Архитектура и Концепции** | REST (Richardson Maturity), GraphQL Schema, N+1 и DataLoader, HTTP статуси, Auth & Versioning |
| **[`01-Python/`](01-Python/README.md)** | 🐍 **Python 3.11+** (FastAPI, Pydantic v2, Strawberry) | Async endpoints, Dependency Injection, OpenAPI, DataLoader |
| **[`02-CSharp/`](02-CSharp/README.md)** | 🟣 **C# / .NET 8+** (ASP.NET Core, HotChocolate) | Minimal APIs, RFC 9457 ProblemDetails, FluentValidation, Projections |
| **[`03-JavaScript/`](03-JavaScript/README.md)** | 🟡 **Node.js 20+** (Fastify / Express, Zod, Apollo Server 4) | Middleware pipelines, Schema validation, Context & DataLoader |
| **[`04-Java/`](04-Java/README.md)** | ☕ **Java 21+** (Spring Boot 3+, Spring for GraphQL) | Bean Validation, `@ControllerAdvice`, `@BatchMapping` срещу N+1 |
| **[`05-PHP-Laravel/`](05-PHP-Laravel/README.md)** | 🐘 **PHP 8.3+ / Laravel 11+** (API Resources, Lighthouse) | FormRequest, Sanctum, Eloquent Eager Loading (`with()`), Rate Limiting |

---

## 📚 Съдържание по Направления

### 00. Теоретична и Архитектурна Основа
* **[00-00. REST API & GraphQL — Архитектура, Протоколи и Компромиси](00-00-REST-And-GraphQL-Theory.md)**
  * *Обхваща:* Кога да изберем REST срещу GraphQL, идемпотентност на HTTP методите, RFC 9457 стандартизирани грешки, пагинация (Cursor vs. Offset), решаване на N+1 проблема чрез DataLoader, сигурност (JWT, Rate Limiting, Query Depth Limiting).

### 01. Python Екосистема (`01-Python/`)
* **[01-01. REST API с FastAPI & Pydantic v2](01-Python/01-01-FastAPI-REST-Production.md)** — Типизирани схеми, Dependency Injection, глобален exception handling, async SQLAlchemy и `pytest` тестове.
* **[01-02. GraphQL с Strawberry & DataLoader](01-Python/01-02-Python-GraphQL-Strawberry.md)** — Code-first типове, Queries, Mutations, batch зареждане срещу N+1 и защита от дълбоки заявки.

### 02. C# / .NET Екосистема (`02-CSharp/`)
* **[02-01. REST API с ASP.NET Core 8+ (Minimal APIs & Controllers)](02-CSharp/02-01-ASPNET-Core-REST-Production.md)** — TypedResults, `IExceptionHandler` с ProblemDetails, FluentValidation, Rate Limiting и `WebApplicationFactory` тестове.
* **[02-02. GraphQL с HotChocolate](02-CSharp/02-02-CSharp-GraphQL-HotChocolate.md)** — Schema-first и Annotation-based типове, DataLoaders, автоматични EF Core проекции, филтриране и сортиране.

### 03. JavaScript / Node.js Екосистема (`03-JavaScript/`)
* **[03-01. REST API с Fastify / Express & Zod](03-JavaScript/03-01-NodeJS-REST-Production.md)** — Валидация на входни данни, централизиран error middleware, JWT/RBAC защита и `node:test` интеграционни тестове.
* **[03-02. GraphQL с Apollo Server 4](03-JavaScript/03-02-NodeJS-GraphQL-Apollo.md)** — SDL схеми, Resolvers, Context, per-request `DataLoader` инстанции и форматиране на грешки.

### 04. Java Екосистема (`04-Java/`)
* **[04-01. REST API със Spring Boot 3+ Web](04-Java/04-01-Spring-Boot-REST-Production.md)** — Java Records DTOs, Jakarta Validation, `@RestControllerAdvice` с `ProblemDetail`, Spring Security и `MockMvc` тестове.
* **[04-02. GraphQL със Spring for GraphQL](04-Java/04-02-Java-Spring-GraphQL.md)** — `@QueryMapping`, `@MutationMapping`, `@BatchMapping` за елиминиране на N+1 и `GraphQlTester` тестове.

### 05. PHP / Laravel Екосистема (`05-PHP-Laravel/`)
* **[05-01. REST API с Laravel 11+ & API Resources](05-PHP-Laravel/05-01-Laravel-REST-API-Production.md)** — `FormRequest` валидация, Eloquent `JsonResource` трансформации, Laravel Sanctum автентикация, предотвратяване на N+1 и Pest/PHPUnit тестове.
* **[05-02. GraphQL с Laravel Lighthouse](05-PHP-Laravel/05-02-Laravel-GraphQL-Lighthouse.md)** — Schema-driven разработка с директиви (`@all`, `@find`, `@create`, `@with`, `@guard`), пагинация и защита на заявките.

---

[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](00-00-REST-And-GraphQL-Theory.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
