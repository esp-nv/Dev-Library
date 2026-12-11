[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 04-01. Vue Router & Pinia — Syntax](04-01-Syntax-Vue-Router-And-Pinia.md) | [➡️ Следваща: 97. Vue 3 Cheat Sheet](97-Category-Cheat-Sheet.md)

---

# ⚡ 96. Performance & Reactivity Optimization (Vue 3)

> **Резюме:** Практически техники за оптимизация на скоростта и паметта във **Vue 3**: използване на **`shallowRef()`** при големи масиви от данни, директивите **`v-once`** и **`v-memo`** за пропускане на ненужни рендери, асинхронни компоненти с **`defineAsyncComponent`**, Lazy Loading на маршрути и профилиране с **Vue DevTools**.

---

## 1. `shallowRef()` при Големи Списъци и Външни Библиотеки

По подразбиране `ref(data)` прави **дълбока (рекурсивна) реактивност** — Vue обвива в Proxy не само самия масив, но и всеки обект и вложено свойство вътре в него. Ако заредите масив от **10 000 записа** от API, които само показвате в таблица без да редактирате отделните им полета, дълбоката реактивност хаби излишна памет и CPU.

* **Решение (`shallowRef`):** Следи **само презаписването на `.value`** (`items.value = newItems`), без да обвива вътрешните елементи в Proxy:
```vue
<script setup lang="ts">
import { shallowRef } from 'vue';

// Бързо и леко за големи таблици от базата данни
const hugeReportList = shallowRef<any[]>();

async function loadReport() {
  const res = await fetch('/api/reports/all');
  // При презаписване на .value интерфейсът се обновява мигновено!
  hugeReportList.value = await res.json();
}
</script>
```

---

## 2. Оптимизация на Шаблона с `v-once` и `v-memo`

1. **`v-once` (Рендерирай само веднъж):**
   * Указва на Vue да изрисува елемента при първоначалното зареждане и след това да го третира като **чист статичен HTML**, без никога повече да го проверява при обновяване на компонента.
2. **`v-memo="[dep1, dep2]"` (Условно пропускане на рендер):**
   * Полезно в големи `v-for` списъци: елементът се пререндерира **само ако стойностите в масива на `v-memo` се променят**.

```vue
<template>
  <!-- 1. Този блок никога няма да се преизчислява след първия рендер -->
  <footer v-once>
    <p>Общи условия и политика за поверителност v2.4</p>
  </footer>

  <!-- 2. Редът в списъка се обновява САМО ако се промени избраното ID или статусът -->
  <div
    v-for="item in items"
    :key="item.id"
    v-memo="[item.id === selectedId, item.completed]"
  >
    {{ item.title }}
  </div>
</template>
```

---

## 3. Асинхронни Компоненти (`defineAsyncComponent`) и Route Lazy Loading

За да не принуждавате потребителя да изтегля целия код на приложението при отваряне на началната страница:
* **Във Vue Router:** Винаги дефинирайте страниците чрез динамичен импорт: `component: () => import('@/views/AdminPanel.vue')`. Vite автоматично разделя тези страници в отделни малки `.js` парчета (Code Splitting).
* **Тежки модални прозорци или графики:** Зареждайте ги чак когато потрябват с `defineAsyncComponent`:
```vue
<script setup lang="ts">
import { ref, defineAsyncComponent } from 'vue';

// Кодът на HeavyChart.vue ще се изтегли от сървъра ЧАК когато showChart стане true!
const HeavyChart = defineAsyncComponent(() => import('@/components/HeavyChart.vue'));
const showChart = ref(false);
</script>

<template>
  <button @click="showChart = true">Покажи графиката</button>
  <HeavyChart v-if="showChart" />
</template>
```

---

## 4. Кредит за Правилно `:key` в `v-for`

Никога не използвайте индекса на масива (`:key="index"`) при списъци, които могат да се сортират, филтрират или изтриват — това кара Vue да преизползва грешни DOM възли и води до визуални бъгове. Винаги подавайте **уникално ID от базата данни** (`:key="item.id"`).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 04-01. Vue Router & Pinia — Syntax](04-01-Syntax-Vue-Router-And-Pinia.md) | [➡️ Следваща: 97. Vue 3 Cheat Sheet](97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
