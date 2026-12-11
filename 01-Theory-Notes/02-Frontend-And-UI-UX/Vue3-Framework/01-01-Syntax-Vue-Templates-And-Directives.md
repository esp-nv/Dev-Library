[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 01-00. Vue Templates & Directives](01-00-Vue-Templates-And-Directives.md) | [➡️ Следваща: 02-00. Reactivity System & Lifecycle](02-00-Reactivity-And-Lifecycle.md)

---

# 🟩 01-01. Vue Templates, Directives & `v-model` — Syntax

> **Резюме:** Пълен, работещ `.vue` компонент с подробни обясняващи коментари за начинаещи: демонстрира динамични атрибути (`:disabled`, `:class`), условно рендериране (`v-if` / `v-else`), списъци (`v-for` с `:key`) и форми с двупосочно свързване (**`v-model.trim`**, **`v-model.number`** и **`@submit.prevent`**).

---

## 1. Пълен Компонент за Управление на Задачи (`TaskManager.vue`)

```vue
<script setup lang="ts">
// Импортираме ref от vue, за да създаваме реактивни променливи
import { ref } from 'vue';

// Описваме TypeScript интерфейс за една задача
interface Task {
  id: number;
  title: string;
  priority: number;
  done: boolean;
}

// 1. Реактивни променливи, свързани с полетата на формата чрез v-model
const newTitle = ref('');
const newPriority = ref(1);
const showOnlyPending = ref(false);

// 2. Реактивен масив със задачи
const tasks = ref<Task[]>([
  { id: 1, title: 'Научи основните директиви във Vue 3', priority: 1, done: true },
  { id: 2, title: 'Свържи форма с v-model', priority: 2, done: false },
]);

// Функция за добавяне на нова задача (вика се при @submit.prevent)
function addTask() {
  // В <script> винаги достъпваме и променяме ref променливите чрез .value
  if (newTitle.value.length < 3) return;

  tasks.value.push({
    id: Date.now(), // Уникално ID за :key
    title: newTitle.value,
    priority: newPriority.value,
    done: false,
  });

  // Изчистваме полетата на формата — интерфейсът се обновява автоматично!
  newTitle.value = '';
  newPriority.value = 1;
}

// Функция за изтриване на задача по ID
function removeTask(id: number) {
  tasks.value = tasks.value.filter((task) => task.id !== id);
}
</script>

<template>
  <section class="container">
    <h2>Списък със задачи ({{ tasks.length }})</h2>

    <!-- @submit.prevent автоматично спира презареждането на страницата -->
    <form @submit.prevent="addTask" class="task-form">
      <!-- v-model.trim свързва input-а двупосочно и автоматично трие интервалите в края -->
      <input
        v-model.trim="newTitle"
        type="text"
        placeholder="Въведете нова задача (мин. 3 символа)..."
      />

      <!-- v-model.number преобразува текста от полето в истинско число -->
      <input
        v-model.number="newPriority"
        type="number"
        min="1"
        max="5"
      />

      <!-- :disabled (съкратено от v-bind:disabled) блокира бутона, ако текстът е къс -->
      <button type="submit" :disabled="newTitle.length < 3">
        Добави
      </button>
    </form>

    <!-- Checkbox с v-model — стойността му автоматично става true или false -->
    <label class="filter-label">
      <input type="checkbox" v-model="showOnlyPending" />
      Покажи само незавършените задачи
    </label>

    <!-- v-if / v-else: Ако списъкът е празен, показваме съобщение вместо списъка -->
    <p v-if="tasks.length === 0" class="empty-msg">
      Нямате добавени задачи. Създайте първата от формата горе!
    </p>

    <ul v-else class="task-list">
      <!-- v-for минава през масива. :key е ЗАДЪЛЖИТЕЛЕН за правилно обновяване на DOM -->
      <li
        v-for="task in tasks"
        :key="task.id"
        v-show="!showOnlyPending || !task.done"
        :class="{ completed: task.done }"
      >
        <label>
          <!-- Директно двупосочно свързване към свойството task.done -->
          <input type="checkbox" v-model="task.done" />
          <span>[Приоритет {{ task.priority }}] {{ task.title }}</span>
        </label>

        <!-- @click (съкратено от v-on:click) извиква функцията с параметър task.id -->
        <button @click="removeTask(task.id)" class="delete-btn">Изтрий</button>
      </li>
    </ul>
  </section>
</template>

<style scoped>
.container {
  max-width: 540px;
  margin: 0 auto;
  font-family: system-ui, sans-serif;
}
.task-form {
  display: flex;
  gap: 8px;
  margin-bottom: 12px;
}
.task-form input[type='text'] {
  flex: 1;
  padding: 8px;
}
.task-list {
  list-style: none;
  padding: 0;
}
.task-list li {
  display: flex;
  justify-content: space-between;
  padding: 8px 0;
  border-bottom: 1px solid #e2e8f0;
}
/* Този клас се добавя динамично от :class="{ completed: task.done }" */
.completed span {
  text-decoration: line-through;
  color: #94a3b8;
}
.delete-btn {
  color: #dc2626;
  background: none;
  border: none;
  cursor: pointer;
}
</style>
```

---

## 2. Динамично Стилизиране (`:class` и `:style`) — Бързи Примери

```vue
<script setup lang="ts">
import { ref } from 'vue';

const isActive = ref(true);
const hasError = ref(false);
const fontSizePx = ref(16);
</script>

<template>
  <!-- 1. Обектен синтаксис за :class — добавя класа, ако стойността е true -->
  <div :class="{ 'bg-green-100': isActive, 'border-red-500': hasError }">
    Динамични CSS класове
  </div>

  <!-- 2. Inline стилове с :style (използваме camelCase имена на CSS свойствата) -->
  <p :style="{ fontSize: fontSizePx + 'px', fontWeight: isActive ? 'bold' : 'normal' }">
    Динамичен размер на шрифта
  </p>
</template>
```
[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 01-00. Vue Templates & Directives](01-00-Vue-Templates-And-Directives.md) | [➡️ Следваща: 02-00. Reactivity System & Lifecycle](02-00-Reactivity-And-Lifecycle.md)
