[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 02-00. Reactivity System & Lifecycle](02-00-Reactivity-And-Lifecycle.md) | [➡️ Следваща: 03-00. Component Communication, Slots & Composables](03-00-Components-Slots-And-Composables.md)

---

# 🟩 02-01. Reactivity System & Lifecycle — Syntax

> **Резюме:** Практически примери с подробни коментари за начинаещи: работа с **`ref()`** и **`reactive()`**, кеширано филтриране и изчисляване на сума с **`computed()`**, автоматично търсене с Debounce чрез **`watch()`** и управление на ресурси в **`onMounted` / `onUnmounted`**.

---

## 1. Количка за Пазаруване с `ref()` и `computed()` (`ShoppingCart.vue`)

```vue
<script setup lang="ts">
// Импортираме ref и computed от ядрото на Vue
import { ref, computed } from 'vue';

interface CartItem {
  id: number;
  name: string;
  price: number;
  quantity: number;
}

// 1. Основно реактивно състояние (масив от продукти в количката)
const items = ref<CartItem[]>([
  { id: 1, name: 'Безжични слушалки', price: 120, quantity: 1 },
  { id: 2, name: 'USB-C Кабел', price: 15, quantity: 2 },
]);

// Код за отстъпка, свързан с input поле
const promoCode = ref('');

// 2. COMPUTED: Автоматично пресмята сумата преди отстъпка.
// Кешира се и се преизчислява САМО когато items.value се промени!
const subtotal = computed(() => {
  return items.value.reduce((sum, item) => sum + item.price * item.quantity, 0);
});

// 3. COMPUTED: Изчислява крайната сума с 10% отстъпка при валиден промо код
const finalTotal = computed(() => {
  const hasDiscount = promoCode.value.trim().toUpperCase() === 'VUE10';
  return hasDiscount ? subtotal.value * 0.9 : subtotal.value;
});

function increaseQty(item: CartItem) {
  // Тъй като items е ref, Vue прави и вложените му обекти дълбоко реактивни!
  item.quantity++;
}
</script>

<template>
  <div class="cart-box">
    <h3>Вашата количка</h3>

    <ul>
      <li v-for="item in items" :key="item.id">
        <span>{{ item.name }} ({{ item.price }} €)</span>
        <div>
          <strong>x{{ item.quantity }}</strong>
          <button @click="increaseQty(item)">+1</button>
        </div>
      </li>
    </ul>

    <div class="promo">
      <input v-model="promoCode" placeholder="Промо код (опитайте VUE10)" />
    </div>

    <!-- В <template> четем computed стойностите директно без .value -->
    <p>Междинна сума: {{ subtotal.toFixed(2) }} €</p>
    <p class="total">Крайна цена: {{ finalTotal.toFixed(2) }} €</p>
  </div>
</template>
```

---

## 2. Наблюдаване на Промени с `watch()` и Търсене с Изчакване (Debounce)

```vue
<script setup lang="ts">
import { ref, watch } from 'vue';

const searchQuery = ref('');
const results = ref<string[]>([]);
const isSearching = ref(false);

// Съхраняваме ID на таймера, за да го отменяме при бързо писане
let debounceTimer: ReturnType<typeof setTimeout> | null = null;

// watch следи всяко изменение на searchQuery
watch(searchQuery, (newQuery, oldQuery) => {
  console.log(`Търсенето се промени от "${oldQuery}" на "${newQuery}"`);

  // Ако има стартиран предишен таймер, го спираме
  if (debounceTimer) clearTimeout(debounceTimer);

  // Ако полето е празно, изчистваме резултатите веднага
  if (!newQuery.trim()) {
    results.value = [];
    return;
  }

  isSearching.value = true;

  // Изчакваме 400ms след последния натиснат клавиш преди да пратим заявка
  debounceTimer = setTimeout(async () => {
    // Симулираме API отговор
    results.value = [`Резултат 1 за "${newQuery}"`, `Резултат 2 за "${newQuery}"`];
    isSearching.value = false;
  }, 400);
});
</script>

<template>
  <div>
    <input v-model="searchQuery" placeholder="Търсете продукт..." />
    <p v-if="isSearching">Търсене...</p>
    <ul v-else>
      <li v-for="(res, index) in results" :key="index">{{ res }}</li>
    </ul>
  </div>
</template>
```

---

## 3. Жизнен Цикъл (`onMounted` и `onUnmounted`) — Часовник на Живо (`LiveClock.vue`)

```vue
<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue';

const currentTime = ref(new Date().toLocaleTimeString());
let intervalId: ReturnType<typeof setInterval>;

// Изпълнява се веднага щом компонентът се появи на екрана
onMounted(() => {
  console.log('Компонентът е монтиран в DOM — стартираме таймера.');
  intervalId = setInterval(() => {
    currentTime.value = new Date().toLocaleTimeString();
  }, 1000);
});

// Изпълнява се когато потребителят затвори компонента или смени страницата
onUnmounted(() => {
  console.log('Компонентът се премахва — почистваме таймера!');
  // ЗАДЪЛЖИТЕЛНО чистим интервала, иначе ще продължи да работи във фонов режим
  clearInterval(intervalId);
});
</script>

<template>
  <p>Текущ час: <strong>{{ currentTime }}</strong></p>
</template>
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 02-00. Reactivity System & Lifecycle](02-00-Reactivity-And-Lifecycle.md) | [➡️ Следваща: 03-00. Component Communication, Slots & Composables](03-00-Components-Slots-And-Composables.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
