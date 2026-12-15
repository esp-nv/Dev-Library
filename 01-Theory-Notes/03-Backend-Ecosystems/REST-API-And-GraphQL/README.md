[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](00-00-REST-And-GraphQL-Intro.md)

---

# 🌐 REST API & GraphQL (Multi-Language Backend Atlas)

**Резюме:** Пълен инженерен справочник за проектиране, валидация, защита и оптимизация на **RESTful API** и **GraphQL** сървиси в **5 индустриални бекенд екосистеми**. Всяка тема съдържа **теоретична и архитектурна основа (`-00`)**, последвана от продукционни имплементации и изолирани unit тестове на **Python 3.11+ (`-01`)**, **C# / .NET 8+ (`-02`)**, **JavaScript / Node.js 20+ (`-03`)**, **Java 21+ (`-04`)** и **PHP 8.3+ / Laravel 11+ (`-05`)**.

---

## 🧭 Структура на Поредицата

- **`-00` — 📖 Теория и Архитектура:** Протоколи, диаграми, RFC 9457, N+1 и архитектурни компромиси.
- **`-01` — 🐍 Python 3.11+ (`pytest`):** `dataclasses`, `typing`, Pydantic v2, FastAPI и Strawberry.
- **`-02` — 🔷 C# / .NET 8+ (`xUnit`):** `record` типове, ProblemDetails, Minimal APIs и HotChocolate.
- **`-03` — 🟨 JavaScript / Node.js 20+ (`node:test`):** Чист ESM, Zod, Fastify и Apollo Server 4.
- **`-04` — ☕ Java 21+ (`JUnit 5`):** `record` класове, `sealed` интерфейси, Spring Boot 3+ и Spring for GraphQL.
- **`-05` — 🐘 PHP 8.3+ / Laravel 11+ (`Pest / PHPUnit`):** `readonly` DTOs, FormRequest, API Resources и Lighthouse.

---

## 📚 Каталог на Темите

### 00. Въведение в REST API & GraphQL Architecture
* *Обхват:* Сравнение REST срещу GraphQL, идемпотентност на HTTP методите, стандарти на атласа и пътна карта.
* [📖 00-00 Въведение](00-00-REST-And-GraphQL-Intro.md)

### 01. RESTful API Design, Validation, RFC 9457 & Rate Limiting
* *Обхват:* Ресурсно моделиране, входна валидация, RFC 9457 Problem Details, Cursor/Offset пагинация, Idempotency Keys и Token Bucket Rate Limiting.
* [📖 01-00 Теория](01-00-RESTful-API-Design-And-Production.md) | [🐍 01-01 Python](01-01-RESTful-API-Design-And-Production-Python.md) | [🔷 01-02 C#](01-02-RESTful-API-Design-And-Production-CSharp.md) | [🟨 01-03 JavaScript](01-03-RESTful-API-Design-And-Production-JavaScript.md) | [☕ 01-04 Java](01-04-RESTful-API-Design-And-Production-Java.md) | [🐘 01-05 PHP-Laravel](01-05-RESTful-API-Design-And-Production-PHP-Laravel.md)

### 02. GraphQL Schema, Resolvers, Batching (DataLoader) & Query Protection
* *Обхват:* Schema-first срещу Code-first, Queries & Mutations, решаване на N+1 проблема чрез Batching DataLoader, Query Depth & Complexity Limiting.
* [📖 02-00 Теория](02-00-GraphQL-Schema-DataLoader-And-Protection.md) | [🐍 02-01 Python](02-01-GraphQL-Schema-DataLoader-And-Protection-Python.md) | [🔷 02-02 C#](02-02-GraphQL-Schema-DataLoader-And-Protection-CSharp.md) | [🟨 02-03 JavaScript](02-03-GraphQL-Schema-DataLoader-And-Protection-JavaScript.md) | [☕ 02-04 Java](02-04-GraphQL-Schema-DataLoader-And-Protection-Java.md) | [🐘 02-05 PHP-Laravel](02-05-GraphQL-Schema-DataLoader-And-Protection-PHP-Laravel.md)

---

[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](00-00-REST-And-GraphQL-Intro.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
