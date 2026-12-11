[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-98. Common Errors, Edge Cases & Fixes](03-98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# ⚛️ 03-99. Interview Q&A, Скрити Капани & Debugging Techniques

> **Резюме:** Подборка от ключови архитектурни въпроси за Senior / Mid Frontend интервюта (Virtual DOM срещу Signals, `useEffect` срещу `useLayoutEffect`, Controlled срещу Uncontrolled, CSR срещу SSR), класически загадки за ре-рендерирането в React и професионални техники за дебъгване с браузърните DevTools.

---

## 1. Архитектурни Интервю Въпроси и Отговори

### В1: Каква е разликата между Virtual DOM Diffing (React) и Fine-Grained Reactivity със Signals (Angular / Solid)?
* **Отговор:**
  * При **Virtual DOM** промяната на състоянието предизвиква повторно извикване на компонентната функция и нейните деца, построяване на ново дърво от обекти в паметта и сравняване със старото дърво (Diffing), за да се открият разликите.
  * При **Signals** всеки сигнал пази директен списък от абонати (конкретни текстови възли или изчисляеми сигнали). Когато стойността на сигнала се промени, се обновява **директно и единствено** конкретният DOM възел, без да се изпълняват отново функциите на компонентите и без обхождане на дърво.

### В2: Каква е разликата между `useEffect` и `useLayoutEffect` в React?
* **Отговор:**
  * **`useEffect`** се изпълнява **асинхронно, след като** браузърът вече е нарисувал (Paint) промените на екрана. Не блокира визуалното обновяване и се ползва в 99% от случаите.
  * **`useLayoutEffect`** се изпълнява **синхронно, веднага след** като React обнови DOM дървото, но **преди** браузърът да нарисува екрана. Използва се само когато трябва да измерите размерите или позицията на DOM елемент (`getBoundingClientRect()`) и да коригирате стила му преди потребителят да види премигване (напр. позициониране на Tooltip).

### В3: Защо в React 18+ `useEffect` с празен масив `[]` се изпълнява два пъти в режим разработка (`StrictMode`)?
* **Отговор:** В режим разработка `<StrictMode>` умишлено монтира компонента, веднага го демонтира (извиквайки cleanup функцията) и го монтира отново (**Mount → Unmount → Remount**). Целта е да тества дали вашият ефект е чист и дали правилно почиства абонаменти, таймери и мрежови заявки. В продукция (`npm run build`) ефектът се изпълнява само веднъж.

### В4: Какво е `Tree Shaking` и защо `import * as utils from './utils'` може да го възпрепятства?
* **Отговор:** Tree Shaking е процес на премахване на неизползван код при компилация чрез статичен анализ на ES модулите. Когато използвате именувани импорти (`import { formatDate } from './utils'`), bundler-ът знае точно коя функция е нужна и изхвърля останалите. При `import *` или CommonJS `require()` статичният анализ е по-труден и може да включи целия модул в крайния пакет.

---

## 2. Загадка: Колко Пъти ще се Рендерира Компонентът?

```tsx
import { useState } from 'react';

export function CounterPuzzle() {
  const [count, setCount] = useState(0);
  console.log('Render:', count);

  const handleClick = () => {
    setCount(count + 1);
    setCount(count + 1);
    setCount((prev) => prev + 1);
  };

  return <button onClick={handleClick}>Count: {count}</button>;
}
```

* **Изход при клик върху бутона:**
  ```text
  Render: 2
  ```
* **Обяснение:**
  1. Благодарение на **Automatic Batching**, трите извиквания на `setCount` се групират в **един единствен ре-рендер** (а не три).
  2. Първите две извиквания `setCount(count + 1)` използват затворената стойност `count = 0`, така че и двете планират стойност `1`.
  3. Третото извикване `setCount((prev) => prev + 1)` получава последната планирана стойност в опашката (`1`) и я увеличава с 1 $\rightarrow$ крайният резултат е **`2`**.

---

## 3. Професионални Техники за Debugging във Фронтенда

1. **React DevTools Profiler („Highlight updates when components render“):**
   Активирайте опцията в настройките на React DevTools — всеки пререндериран компонент светва с цветна рамка на екрана, което моментално разкрива кои компоненти се рендерират излишно при писане в поле или скролиране.
2. **Angular DevTools (Component Tree & Profiler):**
   Позволява преглед на текущите стойности на всички **Signals** и свойства на избран компонент в реално време, както и измерване на времето за Change Detection циклите.
3. **Network Throttling & CPU Slowdown в Chrome DevTools:**
   Винаги тествайте приложението си с включен **„4x CPU slowdown“** и **„Fast 3G / Slow 4G“** в таба *Performance / Network*, за да откриете Race Conditions, липсващи Loading Skeletons и бавни взаимодействия (висок INP), които остават незабелязани на мощен работен лаптоп с гигабитов интернет.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-98. Common Errors, Edge Cases & Fixes](03-98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
