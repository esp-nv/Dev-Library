[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [➡️ Следваща: 01-00. Single-File Components, Templates & Directives](01-00-Vue-Templates-And-Directives.md)

---

# 🟩 00-Intro. Vue 3 Architecture & Сравнение с React / ASP.NET

> **Резюме:** **Vue 3** е прогресивна JavaScript рамка за изграждане на потребителски интерфейси, известна със своята интуитивност, ясно разделение между логика, шаблон и стилове в един файл (`.vue`), и автоматична система за реактивност, базирана на JavaScript **Proxy** обекти.

---

## 1. Как Работи Vue 3 Под Капака? (Proxy Реактивност срещу React)

Ако сте идвали от **React**, там при промяна на състоянието (`setState`) React изпълнява функцията на целия компонент отначало и сравнява Virtual DOM дървото.

**Vue 3 работи по различен, много прецизен начин:**
* Вместо да ви кара да викате `setCount(count + 1)`, във Vue просто променяте стойността директно: **`count.value++`**.
* Vue обвива данните ви в нативни JavaScript **`Proxy` обекти**. Когато прочетете дадена променлива в HTML шаблона, Vue автоматично записва кой точно DOM елемент зависи от нея.
* Когато промените променливата, Proxy прехваща промяната и **обновява директно само засегнатия елемент на екрана**, без да преизчислява целия компонент!

---

## 2. Анатомия на Един Vue Компонент (Single-File Component — `.vue`)

За разлика от React (където HTML, JS и CSS често са смесени в един `.tsx` файл), във Vue всеки компонент е файл с разширение **`.vue`**, разделен на три ясни секции — много близко до **Blazor (`.razor`)** в .NET:

```vue
<!-- 1. ЛОГИКА (TypeScript + Composition API с <script setup>) -->
<script setup lang="ts">
import { ref } from 'vue';

// Създаваме реактивна променлива (аналог на useState(0) в React)
const count = ref(0);

function increment() {
  // В <script> достъпваме стойността чрез .value
  count.value++;
}
</script>

<!-- 2. ВИЗУАЛЕН ШАБЛОН (Чист HTML + Vue директиви) -->
<template>
  <button class="btn" @click="increment">
    <!-- В <template> Vue автоматично разопакова .value! -->
    Натиснато: {{ count }} пъти
  </button>
</template>

<!-- 3. ЛОКАЛНИ СТИЛОВЕ (scoped гарантира, че CSS важи САМО за този компонент!) -->
<style scoped>
.btn {
  padding: 10px 18px;
  background-color: #10b981;
  color: white;
  border-radius: 8px;
}
</style>
```

---

## 3. Сравнителна Таблица: Vue 3 срещу React и ASP.NET Core

| Концепция | Vue 3 (`<script setup>`) | React | ASP.NET Core (Blazor / Razor) |
| :--- | :--- | :--- | :--- |
| **Файлов формат** | `.vue` (SFC: `<script>`, `<template>`, `<style>`) | `.tsx` (JSX) | `.razor` (`@code { ... }` + HTML) |
| **Реактивно състояние** | `const x = ref(0)` / `reactive({})` | `const [x, setX] = useState(0)` | Обикновено C# поле + `StateHasChanged()` |
| **Изчислени стойности** | `computed(() => a + b)` (автоматично кеширане) | `useMemo(() => a + b, [a, b])` | C# Property (`int Sum => A + B;`) |
| **Двупосочно свързване на форми** | `v-model="email"` (вградено!) | `value={email} onChange={...}` | `@bind="email"` |
| **Условно рендериране** | `v-if="isLoggedIn"` / `v-else` | `{isLoggedIn ? <A /> : <B />}` | `@if (isLoggedIn) { ... }` |
| **Цикъл върху списък** | `v-for="item in items" :key="item.id"` | `items.map(item => <Li key={item.id} />)` | `@foreach (var item in items)` |
| **Официален Router** | **Vue Router** (вграден в екосистемата) | React Router / Next.js | `@page "/route"` |
| **Глобално състояние** | **Pinia** (официален Store) | Zustand / Redux Toolkit | Scoped DI Service (`builder.Services.AddScoped`) |

---

## 4. Защо `<script setup>` е Модерният Стандарт във Vue 3?

В по-стари туториали ще срещнете т.нар. *Options API* (`export default { data() {}, methods: {} }`). В съвременната разработка с Vue 3 и TypeScript използваме **`<script setup lang="ts">`** (Composition API), защото:
1. Всяка променлива или функция, декларирана в `<script setup>`, **автоматично е достъпна в `<template>`** (без излишен `return { ... }`).
2. Осигурява пълна, безпроблемна **TypeScript типизация** за `props` и събития.
3. Позволява изнасяне на преизползваема логика в чисти функции, наречени **Composables** (аналог на Custom Hooks в React).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [➡️ Следваща: 01-00. Single-File Components, Templates & Directives](01-00-Vue-Templates-And-Directives.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
