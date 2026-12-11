[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [⬅️ Предишен модул: ⚛️ JavaScript & SPA Frameworks](../JavaScript-And-SPA-Frameworks/README.md)

---

# ⚛️ React & React Native (Web & Mobile Architecture)

> **Резюме:** Пълен инженерен модул за разработка на модерни клиентски уеб приложения (**React**) и нативни мобилни приложения за iOS и Android (**React Native**) с обща компонентна архитектура и TypeScript. Покрива JSX, жизнения цикъл и Hooks, SPA маршрутизация, валидация на форми, автентикация, тестване с Jest/Vitest, мобилен Flexbox/StyleSheet лейаут, достъп до хардуерни функции (камера, локация, известия) и публикация в App Store / Google Play.

---

## 🗺️ Учебен План и Съдържание

### Увод
* **[00-Intro. React & React Native Ecosystem](00-Intro-React-And-React-Native.md)** — Архитектура на React екосистемата, разлики между React DOM и React Native, избор на инструменти (Vite, Expo, TypeScript) и карта на модула.

### Част I: React Web Development
* **01. React Core, JSX & Components Deep Dive**
  * [01-00. Теория и Архитектура](01-00-React-Core-JSX-And-Components.md) — Virtual DOM, React Fiber, JSX транспилиране, Props, State, Immutability и композиция.
  * [01-01. Синтаксис и Стилизиране](01-01-Syntax-React-Core-JSX-And-Components.md) — Типизирани компоненти, условно рендериране, списъци, CSS Modules и Styled Components / Tailwind.
* **02. React Router & SPA Navigation**
  * [02-00. Теория и Архитектура](02-00-React-Router-And-SPA-Navigation.md) — History API, вложени маршрути (`<Outlet />`), Route-based Code Splitting и защита на маршрути.
  * [02-01. Синтаксис и Рецепти](02-01-Syntax-React-Router-And-SPA-Navigation.md) — `createBrowserRouter`, динамични параметри (`useParams`), Query Strings (`useSearchParams`) и Auth Guards.
* **03. Forms, Controlled Inputs & Validation**
  * [03-00. Теория и Архитектура](03-00-Forms-And-Validation.md) — Controlled срещу Uncontrolled компоненти, управление на грешки и споделена валидация.
  * [03-01. Синтаксис и Рецепти](03-01-Syntax-Forms-And-Validation.md) — Форми с `useState`, React Hook Form и декларативни схеми със Zod.
* **04. React Hooks, Context API & Authentication**
  * [04-00. Теория и Архитектура](04-00-Hooks-Context-And-Authentication.md) — Правила на Hooks, `useEffect` синхронизация, Context API срещу външен State и JWT / Session автентикация.
  * [04-01. Синтаксис и Рецепти](04-01-Syntax-Hooks-Context-And-Authentication.md) — Custom Hooks (`useFetch`, `useDebounce`), Auth Context Provider, `AbortController` и защитени REST заявки.
* **05. Unit & Component Testing (Jest & Vitest)**
  * [05-00. Теория и Архитектура](05-00-React-Testing-Architecture.md) — Testing Trophy, философия на Testing Library и мрежово мокване с MSW.
  * [05-01. Синтаксис и Рецепти](05-01-Syntax-React-Testing.md) — Тестване на компоненти, потребителски събития (`userEvent`), Custom Hooks и асинхронни API заявки.

### Част II: React Native Mobile Development
* **06. React Native Core, Flexbox Layout & Navigation**
  * [06-00. Теория и Архитектура](06-00-React-Native-Core-And-Navigation.md) — Архитектура на React Native (JSI, Fabric, Hermes), Expo срещу Bare Workflow и мобилна навигация.
  * [06-01. Синтаксис и Рецепти](06-01-Syntax-React-Native-Core-And-Navigation.md) — Core компоненти (`View`, `Text`, `Pressable`, `FlatList`), `StyleSheet` + Flexbox и React Navigation (Stack, Tabs, Drawer).
* **07. Mobile State, Persistence, Firebase & Native Features**
  * [07-00. Теория и Архитектура](07-00-React-Native-Persistence-And-Native-APIs.md) — Локално съхранение на мобилното устройство, BaaS интеграция (Firebase) и разрешителни (Permissions).
  * [07-01. Синтаксис и Рецепти](07-01-Syntax-React-Native-Persistence-And-Native-APIs.md) — `AsyncStorage` / `SecureStore`, Firebase Auth & Firestore, достъп до камера, геолокация и Push известия.
* **08. Animations, Mobile Auth & Production Build/Deploy**
  * [08-00. Теория и Архитектура](08-00-Animations-And-Mobile-Deployment.md) — Анимации на UI нишката, сигурна мобилна автентикация и процес по компилиране и публикуване (EAS / Stores).
  * [08-01. Синтаксис и Рецепти](08-01-Syntax-Animations-And-Mobile-Deployment.md) — Плавно анимиране (`Animated` / `Reanimated`), защитени навигационни стекове и конфигурация на `eas.json`.

### Инженерни Справочници
* **[96. Performance & Rendering Optimization](96-Performance-And-Rendering-Optimization.md)** — Мемоизация, виртуализация на списъци (`FlatList` / `@tanstack/react-virtual`) и профилиране на React & React Native.
* **[97. React & React Native Cheat Sheet](97-Category-Cheat-Sheet.md)** — Бърза съпоставка на компонентите (Web срещу Mobile), основни Hooks и Expo CLI команди.
* **[98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)** — Типични грешки при рендериране, Stale Closures, проблеми с клавиатурата/SafeArea на мобилни устройства и Metro Bundler капани.
* **[99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)** — Въпроси за технически интервюта по React и React Native, логически капани и дебъгване с DevTools.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [⬅️ Предишен модул: ⚛️ JavaScript & SPA Frameworks](../JavaScript-And-SPA-Frameworks/README.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
