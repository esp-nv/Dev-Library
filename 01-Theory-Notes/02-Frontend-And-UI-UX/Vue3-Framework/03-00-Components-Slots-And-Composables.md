[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 02-01. Reactivity System & Lifecycle — Syntax](02-01-Syntax-Reactivity-And-Lifecycle.md) | [➡️ Следваща: 03-01. Component Communication, Slots & Composables — Syntax](03-01-Syntax-Components-Slots-And-Composables.md)

---

# 🟩 03-00. Component Communication (`defineProps`, `defineEmits`, Slots & Composables) (Теория)

> **Резюме:** Във Vue 3 компонентите общуват по строго дефиниран еднопосочен поток: **родителят подава данни надолу чрез `defineProps`**, **детето известява родителя нагоре чрез събития (`defineEmits`)**, а **Slots (`<slot>`)** позволяват вграждане на произволен HTML шаблон вътре в преизползваеми UI обвивки (аналог на `RenderFragment` в Blazor или `children` в React). Повтарящата се реактивна логика се изнася в **Composables** (`use...`).

---

## 1. Комуникация Родител ↔ Дете (`defineProps` и `defineEmits`)

В `<script setup lang="ts">` не е нужно да импортирате `defineProps` или `defineEmits` — те са вградени макроси на компилатора на Vue:

| Посока | Инструмент във Vue 3 | Аналог в React | Аналог в Blazor (C#) |
| :--- | :--- | :--- | :--- |
| **Родител → Дете** | `defineProps<Props>()` (само за четене!) | `function Child(props: Props)` | `[Parameter] public string Title { get; set; }` |
| **Дете → Родител** | `const emit = defineEmits<Emits>()` | Подаване на callback функция `onDelete(id)` | `[Parameter] public EventCallback<int> OnDelete { get; set; }` |
| **Двупосочно между компоненти** | `const model = defineModel<string>()` (Vue 3.4+) | `value` + `onChange` props | `@bind-Value` (`Value` + `ValueChanged`) |

### Важно правило: One-Way Data Flow
Дъщерният компонент **никога не трябва да променя директно стойността на `prop`**, получен от родителя. Вместо това той излъчва събитие нагоре (`emit('delete', item.id)`), за да може родителят сам да обнови собствените си данни.

---

## 2. Slots (`<slot>`) — Гъвкави Компоненти-Обвивки

Когато създавате общ компонент като `<BaseModal>`, `<Card>` или `<Layout>`, често искате родителят да подаде не просто текст, а цели HTML секции (заглавие, основно тяло, бутони във футъра):
* **Default Slot (`<slot />`):** Приема основното съдържание, поставено между отварящия и затварящия таг на компонента (като `{children}` в React). Можете да му зададете и резервно съдържание (Fallback), ако родителят не подаде нищо.
* **Named Slots (`<slot name="header" />`):** Позволяват да имате **няколко отделни „гнезда“** в един компонент (например `header`, `default`, `footer`), в които родителят вмъква съдържание чрез `<template #header>`.

---

## 3. Composables (`useFetch`, `useLocalStorage`) — Аналог на Custom Hooks

**Composable** е обикновена TypeScript функция (по конвенция започваща с **`use...`**, напр. `useCounter.ts` или `useFetch.ts`), която използва реактивните функции на Vue (`ref`, `computed`, `onMounted`), за да пакетира и преизползва логика със състояние в много различни компоненти.

За разлика от React Hooks, **Vue Composables нямат строги правила за условно извикване** — те просто създават и връщат реактивни `ref` променливи и функции!

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 02-01. Reactivity System & Lifecycle — Syntax](02-01-Syntax-Reactivity-And-Lifecycle.md) | [➡️ Следваща: 03-01. Component Communication, Slots & Composables — Syntax](03-01-Syntax-Components-Slots-And-Composables.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
