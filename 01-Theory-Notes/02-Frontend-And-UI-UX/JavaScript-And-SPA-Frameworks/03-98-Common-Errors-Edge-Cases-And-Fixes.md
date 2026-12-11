[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-97. Category Cheat Sheet](03-97-Category-Cheat-Sheet.md) | [➡️ Следваща: 03-99. Interview Q&A, Скрити Капани & Debugging Techniques](03-99-Interview-QA-Traps-And-Debugging.md)

---

# ⚛️ 03-98. Common Errors, Edge Cases & Fixes

> **Резюме:** Каталог на най-честите фронтенд бъгове, логически капани и грешки при рендериране в **React**, **Angular** и **TypeScript** — обяснение на причините и директни инженерни решения.

---

## 1. Безкраен Цикъл в `useEffect` (`Maximum update depth exceeded`)

* **Причина:** Подавате обект, масив или функция (създадени наново при всеки рендер) в масива на зависимостите `[options]` и вътре в ефекта обновявате състояние (`setState`). При всеки рендер `options` има нова референция в паметта $\rightarrow$ ефектът се пуска отново $\rightarrow$ `setState` предизвиква нов рендер $\rightarrow$ безкраен цикъл.
* **Решение:** Подавайте само примитивни стойности в зависимостите (`[options.page, options.sort]`), мемоизирайте обекта с `useMemo`, или използвайте **TanStack Query**.

---

## 2. Stale Closure (Остаряла Стойност в Асинхронен Callback / Таймер)

* **Причина:** Функция вътре в `setInterval` или `useEffect` с празни зависимости `[]` улавя стойността на `count` от **първия рендер** (`0`) и при всяко изпълнение чете `0`, вместо актуалната стойност.
* **Решение:** Използвайте **Functional Update** формата на сетъра (`setCount((prev) => prev + 1)`), която винаги получава най-актуалното състояние от React.

---

## 3. Мутиране на State Директно (Липсващ Ре-рендер)

* **Симптом:** Добавяте елемент в масив чрез `items.push(item); setItems(items);`, но UI списъкът не се обновява.
* **Причина:** React сравнява старата и новата стойност чрез `Object.is()`. Тъй като референцията към масива е същата, React приема, че няма промяна.
* **Решение:** Винаги създавайте нова структура (`setItems((prev) => [...prev, item])`).

---

## 4. Race Condition при Бързо Търсене (Search Input)

* **Симптом:** Потребителят пише `"react"`, изпращат се 5 заявки (`"r"`, `"re"`, `"rea"`, `"reac"`, `"react"`). Заявката за `"re"` се забавя на сървъра и пристига **последна**, презаписвайки правилните резултати за `"react"`!
* **Решение:**
  * В **React:** Използвайте `AbortController` в cleanup функцията на `useEffect` или **TanStack Query** (който автоматично обвързва отговора с конкретния `queryKey`).
  * В **Angular / RxJS:** Използвайте оператора **`switchMap`**, който автоматично прекратява предишната висяща HTTP заявка при нова промяна.

---

## 5. Memory Leaks от Непочистени Абонаменти и Таймери

* **Причина:** Регистриран `window.addEventListener('resize', ...)`, `setInterval` или ръчен `observable$.subscribe(...)` в компонент, който по-късно се премахва от екрана (Unmount), продължава да работи във фонов режим и да държи референции към компонента в паметта.
* **Решение:**
  * В **React:** Винаги връщайте cleanup функция `return () => window.removeEventListener(...)` от `useEffect`.
  * В **Angular:** Използвайте `toSignal(...)` или оператора **`takeUntilDestroyed()`** (от `@angular/core/rxjs-interop`).

---

## 6. Hydration Mismatch Error в SSR (Next.js / Angular SSR)

* **Симптом:** Конзолата показва грешка *"Hydration failed because the initial UI does not match what was rendered on the server"*.
* **Причина:** Компонентът рендерира различен HTML на сървъра и при първия рендер в браузъра (напр. използване на `new Date().toLocaleTimeString()`, `Math.random()` или директно четене на `window.innerWidth` по време на първоначалния рендер).
* **Решение:** Преместете логиката, зависеща от браузърни обекти (`window`, `localStorage`, текущо клиентско време), вътре в `useEffect` (React) или `afterNextRender` (Angular), които се изпълняват само в браузъра след Hydration.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-97. Category Cheat Sheet](03-97-Category-Cheat-Sheet.md) | [➡️ Следваща: 03-99. Interview Q&A, Скрити Капани & Debugging Techniques](03-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
