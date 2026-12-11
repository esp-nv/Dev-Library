[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 96. Performance & Reactivity Optimization](96-Performance-And-Reactivity-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 📋 97. Vue 3 Cheat Sheet (`<script setup>` & Ecosystem)

> **Резюме:** Бърз ежедневен справочник с CLI командите на Vue, всички основни директиви в `<template>`, функциите на Composition API, комуникацията между компоненти, Vue Router и Pinia.

---

## 1. CLI Команди (Създаване и Стартиране на Проект)

* **Създаване на нов Vue 3 проект (официален инструмент с TypeScript, Router, Pinia):** `npm create vue@latest`
* **Инсталиране на зависимости:** `npm install`
* **Стартиране на локален сървър за разработка (Vite):** `npm run dev`
* **Компилиране за Production (с TypeScript проверка):** `npm run build`

---

## 2. Директиви в `<template>`

* **Текстова интерполация:** `{{ message }}`
* **Динамичен атрибут (`v-bind`):** `:src="imageUrl"`, `:disabled="isLoading"`, `:class="{ active: isActive }"`
* **Слушател за събитие (`v-on`):** `@click="handleClick"`, `@submit.prevent="onSave"`, `@keyup.enter="onSearch"`
* **Двупосочно свързване:** `v-model="text"`, `v-model.trim="name"`, `v-model.number="age"`
* **Условно рендериране (DOM премахване):** `v-if="ok"`, `v-else-if="other"`, `v-else`
* **Условно скриване (CSS `display: none`):** `v-show="isOpen"`
* **Цикъл върху масив:** `v-for="item in items" :key="item.id"`
* **Именуван слот в родителя:** `<template #header>...</template>` (съкратено от `v-slot:header`)

---

## 3. Composition API (`<script setup lang="ts">`)

* **Реактивна стойност (всякакъв тип):** `const count = ref<number>(0)` *(в JS се ползва `count.value`, в HTML — `count`)*
* **Реактивен обект:** `const state = reactive({ loading: false, page: 1 })`
* **Кеширана изчислена стойност:** `const double = computed(() => count.value * 2)`
* **Наблюдател при промяна:** `watch(count, (newVal, oldVal) => { ... })`
* **Автоматичен наблюдател:** `watchEffect(() => { console.log(count.value) })`
* **Жизнен цикъл:** `onMounted(() => { ... })`, `onUnmounted(() => { ... })`
* **Дефиниране на входни данни (Props):** `const props = defineProps<{ title: string; count?: number }>()`
* **Дефиниране на изходящи събития (Emits):** `const emit = defineEmits<{ save: [id: number] }>()`
* **Двупосочен `v-model` върху собствен компонент:** `const modelValue = defineModel<string>()`

---

## 4. Vue Router & Pinia (Накратко)

* **Навигационен линк и изходен контейнер:** `<RouterLink to="/about">За нас</RouterLink>` и `<RouterView />`
* **Четене на URL параметър (`/users/:id`):** `const route = useRoute(); const id = route.params.id;`
* **Програмна навигация:** `const router = useRouter(); router.push('/dashboard');`
* **Дефиниране на Pinia Store:** `export const useCartStore = defineStore('cart', () => { ... return { ... } })`
* **Безопасно деструктуриране на Store:** `const { items, total } = storeToRefs(cartStore)`

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 96. Performance & Reactivity Optimization](96-Performance-And-Reactivity-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
