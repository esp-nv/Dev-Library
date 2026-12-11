[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [➡️ Следваща: 01-00. React Core, JSX & Components](01-00-React-Core-JSX-And-Components.md)

---

# ⚛️ 00-Intro. React & React Native Ecosystem

> **Резюме:** **React** е декларативна JavaScript библиотека за изграждане на потребителски интерфейси чрез преизползваеми компоненти. Благодарение на отделянето на основното ядро (`react`) от рендериращия слой, същият програмен модел (**„Learn Once, Write Anywhere“**) се използва както за уеб приложения чрез **React DOM**, така и за нативни мобилни приложения за iOS и Android чрез **React Native**.

---

## 1. Архитектурният Модел: Ядро срещу Рендерер

Много разработчици бъркат React с чисто уеб технология, но в действителност React е разделен на два независими слоя:

```text
                  ┌──────────────────────────────────────┐
                  │         React Core (`react`)         │
                  │  Components, Props, State, Hooks,    │
                  │     Context, Fiber Reconciliation    │
                  └──────────────────┬───────────────────┘
                                     │
                 ┌───────────────────┴───────────────────┐
                 ▼                                       ▼
┌─────────────────────────────────┐     ┌─────────────────────────────────┐
│     React DOM (`react-dom`)     │     │          React Native           │
│     (Уеб Браузър приложения)     │     │    (iOS & Android приложения)   │
├─────────────────────────────────┤     ├─────────────────────────────────┤
│ • HTML елементи: <div>, <span>, │     │ • Нативни изгледи: <View>,      │
│   <p>, <input>, <button>        │     │   <Text>, <TextInput>, <Image>  │
│ • CSS стилове (CSS Modules,     │     │ • StyleSheet API + Flexbox      │
│   Styled Components, Tailwind)  │     │   (по подразбиране column)      │
│ • Компилира се с Vite           │     │ • Изпълнява се върху Hermes JS  │
│                                 │     │   двигател + Expo / Metro       │
└─────────────────────────────────┘     └─────────────────────────────────┘
```

* **Какво се преизползва 100% между Web и Mobile:** Бизнес логиката, TypeScript типовете, управлението на състоянието (`useState`, `useReducer`, Context, Zustand), извличането на данни от REST API (`fetch`, TanStack Query), валидацията (Zod) и Custom Hooks.
* **Какво е специфично за платформата:** Визуалните примитиви (`<div>` срещу `<View>`), навигацията (`React Router` срещу `React Navigation`), стилизирането и достъпът до хардуер (камера, GPS, биометрия, Push известия).

---

## 2. Как Работи Модерният React Native (New Architecture)?

За разлика от хибридните решения (Ionic / Cordova), които обвиват уеб страница в скрит браузър (`WebView`), **React Native рендерира истински нативни UI компоненти** на операционната система (`UIView` в iOS и `android.view.View` в Android):

1. **Hermes Engine:** Специализиран JavaScript двигател, създаден от Meta за мобилни устройства, който компилира JS кода предварително до байткод (AOT) за мигновено стартиране и нисък разход на памет.
2. **JSI (JavaScript Interface):** Позволява директна, синхронна комуникация в C++ между JavaScript нишката и нативните модули на телефона (заменяйки стария асинхронен JSON Bridge).
3. **Fabric & TurboModules:** Новата рендерираща система и мързеливо зареждане на нативни модули, осигуряващи 60/120 FPS анимации и жестове.

---

## 3. Инструментариум и Среда за Разработка (Tooling Stack)

| Слой / Задача | React (Web) | React Native (Mobile) |
| :--- | :--- | :--- |
| **Създаване и Bundler** | **Vite** (`npm create vite@latest`) | **Expo** (`npx create-expo-app@latest`) + Metro |
| **Език и Типизация** | TypeScript (`.tsx`) | TypeScript (`.tsx`) |
| **Навигация** | React Router (`react-router`) | Expo Router / React Navigation |
| **Стилизиране** | CSS Modules, Styled Components, Tailwind CSS | `StyleSheet.create()`, NativeWind (Tailwind) |
| **Форми и Валидация** | React Hook Form + Zod | React Hook Form + Zod |
| **Тестване** | Vitest / Jest + React Testing Library | Jest + React Native Testing Library (RNTL) |

---

## 4. Предварителни Изисквания за Модула

За да извлечете максимума от лекциите в този модул, е препоръчително да владеете:
* **Модерен JavaScript (ES6+):** Arrow функции, деструктуриране, `spread/rest` оператори, масивни методи (`.map()`, `.filter()`, `.reduce()`), ES модули (`import`/`export`) и асинхронно програмиране (`Promises`, `async/await`).
* **Основи на HTML & CSS:** Семантични тагове, Box Model и особено **CSS Flexbox** (който е единственият модел за подредба в React Native).
* **Работа с REST API и HTTP:** Методи (`GET`, `POST`, `PUT`, `DELETE`), JSON формат и статусни кодове.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [➡️ Следваща: 01-00. React Core, JSX & Components](01-00-React-Core-JSX-And-Components.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
