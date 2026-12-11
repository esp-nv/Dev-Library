[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ Започни от 00-Intro. Angular Architecture](00-Intro-Angular-Architecture.md)

---

# 🅰️ 09. Modern Angular Architecture (`Angular-Framework/`)

> **Резюме на модула:** Пълен, структуриран курс по **модерен Angular (Standalone Components & Signals)** с **TypeScript**. За разработчици с опит в **ASP.NET Core / C#**, Angular е най-естественият фронтенд фреймуърк — използва TypeScript класове, декоратори (като C# атрибути), вграден **Dependency Injection (`inject()`)**, строго типизирани шаблони с новия Control Flow синтаксис (`@if`, `@for`), **Signals** за светкавична реактивност, **Services + `HttpClient`** и **Reactive Forms**.

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Modern Angular Architecture & ASP.NET Core Паралели](00-Intro-Angular-Architecture.md)** — Как е устроен съвременният Angular без тежките стари `NgModules`, какво представляват Standalone Components, Signals и как всяка концепция съответства на ASP.NET Core.

### Лекции (Теория + Подробно Коментиран Синтаксис)
1. **Standalone Components, Templates & Control Flow (`@if`, `@for`, `@switch`)**
   * [01-00. Теория & Архитектура](01-00-Standalone-Components-And-Templates.md)
   * [01-01. Синтаксис & Код с Обяснения](01-01-Syntax-Standalone-Components-And-Templates.md)
2. **Angular Signals (`signal`, `computed`, `effect`) & Component Communication (`input()`, `output()`)**
   * [02-00. Теория & Архитектура](02-00-Signals-And-Component-Communication.md)
   * [02-01. Синтаксис & Код с Обяснения](02-01-Syntax-Signals-And-Component-Communication.md)
3. **Services, Dependency Injection (`inject()`), `HttpClient` & RxJS Основи**
   * [03-00. Теория & Архитектура](03-00-Services-DI-And-HttpClient.md)
   * [03-01. Синтаксис & Код с Обяснения](03-01-Syntax-Services-DI-And-HttpClient.md)
4. **Angular Router, Route Guards & Reactive Forms**
   * [04-00. Теория & Архитектура](04-00-Router-Guards-And-Reactive-Forms.md)
   * [04-01. Синтаксис & Код с Обяснения](04-01-Syntax-Router-Guards-And-Reactive-Forms.md)

### Инженерни Справочници (96–99)
* **[96. Performance, Zoneless Change Detection & `@defer` Blocks](96-Performance-And-Zoneless-Optimization.md)** — Оптимизация с `ChangeDetectionStrategy.OnPush`, Signals, мързеливо зареждане на секции с `@defer` и оптимизация на изображения (`NgOptimizedImage`).
* **[97. Modern Angular Cheat Sheet](97-Category-Cheat-Sheet.md)** — Angular CLI команди (`ng generate`), шаблонен синтаксис (`{{ }}`, `[]`, `()`, `[()]`), Signals API, DI и Router.
* **[98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)** — Липсващи imports в Standalone компоненти, незаписани Observable потоци, грешки с `HttpClient` и `track` в `@for`.
* **[99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)** — Въпроси за технически интервюта (`Signals` срещу `RxJS Observables`, йерархия на DI инжекторите) и дебъгване с Angular DevTools.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ Започни от 00-Intro. Angular Architecture](00-Intro-Angular-Architecture.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
