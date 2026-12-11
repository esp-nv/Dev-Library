[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 03-01. Component Communication, Slots & Composables — Syntax](03-01-Syntax-Components-Slots-And-Composables.md) | [➡️ Следваща: 04-01. Vue Router & Pinia — Syntax](04-01-Syntax-Vue-Router-And-Pinia.md)

---

# 🟩 04-00. Vue Router & Global State Management с Pinia (Теория)

> **Резюме:** За разлика от React (където избирате между външни библиотеки като React Router, Zustand или Redux), **Vue 3** разполага с официално поддържани, тясно интегрирани решения: **Vue Router** за клиентска SPA навигация и защита на маршрути (**Navigation Guards**), и **Pinia** за споделено глобално състояние (аналог на Scoped DI Services в ASP.NET Core или Zustand в React).

---

## 1. Как Работи Vue Router?

**Vue Router** свързва URL адресите в браузъра с конкретни `.vue` компоненти (наричани по конвенция *Views* и поставени в папка `src/views/`), без да презарежда страницата:

| Елемент на Vue Router | Какво прави | Аналог в React Router / ASP.NET |
| :--- | :--- | :--- |
| **`createRouter(...)`** | Създава инстанцията на рутера с дефиниран масив `routes` | `createBrowserRouter(...)` / `MapControllerRoute` |
| **`<RouterView />`** | Мястото в шаблона (`App.vue`), където се зарежда текущата страница | `<Outlet />` в React / `@RenderBody()` в Razor |
| **`<RouterLink to="/about">`** | Линк за навигация без презареждане + автоматично добавя CSS клас `.router-link-active` | `<NavLink to="/about">` |
| **`useRoute()`** | Връща информация за **текущия URL** (`route.params.id`, `route.query.page`) | `useParams()` + `useSearchParams()` |
| **`useRouter()`** | Предоставя методи за **програмна навигация** (`router.push('/login')`, `router.back()`) | `useNavigate()` |
| **`router.beforeEach(...)`** | **Navigation Guard** — функция, която прехваща всяко преминаване към нов маршрут | ASP.NET Core Authorization Filter / Middleware |

---

## 2. Глобално Състояние с Pinia (`defineStore`)

Когато много независими компоненти трябва да четат и променят едни и същи данни (например влезлият потребител, количката за пазаруване или темата на сайта), подаването на `props` през 5 нива става неудобно. Тук използваме **Pinia**.

### Setup Store Синтаксис (Най-модерният и лесен начин в Pinia):
В Pinia можете да дефинирате Store по същия начин, по който пишете `<script setup>`:
* **`ref()`** променливите стават **State** (данните на хранилището).
* **`computed()`** свойствата стават **Getters** (изчислени стойности).
* Обикновените **функции** стават **Actions** (методи, които променят състоянието или викат API).

> **Критично правило при използване на Pinia Store:** Когато извличате променливи (`state` или `getters`) от Store в компонент, **никога не ги деструктурирайте директно** (`const { user } = useAuthStore()`), защото ще загубят реактивността си! Вместо това използвайте помощната функция **`storeToRefs(store)`** за данните, а функциите (Actions) можете да деструктурирате директно.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Vue 3](README.md) | [⬅️ Предишна: 03-01. Component Communication, Slots & Composables — Syntax](03-01-Syntax-Components-Slots-And-Composables.md) | [➡️ Следваща: 04-01. Vue Router & Pinia — Syntax](04-01-Syntax-Vue-Router-And-Pinia.md)

© 2026 Dev-Library / 🟩 Vue 3 Architecture
