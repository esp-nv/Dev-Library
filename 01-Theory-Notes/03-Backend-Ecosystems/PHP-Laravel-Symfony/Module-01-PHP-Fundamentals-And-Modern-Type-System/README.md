[🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ 01-00. Въведение и PHP 8.3 архитектурна пътна карта](01-00-Intro-And-PHP-8-3-Architecture-Roadmap.md)

---

# 🐘 Module 01 — PHP Fundamentals and Modern Type System

**Цел:** Основен модул за съвременната типова система на PHP 8.3, структурите от данни, функциите, обектните примитиви, работата с грешки, потоците и управлението на зависимости с Composer.

## 🧭 Конвенция на файловете
* **`01-XX-00`** — теория (принципи, механизми и архитектурни решения).
* **`01-XX-01`** — синтаксис (готови шаблони и справочници `CheatSheet`).
* **`01-96`–`01-99`** — оптимизации, сборен справочник с библиотеки, чести грешки и въпроси за интервю.

---

## 1. Съдържание на модула

| Файл | Тип | Тема |
| :--- | :--- | :--- |
| [01-00. Intro and PHP 8.3 Architecture Roadmap](01-00-Intro-And-PHP-8-3-Architecture-Roadmap.md) | Въведение | Пътна карта и архитектура на PHP 8.3 |
| [01-01-00. Strict Types, Union, Intersection and Match](01-01-00-Strict-Types-Union-Intersection-And-Match.md) | Теория (`00`) | Стриктни типове, union/intersection типове и `match` |
| [01-01-01. Strict Types, Union, Intersection and Match CheatSheet](01-01-01-Strict-Types-Union-Intersection-And-Match-CheatSheet.md) | Синтаксис (`01`) | Справочник за типове и `match` изрази |
| [01-02-00. Arrays, Collections and Iterators](01-02-00-Arrays-Collections-And-Iterators.md) | Теория (`00`) | Масиви, колекции и итератори |
| [01-02-01. Arrays, Collections and Iterators CheatSheet](01-02-01-Arrays-Collections-And-Iterators-CheatSheet.md) | Синтаксис (`01`) | Справочник за масиви, колекции и итератори |
| [01-03-00. Functions, Closures and Arrow Functions](01-03-00-Functions-Closures-And-Arrow-Functions.md) | Теория (`00`) | Функции, затваряния (closures) и arrow функции |
| [01-03-01. Functions, Closures and Arrow Functions CheatSheet](01-03-01-Functions-Closures-And-Arrow-Functions-CheatSheet.md) | Синтаксис (`01`) | Справочник за функции, closures и arrow функции |
| [01-04-00. Classes, Readonly, Enums and Attributes](01-04-00-Classes-Readonly-Enums-And-Attributes.md) | Теория (`00`) | Класове, `readonly`, `enum` типове и атрибути |
| [01-04-01. Classes, Readonly, Enums and Attributes CheatSheet](01-04-01-Classes-Readonly-Enums-And-Attributes-CheatSheet.md) | Синтаксис (`01`) | Справочник за класове, `readonly`, `enum` и атрибути |
| [01-05-00. Error Handling, Exceptions and Fibers](01-05-00-Error-Handling-Exceptions-And-Fibers.md) | Теория (`00`) | Обработка на грешки, изключения и Fibers |
| [01-05-01. Error Handling, Exceptions and Fibers CheatSheet](01-05-01-Error-Handling-Exceptions-And-Fibers-CheatSheet.md) | Синтаксис (`01`) | Справочник за грешки, изключения и Fibers |
| [01-06-00. Strings, Regex, DateTime and JSON](01-06-00-Strings-Regex-DateTime-And-JSON.md) | Теория (`00`) | Низове, регулярни изрази, `DateTime` и JSON |
| [01-06-01. Strings, Regex, DateTime and JSON CheatSheet](01-06-01-Strings-Regex-DateTime-And-JSON-CheatSheet.md) | Синтаксис (`01`) | Справочник за низове, regex, `DateTime` и JSON |
| [01-07-00. Files, Streams and SPL Structures](01-07-00-Files-Streams-And-SPL-Structures.md) | Теория (`00`) | Файлове, потоци (streams) и SPL структури |
| [01-07-01. Files, Streams and SPL Structures CheatSheet](01-07-01-Files-Streams-And-SPL-Structures-CheatSheet.md) | Синтаксис (`01`) | Справочник за файлове, потоци и SPL |
| [01-08-00. Namespaces, Autoloading and Composer](01-08-00-Namespaces-Autoloading-And-Composer.md) | Теория (`00`) | Пространства от имена, автозареждане и Composer |
| [01-08-01. Namespaces, Autoloading and Composer CheatSheet](01-08-01-Namespaces-Autoloading-And-Composer-CheatSheet.md) | Синтаксис (`01`) | Справочник за namespaces, autoloading и Composer |
| [01-96. Performance and Optimizations](01-96-Performance-And-Optimizations.md) | Оптимизации | Производителност и оптимизации |
| [01-97. Category Cheat Sheet and Libraries](01-97-Category-Cheat-Sheet-And-Libraries.md) | Справочник | Сборен справочник на модула и основни библиотеки |
| [01-98. Common Errors, Edge Cases and Fixes](01-98-Common-Errors-Edge-Cases-And-Fixes.md) | Диагностика | Чести грешки, гранични случаи и поправки |
| [01-99. Interview QA, Traps and Debugging](01-99-Interview-QA-Traps-And-Debugging.md) | Разбор | Въпроси за интервю, капани и дебъгване |

---

[🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ 01-00. Въведение и PHP 8.3 архитектурна пътна карта](01-00-Intro-And-PHP-8-3-Architecture-Roadmap.md)

© 2026 Dev-Library / Module 01 — PHP Fundamentals and Modern Type System
