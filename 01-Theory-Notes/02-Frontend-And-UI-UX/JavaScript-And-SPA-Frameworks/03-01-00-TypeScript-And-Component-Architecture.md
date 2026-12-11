[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-00. Intro to JavaScript & SPA Architecture](03-00-Intro-To-JavaScript-And-SPA-Architecture.md) | [➡️ Следваща: 03-01-01. TypeScript & Components — Syntax](03-01-01-Syntax-TypeScript-And-Component-Architecture.md)

---

# ⚛️ 03-01-00. TypeScript & Component Architecture (Теория)

> **Резюме:** Съвременните SPA приложения се изграждат като дърво от независими, преизползваеми UI единици (**Компоненти**), защитени от статичната типовата система на **TypeScript**. Този урок разглежда структурното типизиране (Duck Typing), разликите между **`interface`** и **`type`**, моделирането на UI състояния чрез **Discriminated Unions**, принципа на **еднопосочния поток на данни (Unidirectional Data Flow)** и **Композицията пред Наследяването**.

---

## 1. Статична Типизация във Фронтенда (TypeScript Core)

TypeScript добавя типов слой върху JavaScript, който съществува **само по време на разработка и компилация** (Type Erasure — при компилиране до `.js` всички типове се премахват напълно и нямат никакъв runtime overhead).

* **Структурно типизиране (Structural Typing):** За разлика от C# или Java (номинално типизиране), TypeScript проверява *формата* на данните. Ако два обекта имат еднакви свойства с еднакви типове, те са съвместими, независимо как се казват техните интерфейси.
* **Забрана на `any` (`unknown` вместо `any`):** Използването на `any` изключва проверката на типове и превръща файла обратно в обикновен JS. Когато не знаете предварително типа на външни данни (напр. от API отговор), използвайте **`unknown`**, който ви принуждава да проверите типа (Type Narrowing) преди употреба.

### `interface` срещу `type` (Type Alias):

| Критерий | `interface` | `type` |
| :--- | :--- | :--- |
| **Обектни структури и Props** | Идеален за описване на форма на обекти и договори (contracts) | Поддържа обектни структури, но и примитиви (`type ID = string \| number`) |
| **Разширяване (Extending)** | Чрез ключовата дума `extends` (`interface Admin extends User`) | Чрез Intersection `&` (`type Admin = User & { role: 'admin' }`) |
| **Declaration Merging** | Поддържа автоматично сливане при повторно деклариране | Хвърля грешка при дублирано име в същия обхват |
| **Unions & Tuples** | **Не поддържа** директно (`A \| B`) | **Поддържа** Union типове, Tuples и условни типове |

---

## 2. Discriminated Unions (Моделиране на Състояния)

Един от най-честите бъгове във фронтенда е „невъзможното състояние“ — например да имате три отделни булеви променливи `isLoading: true`, `error: "Failed"` и `data: [...]` едновременно.

**Discriminated Union** решава този проблем, като обединява възможните състояния в един тип чрез общо литерално поле (дискриминант, напр. `status`):

```text
RequestState<T>
 ├── { status: 'idle' }
 ├── { status: 'loading' }
 ├── { status: 'success', data: T }
 └── { status: 'error', error: string }
```

Когато проверите `if (state.status === 'success')`, TypeScript автоматично стеснява типа (**Type Narrowing**) и гарантира, че `state.data` съществува и не е `undefined`.

---

## 3. Компонентна Архитектура и Поток на Данни

Вместо разделяне на технологиите по файлове (`index.html`, `styles.css`, `app.js`), съвременната компонентна архитектура групира **структура (шаблон), стил и логика** по функционални единици (`Navbar`, `ProductCard`, `CheckoutModal`).

```text
         [App (State: user, cart)]
            │                 │
   Props (данни надолу)    Events / Callbacks (събития нагоре)
            ▼                 ▲
     [ProductList] ──▶ [ProductCard]
```

### Четири фундаментални правила на компонентния дизайн:
1. **Unidirectional Data Flow (Еднопосочен поток на данни):** Данните (Props / Inputs) текат **само надолу** от родителския към дъщерния компонент. Дъщерният компонент **никога не мутира директно** получените props, а уведомява родителя за потребителски действия чрез събития/callbacks нагоре.
2. **Pure Rendering (Чисто рендериране):** Компонентът трябва да бъде чиста функция спрямо своите входни параметри — при едни и същи Props и State винаги трябва да връща един и същ UI без странични ефекти по време на рендериране.
3. **Smart (Container) срещу Dumb (Presentational) Компоненти:**
   * **Presentational (UI) компоненти:** Получават данни чрез props и излъчват събития (`Button`, `UserAvatar`, `DataTable`). Не знаят нищо за API заявки или глобален store.
   * **Container (Feature) компоненти:** Управляват състоянието, извличат данни от сървъра и подават готовите данни към UI компонентите.
4. **Композиция пред Наследяване:** В React и Angular компонентите никога не се наследяват чрез `class Child extends Parent`. Повторното използване се постига чрез **композиция** (`children` в React, `<ng-content>` в Angular) и споделена логика (Custom Hooks / Services).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-00. Intro to JavaScript & SPA Architecture](03-00-Intro-To-JavaScript-And-SPA-Architecture.md) | [➡️ Следваща: 03-01-01. TypeScript & Components — Syntax](03-01-01-Syntax-TypeScript-And-Component-Architecture.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
