[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 04-00. Vue Router & Pinia](04-00-Vue-Router-And-Pinia.md) | [➡️ Следваща: 96. Performance & Reactivity Optimization](96-Performance-And-Reactivity-Optimization.md)

---

# 🟩 04-01. Vue Router & Global State Management с Pinia — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: създаване на **Pinia Auth Store** (`src/stores/authStore.ts`), конфигуриране на **Vue Router** с динамични параметри, мързеливо зареждане (Lazy Loading) и **Navigation Guard (`beforeEach`)**, и използването им в компоненти със **`storeToRefs()`**.

---

## 1. Дефиниране на Pinia Store (`src/stores/authStore.ts`)

```ts
// Файл: src/stores/authStore.ts
import { ref, computed } from 'vue';
import { defineStore } from 'pinia';

interface User {
  id: number;
  name: string;
  email: string;
}

// Създаваме Store с уникално име 'auth' и Setup функция (като <script setup>)
export const useAuthStore = defineStore('auth', () => {
  // 1. STATE (Реактивни данни)
  const user = ref<User | null>(null);
  const token = ref<string | null>(localStorage.getItem('token'));

  // 2. GETTERS (Изчислени свойства — кешират се автоматично)
  const isAuthenticated = computed(() => Boolean(token.value));
  const userGreeting = computed(() =>
    user.value ? `Здравей, ${user.value.name}!` : 'Гост'
  );

  // 3. ACTIONS (Методи за вход, изход и зареждане на профил)
  async function login(email: string, password: string) {
    // Тук би имало реална POST заявка към бекенд (напр. ASP.NET Core /api/auth/login)
    if (email && password) {
      const fakeToken = 'jwt-token-12345';
      token.value = fakeToken;
      user.value = { id: 1, name: 'Иван Петров', email };
      localStorage.setItem('token', fakeToken);
    }
  }

  function logout() {
    user.value = null;
    token.value = null;
    localStorage.removeItem('token');
  }

  // ЗАДЪЛЖИТЕЛНО връщаме всичко, което искаме да е публично достъпно в компонентите
  return {
    user,
    token,
    isAuthenticated,
    userGreeting,
    login,
    logout,
  };
});
```

---

## 2. Конфигурация на Vue Router + Защита на Маршрути (`src/router/index.ts`)

```ts
// Файл: src/router/index.ts
import { createRouter, createWebHistory } from 'vue-router';
import { useAuthStore } from '@/stores/authStore';
import HomeView from '@/views/HomeView.vue';

const router = createRouter({
  // Използва стандартния браузърен History API (чисти URL адреси без '#')
  history: createWebHistory(import.meta.env.BASE_URL),

  routes: [
    {
      path: '/',
      name: 'home',
      component: HomeView,
    },
    {
      path: '/login',
      name: 'login',
      // Lazy Loading: файлът LoginView.vue се изтегля чак когато потребителят отвори /login
      component: () => import('@/views/LoginView.vue'),
    },
    {
      // Динамичен маршрут с параметър :id (достъпен чрез route.params.id)
      path: '/products/:id',
      name: 'product-details',
      component: () => import('@/views/ProductDetailsView.vue'),
    },
    {
      path: '/dashboard',
      name: 'dashboard',
      component: () => import('@/views/DashboardView.vue'),
      // Маркираме този маршрут като защитен чрез обекта meta
      meta: { requiresAuth: true },
    },
  ],
});

// NAVIGATION GUARD: Изпълнява се автоматично ПРЕДИ всяко преминаване към нов маршрут
router.beforeEach((to) => {
  const authStore = useAuthStore();

  // Ако целевата страница изисква вход (meta.requiresAuth) и потребителят НЕ е логнат:
  if (to.meta.requiresAuth && !authStore.isAuthenticated) {
    // Пренасочваме го към страницата за вход
    return { name: 'login' };
  }

  // Ако всичко е наред, навигацията продължава нормално
  return true;
});

export default router;
```

---

## 3. Използване на Pinia и Vue Router в Компоненти (`Navbar.vue` & `ProductDetailsView.vue`)

```vue
<!-- ========================================================================
     Файл 1: src/components/Navbar.vue
     ======================================================================== -->
<script setup lang="ts">
import { storeToRefs } from 'pinia';
import { useRouter } from 'vue-router';
import { useAuthStore } from '@/stores/authStore';

const router = useRouter();
const authStore = useAuthStore();

// ВАЖНО: Използваме storeToRefs() за state и getters, за да запазим реактивността!
const { isAuthenticated, userGreeting } = storeToRefs(authStore);

// Функциите (actions) можем да деструктурираме директно без storeToRefs
const { logout } = authStore;

function handleLogout() {
  logout();
  // Програмна навигация към началната страница след изход
  router.push({ name: 'home' });
}
</script>

<template>
  <nav class="navbar">
    <!-- RouterLink не презарежда страницата и автоматично слага клас .router-link-active -->
    <RouterLink to="/">Начало</RouterLink>
    <RouterLink to="/dashboard">Табло</RouterLink>

    <div class="auth-section">
      <span>{{ userGreeting }}</span>
      <button v-if="isAuthenticated" @click="handleLogout">Изход</button>
      <RouterLink v-else to="/login">Вход</RouterLink>
    </div>
  </nav>
</template>
```

```vue
<!-- ========================================================================
     Файл 2: src/views/ProductDetailsView.vue (Четене на :id от URL)
     ======================================================================== -->
<script setup lang="ts">
import { useRoute } from 'vue-router';

// useRoute() ни дава достъп до текущия URL адрес и неговите параметри
const route = useRoute();

// Взимаме :id от /products/42
const productId = route.params.id;
</script>

<template>
  <section>
    <h1>Детайли за продукт № {{ productId }}</h1>
  </section>
</template>
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 04-00. Vue Router & Pinia](04-00-Vue-Router-And-Pinia.md) | [➡️ Следваща: 96. Performance & Reactivity Optimization](96-Performance-And-Reactivity-Optimization.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
