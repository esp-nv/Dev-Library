[📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md)

---

# 🎨 02. Фронтенд и UI/UX Дизайн (`02-Frontend-And-UI-UX/`)

> **Резюме на домейна:** Цялостна инженерна база знания за модерната фронтенд разработка — от фундаменталните уеб стандарти (**HTML5**, **CSS3**, **JavaScript**, **TypeScript**) и утилитарния дизайн с **Tailwind CSS**, през най-популярната UI библиотека **React** и пълнофункционалната мета-рамка **Next.js**, до прогресивния **Vue 3** и корпоративния **Angular**. Всеки модул е структуриран с ясни паралели към **ASP.NET Core / C#**, работещи шаблони и справочници за производителност и интервюта.

---

## 🗺️ Съдържание на Домейна (Всички Модули)

### Фаза 1: Уеб Фундамент и Стилизиране
* **[01. HTML5 & Семантична Структура](01-HTML5-Semantics/README.md)** — Семантични тагове, достъпност (ARIA / WCAG), форми, SEO основи и структура на DOM дървото.
* **[02. CSS3, Flexbox, Grid & Responsive Design](02-CSS3-Layout-And-Responsive/README.md)** — Box Model, CSS променливи, Flexbox, CSS Grid, анимации и Mobile-First адаптивен дизайн.
* **[03. Tailwind CSS & Utility-First UI](03-Tailwind-CSS/README.md)** — Модерно утилитарно стилизиране, дизайн токени, Dark Mode, състояния (`hover`, `focus`, `group`) и компонентни модели.

### Фаза 2: Езиково Ядро на Браузъра
* **[04. Modern JavaScript (ES6+ & Async)](04-JavaScript-ES6-Plus/README.md)** — Closures, Event Loop, Promises, `async/await`, Fetch API, ES Modules и функционални методи върху масиви.
* **[05. TypeScript за Фронтенд Архитектура](05-TypeScript-Frontend/README.md)** — Статична типизация, интерфейси, Generics, Utility Types (`Pick`, `Omit`, `Partial`) и строго типизиране на API договори.

### Фаза 3: Модерни UI Библиотеки и Фреймуъркове
* **[06. React & Hooks Architecture](06-React-Framework/README.md)** — Компонентен модел, JSX, `useState`, `useEffect`, `useMemo`, Custom Hooks и управление на състоянието.
* **[07. Next.js & Full-Stack React](07-NextJS-Framework/README.md)** — App Router, Server Components (RSC) срещу Client Components, Data Fetching & Caching, Server Actions, Route Handlers и Middleware.
* **[08. Vue 3 & Composition API](08-Vue3-Framework/README.md)** — Single-File Components (`.vue`), Proxy реактивност (`ref`, `reactive`, `computed`, `watch`), директиви, `v-model`, Vue Router и Pinia.
* **[09. Modern Angular Architecture](09-Angular-Framework/README.md)** — Standalone Components, вграден Control Flow (`@if`, `@for`), Signals (`signal`, `computed`, `effect`), Services & Dependency Injection (`inject()`), `HttpClient` и Reactive Forms.

---

## 🧭 Сравнителна Матрица на Модерните Фреймуъркове (06 – 09)

Ако се колебаете коя технология да изберете за следващия си проект (или как се съпоставят спрямо **ASP.NET Core**), използвайте тази таблица за бърза ориентация:

| Критерий | ⚛️ React (06) | ▲ Next.js (07) | 🟩 Vue 3 (08) | 🅰️ Angular (09) |
| :--- | :--- | :--- | :--- | :--- |
| **Тип технология** | UI библиотека | Full-Stack React рамка | Прогресивна UI рамка | Цялостна корпоративна платформа |
| **Реактивен модел** | State + VDOM пререндериране (`useState`) | Server-First + React Hooks | Автоматични ES6 Proxies (`ref`, `computed`) | Фино-зърнести Signals (`signal()`, `computed()`) |
| **Шаблонен език** | JSX / TSX (HTML вътре в JS) | JSX / TSX (Server & Client) | `.vue` SFC (`<template>`, `<script setup>`, `<style>`) | HTML шаблони с `@if`, `@for`, `[prop]`, `(event)` |
| **Рутиране и State** | Външни (React Router, Zustand) | Вграден App Router + URL/Server State | Официални Vue Router + Pinia | Вграден Router + DI Services + Signals |
| **Прилика с ASP.NET** | Подобен на компонентен UI слой | Близък до Razor Pages / SSR + API | Много близък до **Blazor (`.razor`)** | Най-близък до **ASP.NET Core** (класове, декоратори, DI) |
| **Най-подходящ за** | Интерактивни SPA и мобилни (React Native) | SEO сайтове, SaaS, E-commerce и Full-Stack | Бърза разработка, ясен синтаксис и висока скорост | Големи екипи, Enterprise системи и строга архитектура |

---

## 🎯 Препоръчителна Пътека за Изучаване

1. **Пълен начинаещ във фронтенда:** Започнете последователно от **01 (HTML5)** $\rightarrow$ **02 (CSS3)** $\rightarrow$ **04 (JavaScript)** $\rightarrow$ **05 (TypeScript)**, след което изберете един основен фреймуърк (**React + Next.js**, **Vue 3** или **Angular**).
2. **Бекенд разработчик (ASP.NET Core / C#):** Ако вече познавате обектно-ориентираното програмиране и типовете, прегледайте бързо **03 (Tailwind CSS)** и **05 (TypeScript)**, след което преминете директно към **09 (Angular)** (за най-позната DI архитектура) или **08 (Vue 3)** / **07 (Next.js)**.

---

## 🛠️ Единен Стандарт на Всеки Модул

Всяка папка в този домейн следва строго стандартизирана структура за лесно учене и бърза справка по време на работа:
* **`README.md`** — Входна точка и навигация на модула.
* **`00-Intro-...md`** — Архитектурна основа, мисловен модел и паралели с други технологии.
* **`01-00` до `04-00`** — Теория и концепции по ключовите теми.
* **`01-01` до `04-01`** — Работещи шаблони и код с подробни обясняващи коментари.
* **`96` – `99`** — Инженерни справочници: *Performance Optimization*, *Cheat Sheet*, *Common Errors & Fixes* и *Interview Q&A & Debugging*.

---

[📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md)

© 2026 Dev-Library / 🎨 02. Фронтенд и UI/UX Дизайн
