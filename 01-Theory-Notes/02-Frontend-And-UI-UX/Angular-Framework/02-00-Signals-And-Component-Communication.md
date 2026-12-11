[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 01-01. Standalone Components & Templates — Syntax](01-01-Syntax-Standalone-Components-And-Templates.md) | [➡️ Следваща: 02-01. Angular Signals & Component Communication — Syntax](02-01-Syntax-Signals-And-Component-Communication.md)

---

# 🅰️ 02-00. Angular Signals & Component Communication (Теория)

> **Резюме:** **Angular Signals** са модерната реактивна система на Angular, която уведомява шаблона точно кога и коя конкретна стойност се е променила — без тежкото обхождане на цялото дърво от компоненти чрез `Zone.js`. В комбинация с новите функции **`input()`**, **`output()`** и **`model()`**, комуникацията между родителски и дъщерни компоненти става напълно реактивна и строго типизирана.

---

## 1. Трите Основни Примитива на Angular Signals

Сигналът (Signal) е обвивка около стойност, която знае кои шаблони или изчисления я четат, и ги уведомява автоматично при промяна:

| Функция | Какво прави | Как се чете и променя | Аналог във Vue 3 / React |
| :--- | :--- | :--- | :--- |
| **`signal(initialValue)`** | Създава **променяем сигнал (WritableSignal)** за локално състояние | Чете се като функция: **`count()`**; променя се със **`.set()`** или **`.update()`** | `ref(initialValue)` (Vue) / `useState()` (React) |
| **`computed(() => ...)`** | Създава **кеширан изчислен сигнал** (само за четене), който се обновява автоматично при промяна на зависимостите му | Чете се като функция: **`totalPrice()`** | `computed(() => ...)` (Vue) / `useMemo()` (React) |
| **`effect(() => { ... })`** | Изпълнява страничен ефект (напр. запис в `localStorage` или логване) всеки път, когато прочетените вътре сигнали се променят | Регистрира се в `constructor()` на компонента | `watchEffect()` (Vue) / `useEffect()` (React) |

> **Запомнете синтаксиса за четене:** В Angular **всички сигнали се четат като извикване на функция с кръгли скоби `()`** — както в TypeScript класа (`this.count()`), така и в HTML шаблона (`{{ count() }}`)!

---

## 2. Модерна Комуникация Родител ↔ Дете (`input()`, `output()`, `model()`)

В модерния Angular старите декоратори `@Input()` и `@Output()` са заменени от по-безопасни и реактивни функции, базирани на Signals:

1. **`input<T>()` и `input.required<T>()` (Родител $\rightarrow$ Дете):**
   * Създава сигнал за входни данни (само за четене). Ако използвате `input.required<string>()`, компилаторът на Angular гарантира по време на писане на кода, че родителят няма да забрави да подаде този атрибут!
   * Тъй като е Signal, можете директно да го използвате вътре в `computed(() => ...)` в дъщерния компонент.
2. **`output<T>()` (Дете $\rightarrow$ Родител):**
   * Създава изходящо събитие (аналог на `EventCallback<T>` в Blazor и `defineEmits` във Vue), което излъчва данни нагоре чрез `.emit(value)`.
3. **`model<T>()` (Двупосочно свързване `[(...)]`):**
   * Създава специален сигнал, който едновременно приема стойност от родителя и автоматично уведомява родителя при промяна чрез `[(value)]="parentSignal"`.

---

## 3. Проекция на Съдържание (`<ng-content>`) — Аналог на Slots / `children`

Когато искате да създадете преизползваем компонент-обвивка (напр. модален прозорец или карта), в шаблона му поставяте тага **`<ng-content />`** (аналог на `<slot />` във Vue и `{children}` в React). Можете да имате и именувани слотове чрез селектор: **`<ng-content select="[card-header]" />`**.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 01-01. Standalone Components & Templates — Syntax](01-01-Syntax-Standalone-Components-And-Templates.md) | [➡️ Следваща: 02-01. Angular Signals & Component Communication — Syntax](02-01-Syntax-Signals-And-Component-Communication.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
