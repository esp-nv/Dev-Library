[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 97. Vue 3 Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

---

# 🛠️ 98. Common Errors, Edge Cases & Fixes (Vue 3)

> **Резюме:** Най-честите грешки и капани при работа с **Vue 3 Composition API**, защо се случват и как да ги избегнете.

---

## 1. Забравено `.value` в `<script setup>` (или излишно `.value` в `<template>`)

* **Причина:** В `<script setup>` променливата `const count = ref(0)` е обект-обвивка (`RefImpl`), а самата стойност стои в `.value`. Ако напишете `if (count === 5)`, сравнявате обекта с число и условието никога няма да е вярно! Обратно — в `<template>` Vue разопакова `.value` автоматично.
* **Решение:**
```vue
<script setup lang="ts">
import { ref } from 'vue';
const count = ref(0);

function check() {
  // В <script> ЗАДЪЛЖИТЕЛНО пишем .value
  if (count.value === 5) count.value = 0;
}
</script>

<template>
  <!-- В <template> пишем само count (без .value) -->
  <button @click="count++">{{ count }}</button>
</template>
```

---

## 2. Загуба на Реактивност при Деструктуриране на `reactive()` или Pinia Store

* **Причина:** Когато извадите примитивно свойство чрез деструктуриране (`const { user } = useAuthStore()` или `const { count } = reactive({ count: 0 })`), JavaScript копира моментната стойност, а не Proxy връзката — и интерфейсът спира да се обновява при промяна!
* **Решение:**
  * За **Pinia Store** винаги използвайте **`storeToRefs(store)`**.
  * За **`reactive()`** обекти използвайте **`toRefs(state)`** (или просто ползвайте `ref()`).

---

## 3. Използване на `v-if` и `v-for` на Един и Същ Елемент

* **Причина:** Във Vue 3 **`v-if` има по-висок приоритет от `v-for`**. Ако напишете `<li v-for="user in users" v-if="user.isActive">`, Vue първо ще се опита да провери `user.isActive`, преди `user` изобщо да е дефиниран от цикъла, което хвърля грешка `Cannot read properties of undefined`.
* **Решение:** Филтрирайте списъка предварително чрез **`computed()`** (това е и много по-бързо!) или обвийте `v-for` в `<template>`:
```vue
<script setup lang="ts">
import { ref, computed } from 'vue';
const users = ref([{ id: 1, name: 'Ана', isActive: true }]);

// ПРАВИЛНО: Филтрираме данните в computed свойство
const activeUsers = computed(() => users.value.filter((u) => u.isActive));
</script>

<template>
  <ul>
    <li v-for="user in activeUsers" :key="user.id">{{ user.name }}</li>
  </ul>
</template>
```

---

## 4. Директно Мутиране на `props` в Дъщерен Компонент

* **Причина:** Vue извежда предупреждение в конзолата `Attempting to mutate prop "..."` и промяната ще бъде презаписана при следващото обновяване на родителя.
* **Решение:** Използвайте `emit('update:value', newValue)` или модерния макрос **`defineModel()`**, ако искате двупосочно свързване между родител и дете.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 97. Vue 3 Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
