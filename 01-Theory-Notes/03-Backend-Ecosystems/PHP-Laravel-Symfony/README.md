[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-Module-01-PHP-Fundamentals/README.md)

---

# 🐘 PHP, Laravel & Symfony (Пълен Архитектурен Справочник)

Цялостна учебна и инженерна пътека по **модерен PHP 8.3+**, **ORM слоеве (Eloquent & Doctrine ORM)**, **Laravel 11+** и **Symfony 7+**. Всяка тема съпоставя директно подхода в **Laravel** срещу **Symfony**, придружена от чист продукционен код, архитектурни диаграми, unit тестове и инженерни капани.

---

## 🧭 Модулна структура

### 📦 Module 01: PHP 8.3+ Fundamentals & Modern Type System
* **01-00. Intro & PHP 8.3+ Architecture Roadmap**
* **01-01. Strict Types, Union/Intersection Types & `match`** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **01-02. Arrays, Collections & Iterators (`Generator`, `yield`)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **01-03. Strings, Regex, Dates (`DateTimeImmutable`) & JSON** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **01-04. Functions, Closures, Arrow Functions & First-Class Callables** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **01-05. Error Handling, Custom Exceptions & `Throwable` Hierarchy** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)

### 📦 Module 02: Modern OOP, Composer & PSR Standards
* **02-00. Intro to Modern PHP OOP**
* **02-01. Classes, `readonly` Properties, Constructors & Magic Methods** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **02-02. Inheritance, Interfaces, Traits & Enums (`BackedEnum`)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **02-03. Attributes (`#[Attribute]`), Reflection & Metaprogramming** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **02-04. SOLID Principles & Design Patterns in PHP** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **02-05. Composer, Autoloading (PSR-4) & PSR Standards (PSR-7, PSR-11, PSR-15)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)

### 📦 Module 03: Persistence & ORM (Eloquent vs. Doctrine ORM)
* **03-00. Active Record (Eloquent) vs. Data Mapper (Doctrine)**
* **03-01. Models/Entities, Casting, Value Objects & Constraints** (`-00 Теория` | `-01 Eloquent` | `-02 Doctrine`)
* **03-02. Schema Migrations, Seeders & Factories** (`-00 Теория` | `-01 Eloquent` | `-02 Doctrine`)
* **03-03. Query Builder, Scopes, DQL & Criteria** (`-00 Теория` | `-01 Eloquent` | `-02 Doctrine`)
* **03-04. Relationships (1:1, 1:N, M:N, Polymorphic)** (`-00 Теория` | `-01 Eloquent` | `-02 Doctrine`)
* **03-05. Eager Loading (`with()`), JOINs & Eliminating N+1** (`-00 Теория` | `-01 Eloquent` | `-02 Doctrine`)
* **03-06. ACID Transactions, Optimistic/Pessimistic Locking & Raw SQL** (`-00 Теория` | `-01 Eloquent` | `-02 Doctrine`)

### 📦 Module 04: Laravel 11+ Full-Stack & API Architecture
* **04-00. Intro & Laravel Request Lifecycle (Service Container)**
* **04-01. Routing, Controllers, Form Requests & Validation** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **04-02. Blade Templates, Vite & Frontend Integration** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **04-03. Middlewares, Service Providers & Facades** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **04-04. Authentication & Authorization (Sanctum, Passport, Gates & Policies)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **04-05. REST APIs, API Resources, Rate Limiting & RFC 9457 Errors** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **04-06. Events, Listeners, Queues, Horizon & Task Scheduling** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)

### 📦 Module 05: Symfony 7+ Enterprise Architecture
* **05-00. Intro & Symfony HttpKernel Lifecycle**
* **05-01. Dependency Injection Container, Autowiring & Services** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **05-02. Routing, Attributes, DTO Mapping (`#[MapRequestPayload]`) & Validator** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **05-03. Twig Templating, Forms & Security Component (Voters, Firewalls)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **05-04. EventDispatcher, Middleware & HTTP Client** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **05-05. Symfony Messenger (Async Buses, Transports, Retry & Dead Letter)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)

### 📦 Module 06: Testing, Async Runtimes & Production Deployment
* **06-00. Intro to PHP Quality & Production Engineering**
* **06-01. Automated Testing (`PHPUnit` & `Pest` — Feature, Unit, Mocking)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **06-02. Static Analysis & Code Quality (PHPStan Level 9, Psalm, Pint/CS-Fixer)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **06-03. High-Performance Runtimes (PHP-FPM, OPcache, JIT, Laravel Octane, FrankenPHP & RoadRunner)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)
* **06-04. Production Deployment (Nginx, Supervisor, Redis, Docker & Zero-Downtime)** (`-00 Теория` | `-01 Syntax & Cheat Sheet`)

---

## 🛠 Инженерни справочници за целия PHP стек

* **03-96. Performance & Optimizations** — OPcache настройки, пестене на памет с генератори (`yield`), избягване на N+1, Redis кеширане и worker-базирани runtimes (Octane / FrankenPHP).
* **03-97. Category Cheat Sheet & Екосистема** — Бърза справка по типове, Eloquent/Doctrine методи, Artisan vs. `bin/console` команди и ключови пакети (`guzzle`, `monolog`, `phpstan`, `pest`, `spatie/*`).
* **03-98. Common Errors, Edge Cases & Fixes** — Диагностика на `TypeError`, `MassAssignmentException`, `LazyInitializationException`, капани със strict comparisons (`===`), `DateTime` мутации и float прецизност.
* **03-99. Interview Q&A, Скрити Капани & Debugging** — Архитектурни въпроси (FPM vs. Swoole/FrankenPHP, Service Container, Active Record vs. Data Mapper, Garbage Collection) и дебъгване с Xdebug, Laravel Telescope и Symfony Profiler.

---

[⬅️ Предишна](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-Module-01-PHP-Fundamentals/README.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
