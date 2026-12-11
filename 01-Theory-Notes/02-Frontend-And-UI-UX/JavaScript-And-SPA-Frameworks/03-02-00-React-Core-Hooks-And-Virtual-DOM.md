[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-01-01. TypeScript & Components — Syntax](03-01-01-Syntax-TypeScript-And-Component-Architecture.md) | [➡️ Следваща: 03-02-01. React Hooks & Rendering — Syntax](03-02-01-Syntax-React-Core-Hooks-And-Virtual-DOM.md)

---

# ⚛️ 03-02-00. React Core, Hooks & Virtual DOM (Теория)

> **Резюме:** **React** е декларативна UI библиотека, изградена около компонентен модел и асинхронен механизъм за обновяване на интерфейса. Този урок разглежда как работи **JSX**, двуфазният цикъл на **React Fiber (Render Phase и Commit Phase)**, алгоритъмът **Reconciliation** и ролята на `key` атрибута, **Immutability** при обновяване на състоянието и строгите правила на **React Hooks**.

---

## 1. JSX и Транспилиране

**JSX (JavaScript XML)** не е HTML и браузърите не го разбират директно. По време на компилация (чрез Vite / Babel / SWC) всеки JSX таг се преобразува в обикновено извикване на JavaScript функция (`jsx()` от `react/jsx-runtime`), която връща лек обект — **React Element**:

```text
<button className="primary">Save</button>
        │ (Vite / SWC Compile)
        ▼
jsx('button', { className: 'primary', children: 'Save' })
```

* **Задължителни правила в JSX:** Всеки компонент връща един коренов елемент (или празен фрагмент `<>...</>`), атрибутите използват `camelCase` (`className`, `onClick`, `htmlFor`), а всеки отворен таг трябва да бъде затворен (`<img />`, `<input />`).

---

## 2. React Fiber, Reconciliation и `key` Атрибутът

Директното манипулиране на реалния браузърен DOM е скъпа операция (преизчисляване на Layout и Repaint). React решава това чрез **Virtual DOM** (дърво от React елементи в паметта) и архитектурата **React Fiber**, която разделя обновяването на две фази:

```text
[State / Props промяна]
        │
        ▼
1. Render Phase (Чиста, прекъсваема) ──▶ Извиква компонентите, строи ново Fiber дърво и прави Diffing
        │
        ▼
2. Commit Phase (Синхронна, атомарна) ──▶ Прилага само изчислените разлики върху реалния DOM + пуска Effects
```

### Евристичният алгоритъм Reconciliation:
1. **Различен тип на елемента (`<div>` $\rightarrow$ `<section>`):** React унищожава старото поддърво (включително състоянието на всички вътрешни компоненти) и изгражда новото от нулата.
2. **Еднакъв тип на елемента (`<div className="a">` $\rightarrow$ `<div className="b">`):** React запазва съществуващия DOM възел и обновява само променените атрибути.
3. **Списъци и критичната роля на `key`:** При рендериране на масиви React използва `key`, за да разпознае кой елемент е добавен, изтрит или преместен.
   * ❌ **Никога не използвайте индекса от масива (`index`) за `key`** при динамични списъци (сортиране, триене, добавяне отгоре) — това води до грешно обвързване на вътрешното състояние (`<input>` стойности) с грешните елементи. Винаги използвайте стабилно, уникално ID от данните (`item.id`).

---

## 3. State, Immutability и Batching

React определя дали състоянието (`useState`) се е променило чрез сравнение по референция (**`Object.is(oldState, newState)`**).

* **Задължителна Immutability (Неизменяемост):** Ако мутирате директно масив или обект (`items.push(newItem); setItems(items)`), референцията в паметта остава същата (`Object.is(items, items) === true`), React игнорира промяната и **не ре-рендерира компонента**. Винаги създавайте нова копирана референция (`[...items, newItem]`, `{ ...user, name: 'Ana' }`).
* **Automatic Batching:** В React 18+ всички извиквания на `setState` (дори вътре в `setTimeout`, Promises и native event handlers) се групират автоматично в **един общ ре-рендер** за максимална производителност.
* **Functional Updates:** Когато новото състояние зависи от предишното, винаги подавайте callback функция `setCount((prev) => prev + 1)`, за да избегнете четене на остаряла стойност (**Stale State**).

---

## 4. Архитектура и Правила на React Hooks

**Hooks** са функции (`useState`, `useEffect`, `useRef`, `useMemo`, `useContext`), които позволяват на функционалните компоненти да се закачат към вътрешното състояние и жизнения цикъл на Fiber възела.

### Двете железни правила на Hooks:
1. **Извиквайте Hooks само на най-горното ниво (Top Level):** Никога вътре в `if` условия, `for` цикли или вложени функции. React съхранява състоянието на Hooks като **свързан списък** в Fiber възела и разчита те да се извикват в **абсолютно същия ред** при всеки рендер.
2. **Извиквайте Hooks само от React функционални компоненти или Custom Hooks (`use*`).**

### За какво реално служи `useEffect`?
`useEffect` **НЕ е** механизъм за реагиране на потребителски кликове (това се прави в Event Handlers) и **НЕ е** място за изчисляване на производни данни (това се прави директно по време на рендера). `useEffect` служи единствено за **синхронизация с външни системи** извън React: мрежови заявки (`fetch`), браузърни абонаменти (`window.addEventListener`), таймери (`setInterval`) и DOM API-та.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-01-01. TypeScript & Components — Syntax](03-01-01-Syntax-TypeScript-And-Component-Architecture.md) | [➡️ Следваща: 03-02-01. React Hooks & Rendering — Syntax](03-02-01-Syntax-React-Core-Hooks-And-Virtual-DOM.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture

