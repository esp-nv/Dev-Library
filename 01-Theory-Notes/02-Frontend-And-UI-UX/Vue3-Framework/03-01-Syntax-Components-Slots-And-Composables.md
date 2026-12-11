[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 03-00. Component Communication, Slots & Composables](03-00-Components-Slots-And-Composables.md) | [➡️ Следваща: 04-00. Vue Router & Global State Management с Pinia](04-00-Vue-Router-And-Pinia.md)

---

# 🟩 03-01. Component Communication, Slots & Composables — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: типизирани **`defineProps`** (с `withDefaults`) и **`defineEmits`**, двупосочно свързване на собствен компонент с **`defineModel()`**, гъвкава карта с именувани слотове (**`<slot name="header">`**) и преизползваем **Composable (`useFetch.ts`)** за заявки към API.

---

## 1. Дъщерен Компонент с `defineProps` и `defineEmits` (`ProductCard.vue`)

```vue
<script setup lang="ts">
// 1. Дефинираме какви данни (props) очаква компонентът от родителя.
// withDefaults задава стойности по подразбиране за незадължителните полета (с '?').
const props = withDefaults(
  defineProps<{
    id: number;
    title: string;
    price: number;
    inStock?: boolean;
  }>(),
  {
    inStock: true, // Ако родителят не подаде inStock, по подразбиране е true
  }
);

// 2. Дефинираме какви събития може да излъчи този компонент нагоре към родителя
const emit = defineEmits<{
  // Събитие 'add-to-cart', което изпраща id на продукта (тип number)
  'add-to-cart': [productId: number];
  // Събитие 'delete', което също подава productId
  delete: [productId: number];
}>();

function handleBuyClick() {
  // Излъчваме събитието към родителя с конкретния аргумент
  emit('add-to-cart', props.id);
}
</script>

<template>
  <article class="card">
    <h3>{{ props.title }}</h3>
    <p>Цена: {{ props.price.toFixed(2) }} €</p>

    <button :disabled="!props.inStock" @click="handleBuyClick">
      {{ props.inStock ? 'Купи' : 'Изчерпан' }}
    </button>

    <!-- Можем да извикаме emit директно и от @click в шаблона -->
    <button @click="emit('delete', props.id)" class="danger">
      Премахни
    </button>
  </article>
</template>
```

---

## 2. Именувани Слотове (`BaseCard.vue` + Използване в Родителя)

```vue
<!-- ========================================================================
     Файл 1: BaseCard.vue (Преизползваема обвивка със слотове)
     ======================================================================== -->
<template>
  <div class="base-card">
    <!-- Именуван слот 'header' — рендерира се само ако родителят подаде съдържание ($slots.header) -->
    <header v-if="\$slots.header" class="card-header">
      <slot name="header" />
    </header>

    <!-- Default (основен) слот — приема всичко останало вътре в <BaseCard> -->
    <div class="card-body">
      <slot>
        <!-- Резервен текст (Fallback), ако родителят остави тага празен -->
        Няма въведено съдържание.
      </slot>
    </div>

    <!-- Именуван слот 'footer' за бутони за действие -->
    <footer v-if="\$slots.footer" class="card-footer">
      <slot name="footer" />
    </footer>
  </div>
</template>
```

```vue
<!-- ========================================================================
     Файл 2: ParentView.vue (Как родителят пълни слотовете)
     ======================================================================== -->
<script setup lang="ts">
import BaseCard from './BaseCard.vue';
</script>

<template>
  <BaseCard>
    <!-- #header е съкратен запис на v-slot:header -->
    <template #header>
      <h2>Потвърждение на поръчка</h2>
    </template>

    <!-- Всичко извън именуваните <template> отива в основния (default) слот -->
    <p>Сигурни ли сте, че искате да финализирате плащането?</p>

    <template #footer>
      <button>Потвърди</button>
      <button>Отказ</button>
    </template>
  </BaseCard>
</template>
```

---

## 3. Преизползваем Composable за API Заявки (`src/composables/useFetch.ts`)

```ts
// Файл: src/composables/useFetch.ts
// Преизползваема реактивна функция за зареждане на данни от REST API (напр. ASP.NET Web API)
import { ref, onMounted } from 'vue';

// Използваме TypeScript Generic <T>, за да знаем точния тип на данните (напр. Product[])
export function useFetch<T>(url: string) {
  const data = ref<T | null>(null);
  const error = ref<string | null>(null);
  const isLoading = ref(true);

  async function execute() {
    isLoading.value = true;
    error.value = null;

    try {
      const response = await fetch(url);
      if (!response.ok) {
        throw new Error(`HTTP грешка! Статус: ${response.status}`);
      }
      data.value = (await response.json()) as T;
    } catch (err) {
      error.value = err instanceof Error ? err.message : 'Неизвестна мрежова грешка';
    } finally {
      isLoading.value = false;
    }
  }

  // Автоматично стартираме заявката при монтиране на компонента, който ползва този Composable
  onMounted(execute);

  // Връщаме реактивните състояния и функция за ръчно презареждане (refetch)
  return { data, error, isLoading, refetch: execute };
}
```

### Как използваме `useFetch` в компонент (`UsersList.vue`):
```vue
<script setup lang="ts">
import { useFetch } from '@/composables/useFetch';

interface User {
  id: number;
  name: string;
}

// Само с 1 ред получаваме реактивни data, isLoading, error и refetch!
const { data: users, isLoading, error, refetch } = useFetch<User[]>('/api/users');
</script>

<template>
  <div>
    <button @click="refetch">Обнови списъка</button>
    <p v-if="isLoading">Зареждане на потребители...</p>
    <p v-else-if="error" class="text-red-600">{{ error }}</p>
    <ul v-else>
      <li v-for="user in users" :key="user.id">{{ user.name }}</li>
    </ul>
  </div>
</template>
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 03-00. Component Communication, Slots & Composables](03-00-Components-Slots-And-Composables.md) | [➡️ Следваща: 04-00. Vue Router & Global State Management с Pinia](04-00-Vue-Router-And-Pinia.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
