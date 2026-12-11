[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [▶️ Започни от ⚛️ 03-00. Intro to JavaScript & SPA Architecture](03-00-Intro-To-JavaScript-And-SPA-Architecture.md)

---

# ⚛️ JavaScript & SPA Frameworks (ES2025+ / TypeScript / React / Angular)

Дълбочинен фронтенд инженерен модул, посветен на съвременната архитектура на **Single-Page Applications (SPA)**, реактивното управление на състоянието, декларативния UI модел на **React** и **Angular**, работата с **Virtual DOM срещу Signals**, клиентската маршрутизация (**Client-Side Routing**), управлението на асинхронни сървърни данни (**TanStack Query / RxJS**), строгата типизация с **TypeScript** и оптимизацията на производителността.

[▶️ Започни от 03-00. Intro to JavaScript & SPA Architecture](03-00-Intro-To-JavaScript-And-SPA-Architecture.md)

---

## 📚 Съдържание на модула (Лекции & Синтаксис)

### 00. Архитектурен увод в Modern Frontend & SPA
* [03-00. Intro to JavaScript & SPA Architecture](03-00-Intro-To-JavaScript-And-SPA-Architecture.md) — Еволюция от Multi-Page (MPA) към Single-Page Applications (SPA), Client-Side vs Server-Side Rendering (CSR, SSR, SSG, Hydration), декларативен срещу императивен UI и екосистемата на Vite & TypeScript.

### 01. Modern TypeScript & Component Architecture
* [03-01-00. TypeScript & Component Architecture (Теория)](03-01-00-TypeScript-And-Component-Architecture.md) — Статична типизация във фронтенда (`interface` vs `type`, Generics, Discriminated Unions), компонентно дърво, еднопосочен поток на данни (Unidirectional Data Flow) и композиция.
* [03-01-01. TypeScript & Components — Syntax](03-01-01-Syntax-TypeScript-And-Component-Architecture.md) — Типизиране на Props, Events, State, Generic компоненти и Utility Types (`Pick`, `Omit`, `Partial`, `Record`).

### 02. React Core: JSX, Hooks & Reconciliation
* [03-02-00. React Core, Hooks & Virtual DOM (Теория)](03-02-00-React-Core-Hooks-And-Virtual-DOM.md) — Как работи React Fiber и Reconciliation, правилата на Hooks, жизнен цикъл на ефектите (`useEffect` капани) и референтна равенство (`Object.is`).
* [03-02-01. React Hooks & Rendering — Syntax](03-02-01-Syntax-React-Core-Hooks-And-Virtual-DOM.md) — Практически шаблони с `useState`, `useEffect` (с `AbortController`), `useRef`, `useMemo`, `useCallback` и Custom Hooks.

### 03. Angular Core: Standalone Components, DI & Signals
* [03-03-00. Angular Architecture, DI & Signals (Теория)](03-03-00-Angular-Architecture-DI-And-Signals.md) — Модулна и Standalone архитектура, йерархичен **Dependency Injection**, Change Detection еволюция (Zone.js срещу **Zoneless Signals**) и реактивни потоци с **RxJS**.
* [03-03-01. Angular Signals & RxJS — Syntax](03-03-01-Syntax-Angular-Architecture-DI-And-Signals.md) — `signal()`, `computed()`, `effect()`, `input()`/`output()`, контролен поток (`@if`, `@for`) и ключови RxJS оператори (`switchMap`, `catchError`, `combineLatest`).

### 04. Client-Side Routing & Navigation Guards
* [03-04-00. Client-Side Routing & Guards (Теория)](03-04-00-Client-Side-Routing-And-Guards.md) — History API (`pushState`), вложени маршрути (Nested Routes & Outlets), Lazy Loading на маршрути и защита на достъпа (Auth/Role Guards).
* [03-04-01. React Router & Angular Router — Syntax](03-04-01-Syntax-Client-Side-Routing-And-Guards.md) — Конфигуриране на маршрути, динамични параметри (`useParams` / `ActivatedRoute`), Search Params и Protected Routes.

### 05. State Management & Server State Synchronization
* [03-05-00. Client State vs Server State (Теория)](03-05-00-Client-State-Vs-Server-State.md) — Разграничаване на локално UI състояние, глобално клиентско състояние (**Zustand / Redux Toolkit / NgRx**) и кеширано сървърно състояние (**TanStack Query**), Optimistic Updates.
* [03-05-01. Zustand & TanStack Query — Syntax](03-05-01-Syntax-Client-State-Vs-Server-State.md) — Създаване на stores, `useQuery`, `useMutation`, инвалидиране на кеша и оптимистични обновления.

### 06. Forms, Validation & Frontend Security
* [03-06-00. Forms, Validation & Frontend Security (Теория)](03-06-00-Forms-Validation-And-Frontend-Security.md) — Controlled срещу Uncontrolled компоненти, декларативна валидация със **Zod**, защита от XSS (`dangerouslySetInnerHTML` / `DomSanitizer`) и сигурна работа с `httpOnly` токени.
* [03-06-01. React Hook Form, Reactive Forms & Zod — Syntax](03-06-01-Syntax-Forms-Validation-And-Frontend-Security.md) — Интеграция на `react-hook-form` + `zodResolver` и Angular `ReactiveFormsModule` с custom валидатори.

### 07. Frontend Testing & Production Optimization
* [03-07-00. Testing, Bundling & Core Web Vitals (Теория)](03-07-00-Testing-Bundling-And-Core-Web-Vitals.md) — Пирамида на тестването (Unit, Component/Integration, E2E), Code Splitting, Tree Shaking и оптимизация на **Core Web Vitals (LCP, INP, CLS)**.
* [03-07-01. Vitest, Testing Library & Performance — Syntax](03-07-01-Syntax-Testing-Bundling-And-Performance.md) — Писане на компонентни тестове с Vitest + React Testing Library, `React.lazy` / `Suspense` и виртуализация на дълги списъци.

---

## 🛠️ Инженерни Справочници (96 – 99)

* [03-96. Performance & Rendering Optimization](03-96-Performance-And-Rendering-Optimization.md) — Избягване на излишни ре-рендери, Bundle Size анализ, Web Workers и оптимизация на мрежови заявки.
* [03-97. Category Cheat Sheet](03-97-Category-Cheat-Sheet.md) — Бърз справочник: React Hooks срещу Angular Signals, TypeScript Utility Types и RxJS оператори.
* [03-98. Common Errors, Edge Cases & Fixes](03-98-Common-Errors-Edge-Cases-And-Fixes.md) — Stale Closures, безкрайни `useEffect` цикли, Race Conditions при търсене, Memory Leaks при абонаменти и Hydration Mismatch.
* [03-99. Interview Q&A, Скрити Капани & Debugging Techniques](03-99-Interview-QA-Traps-And-Debugging.md) — Топ Frontend интервю въпроси (Virtual DOM vs Signals, Fiber, Change Detection, CSR vs SSR) и профилиране с React/Angular DevTools.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [▶️ Започни от ⚛️ 03-00. Intro to JavaScript & SPA Architecture](03-00-Intro-To-JavaScript-And-SPA-Architecture.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
