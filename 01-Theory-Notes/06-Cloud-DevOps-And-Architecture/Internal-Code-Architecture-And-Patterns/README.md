[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Вътрешна архитектура на кода](00-Intro-Internal-Code-Architecture.md)

---

# 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони (`Internal-Code-Architecture-And-Patterns/`)

> **Резюме на модула:** Практическо ръководство за проектиране на чист, тестваем и устойчив на промени код на ниво приложение. Разглежда прехода от класическата трислойна архитектура към **Clean Architecture**, **Onion** и **Hexagonal (Ports & Adapters)**, прилагането на **SOLID принципите**, тактическите шаблони на **Domain-Driven Design (DDD)** и разделянето на операциите чрез **CQRS & MediatR** с реални примери на **C# / ASP.NET Core**.

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Вътрешна Архитектура на Кода: От „Спагети Код“ до Clean Architecture](00-Intro-Internal-Code-Architecture.md)** — Защо традиционният N-Tier модел води до силна обвързаност (Tight Coupling) и как **Dependency Inversion** обръща посоката на зависимостите.

### Лекции (Теория + Подробно Коментиран C# Синтаксис)
1. **SOLID Принципи в Реалния Код**
   * [01-00. Теория & Архитектурно Значение](01-00-SOLID-Principles.md)
   * [01-01. Синтаксис & Код с Обяснения (C# / ASP.NET Core)](01-01-Syntax-SOLID-Principles.md)
2. **Clean Architecture, Onion & Hexagonal (Ports & Adapters)**
   * [02-00. Теория & Правило на Зависимостите (Dependency Rule)](02-00-Clean-Onion-Hexagonal-Architecture.md)
   * [02-01. Синтаксис & Структура на ASP.NET Core Solution (`Domain`, `Application`, `Infrastructure`, `WebApi`)](02-01-Syntax-Clean-Architecture-ASPNET.md)
3. **Domain-Driven Design (DDD) — Тактически Шаблони**
   * [03-00. Теория: Entities, Value Objects, Aggregates & Domain Events](03-00-Domain-Driven-Design-DDD.md)
   * [03-01. Синтаксис & Код с Обяснения (Rich Domain Model в C#)](03-01-Syntax-Domain-Driven-Design-DDD.md)
4. **CQRS, MediatR & Outbox Pattern**
   * [04-00. Теория: Разделяне на Commands и Queries](04-00-CQRS-And-MediatR.md)
   * [04-01. Синтаксис & Код с Обяснения (Command/Query Handlers & Pipeline Behaviors)](04-01-Syntax-CQRS-And-MediatR.md)

### Инженерни Справочници (96–99)
* **[96. Enterprise Design Patterns (Strategy, Factory, Decorator, Repository & Unit of Work)](96-Enterprise-Design-Patterns.md)** — Готови C# шаблони за решаване на ежедневни архитектурни задачи.
* **[97. Вътрешна Архитектура — Cheat Sheet](97-Category-Cheat-Sheet.md)** — Бърза матрица кой слой какви референции има право да държи, DDD строителни блокчета и SOLID правила.
* **[98. Common Errors, Anti-Patterns & Fixes](98-Common-Errors-Anti-Patterns-And-Fixes.md)** — Anemic Domain Model, изтичане на EF Core типове в Domain слоя, God Services и циклични зависимости.
* **[99. Interview Q&A, Скрити Капани & Refactoring](99-Interview-QA-Traps-And-Refactoring.md)** — Въпроси за Senior / Mid интервюта по архитектура на кода и техники за рефакторинг на стар код.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Вътрешна архитектура на кода](00-Intro-Internal-Code-Architecture.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
