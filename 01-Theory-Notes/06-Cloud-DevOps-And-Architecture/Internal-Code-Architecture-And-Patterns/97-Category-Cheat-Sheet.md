[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 96. Enterprise Design Patterns](96-Enterprise-Design-Patterns.md) | [➡️ Следваща: 98. Common Errors, Anti-Patterns & Fixes](98-Common-Errors-Anti-Patterns-And-Fixes.md)

---

# 📋 97. Вътрешна Архитектура — Cheat Sheet

> **Резюме:** Бърза справочна таблица за ежедневно проектиране: кой слой от Clean Architecture на кого има право да се позовава, бърза проверка на **SOLID** и кога да изберете **Entity**, **Value Object** или **Domain Event**.

---

## 1. Матрица на Зависимостите в Clean Architecture

| От Слой $\downarrow$ \ Към Слой $\rightarrow$ | `Domain` | `Application` | `Infrastructure` | `WebApi` |
| :--- | :---: | :---: | :---: | :---: |
| **`Domain`** | — | ❌ Не | ❌ Не | ❌ Не |
| **`Application`** | ✅ **Да** | — | ❌ Не | ❌ Не |
| **`Infrastructure`** | ✅ *(чрез Application)* | ✅ **Да** | — | ❌ Не |
| **`WebApi`** | ✅ *(чрез Application)* | ✅ **Да** | ✅ *(само за DI)* | — |

---

## 2. DDD Строителни Блокчета (Кое Кога да Ползвам?)

* **Entity (`class Order`):** Има уникално `Id`, променя състоянието си, сравнява се по `Id`.
* **Value Object (`record Money`):** Няма `Id`, **непроменяем (Immutable)**, сравнява се по стойност, валидира се в конструктора.
* **Aggregate Root (`class Order`):** Главен родител на група обекти; единственият, който има собствено `IRepository`.
* **Domain Event (`record OrderPlacedEvent`):** Факт в минало време; уведомява други части на системата без силна обвързаност.

---

## 3. SOLID Бърз Одит Преди Code Review

* **S (Single Responsibility):** Мога ли да опиша какво прави този клас с едно просто изречение без думата „И“?
* **O (Open/Closed):** Ако утре добавим нов тип плащане/известие, ще трябва ли да редактирам съществуващ `if/switch`?
* **L (Liskov Substitution):** Има ли метод, който хвърля `NotImplementedException`?
* **I (Interface Segregation):** Имплементира ли класът методи от интерфейс, които въобще не му трябват?
* **D (Dependency Inversion):** Виждам ли `new SqlConnection()` или `new HttpClient()` директно вътре в бизнес логиката?

---

## 4. CQRS Бързо Правило

* **Command (`IRequest<TResult>`):** Променя данни (`Create`, `Update`, `Cancel`). Минава през **Domain модела** и се валидира строго.
* **Query (`IRequest<TDto>`):** Само чете данни (`GetById`, `Search`). Не променя нищо, връща плосък **DTO** обект с `.AsNoTracking()`.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🧩 Вътрешна Архитектура на Кода](README.md) | [⬅️ Предишна: 96. Enterprise Design Patterns](96-Enterprise-Design-Patterns.md) | [➡️ Следваща: 98. Common Errors, Anti-Patterns & Fixes](98-Common-Errors-Anti-Patterns-And-Fixes.md)

© 2026 Dev-Library / 🧩 Вътрешна Архитектура на Кода и Софтуерни Шаблони
