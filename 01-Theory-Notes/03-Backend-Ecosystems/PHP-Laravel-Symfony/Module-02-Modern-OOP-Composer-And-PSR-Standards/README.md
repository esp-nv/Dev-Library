[⬅️ Module 01 — PHP Fundamentals and Modern Type System](../Module-01-PHP-Fundamentals-And-Modern-Type-System/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ 02-00. Въведение в PHP OOP](02-00-Intro-To-PHP-OOP.md)

---

# 🐘 Module 02 — Modern OOP, Composer and PSR Standards

**Цел:** Обектно-ориентирано проектиране в съвременния PHP — капсулация, наследяване, интерфейси, полиморфизъм, Value Objects, SOLID принципи, Reflection API, DI контейнери и шаблони за дизайн.

## 🧭 Конвенция на файловете
* **`02-XX-00`** — теория (принципи, механизми и архитектурни решения).
* **`02-XX-01`** — синтаксис (готови шаблони и справочници `CheatSheet`).
* **`02-96`–`02-99`** — оптимизации, сборен справочник с библиотеки, чести грешки и въпроси за интервю.

---

## 1. Съдържание на модула

| Файл | Тип | Тема |
| :--- | :--- | :--- |
| [02-00. Intro to PHP OOP](02-00-Intro-To-PHP-OOP.md) | Въведение | Въведение в обектно-ориентирания PHP |
| [02-01-00. Encapsulation, Visibility and Invariants](02-01-00-Encapsulation-Visibility-And-Invariants.md) | Теория (`00`) | Капсулация, видимост и инварианти |
| [02-01-01. Encapsulation, Visibility and Invariants CheatSheet](02-01-01-Encapsulation-Visibility-And-Invariants-CheatSheet.md) | Синтаксис (`01`) | Справочник за капсулация, видимост и инварианти |
| [02-02-00. Inheritance, Final, Abstract and LSB](02-02-00-Inheritance-Final-Abstract-And-LSB.md) | Теория (`00`) | Наследяване, `final`, `abstract` и Late Static Binding |
| [02-02-01. Inheritance, Final, Abstract and LSB CheatSheet](02-02-01-Inheritance-Final-Abstract-And-LSB-CheatSheet.md) | Синтаксис (`01`) | Справочник за наследяване, `final`, `abstract` и LSB |
| [02-03-00. Interfaces, Traits and Conflict Resolution](02-03-00-Interfaces-Traits-And-Conflict-Resolution.md) | Теория (`00`) | Интерфейси, traits и разрешаване на конфликти |
| [02-03-01. Interfaces, Traits and Conflict Resolution CheatSheet](02-03-01-Interfaces-Traits-And-Conflict-Resolution-CheatSheet.md) | Синтаксис (`01`) | Справочник за интерфейси, traits и конфликти |
| [02-04-00. Polymorphism, Variance and Value Objects](02-04-00-Polymorphism-Variance-And-Value-Objects.md) | Теория (`00`) | Полиморфизъм, вариантност и Value Objects |
| [02-04-01. Polymorphism, Variance and Value Objects CheatSheet](02-04-01-Polymorphism-Variance-And-Value-Objects-CheatSheet.md) | Синтаксис (`01`) | Справочник за полиморфизъм, вариантност и Value Objects |
| [02-05-00. SOLID Principles in Modern PHP](02-05-00-SOLID-Principles-In-Modern-PHP.md) | Теория (`00`) | SOLID принципи в съвременния PHP |
| [02-05-01. SOLID Principles in Modern PHP CheatSheet](02-05-01-SOLID-Principles-In-Modern-PHP-CheatSheet.md) | Синтаксис (`01`) | Справочник за SOLID принципи |
| [02-06-00. Magic Methods and Serialization Traps](02-06-00-Magic-Methods-And-Serialization-Traps.md) | Теория (`00`) | Магически методи и капани при сериализация |
| [02-06-01. Magic Methods and Serialization Traps CheatSheet](02-06-01-Magic-Methods-And-Serialization-Traps-CheatSheet.md) | Синтаксис (`01`) | Справочник за магически методи и сериализация |
| [02-07-00. Reflection API, Metadata and DI Container](02-07-00-Reflection-API-Metadata-And-DI-Container.md) | Теория (`00`) | Reflection API, метаданни и DI контейнер |
| [02-07-01. Reflection API, Metadata and DI Container CheatSheet](02-07-01-Reflection-API-Metadata-And-DI-Container-CheatSheet.md) | Синтаксис (`01`) | Справочник за Reflection API, метаданни и DI контейнер |
| [02-08-00. Design Patterns in PHP](02-08-00-Design-Patterns-In-PHP.md) | Теория (`00`) | Шаблони за дизайн в PHP |
| [02-08-01. Design Patterns in PHP CheatSheet](02-08-01-Design-Patterns-In-PHP-CheatSheet.md) | Синтаксис (`01`) | Справочник за шаблони за дизайн в PHP |
| [02-96. Performance and Optimizations](02-96-Performance-And-Optimizations.md) | Оптимизации | Производителност и оптимизации |
| [02-97. Category Cheat Sheet and Libraries](02-97-Category-Cheat-Sheet-And-Libraries.md) | Справочник | Сборен справочник на модула и основни библиотеки |
| [02-98. Common Errors, Edge Cases and Fixes](02-98-Common-Errors-Edge-Cases-And-Fixes.md) | Диагностика | Чести грешки, гранични случаи и поправки |
| [02-99. Interview QA, Traps and Debugging](02-99-Interview-QA-Traps-And-Debugging.md) | Разбор | Въпроси за интервю, капани и дебъгване |

---

[⬅️ Module 01 — PHP Fundamentals and Modern Type System](../Module-01-PHP-Fundamentals-And-Modern-Type-System/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ 02-00. Въведение в PHP OOP](02-00-Intro-To-PHP-OOP.md)

© 2026 Dev-Library / Module 02 — Modern OOP, Composer and PSR Standards
