[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 01-01. React Core, JSX & Styling — Syntax](01-01-Syntax-React-Core-JSX-And-Components.md) | [➡️ Следваща: 02-01. React Router & SPA Navigation — Syntax](02-01-Syntax-React-Router-And-SPA-Navigation.md)

---

# ⚛️ 02-00. React Router & SPA Navigation (Теория)

> **Резюме:** В Single Page Applications (SPA) навигацията между страниците се извършва изцяло в браузъра без презареждане на HTML документа. Този урок разглежда как **React Router** използва браузърния **History API**, как се изграждат йерархични интерфейси чрез **Nested Routes и `<Outlet />`**, как се управляват динамични параметри и филтри в URL адреса и как се защитават частните маршрути с **Auth Guards** и **Route-Based Code Splitting**.

---

## 1. Как Работи Клиентската Маршрутизация (Client-Side Routing)?

При класическите многостранични уебсайтове (MPA) всеки клик върху `<a href="/catalog">` изпраща HTTP заявка към сървъра и презарежда цялата страница. В React това би унищожило текущото състояние в паметта (`state`, контексти, кеш).

**React Router** прехваща кликовете чрез компонентите `<Link>` и `<NavLink>` и използва вградения в браузъра **History API** (`window.history.pushState()` и събитието `popstate`):
1. Променя URL адреса в адресната лента без мрежова заявка.
2. Съпоставя новия път с дървото от дефинирани маршрути (Route Matching).
3. Подменя единствено променената част от компонентното дърво, запазвайки навигационната лента и глобалното състояние.

> **Важно за Production Deployment:** Тъй като маршрутите съществуват само в JavaScript, при директно отваряне на `https://example.com` сървърът (Nginx, Vercel, Netlify, ASP.NET) трябва да бъде конфигуриран да връща главния `index.html` за всички неизвестни пътища (**SPA Fallback**), за да може React Router да поеме маршрута.

---

## 2. Вложени Маршрути (Nested Routes) и `<Outlet />`

Модерните уеб приложения имат споделени обвивки (Layouts) — например основен Header + Footer за публичната част и странично меню (Sidebar) за административния панел.

* **Родителски маршрут (Layout Route):** Рендерира общата рамка и поставя специалния маркер **`<Outlet />`** на мястото, където трябва да се изобрази активният дъщерен екран.
* **Index Route (`index: true`):** Дъщерният маршрут по подразбиране, който се рендерира в `<Outlet />`, когато URL адресът съвпада точно с пътя на родителя (напр. `/dashboard`).
* **Catch-All / 404 Route (`path: '*'`):** Улавя всички несъществуващи адреси и показва страница *„404 Not Found“*.

---

## 3. URL Адресът като Източник на Истината (`Params` срещу `SearchParams`)

Съхраняването на навигационното състояние в URL адреса позволява на потребителите да споделят линкове, да запазват отметки (Bookmarks) и да използват бутоните *Back / Forward* на браузъра:

| Механизъм | Синтаксис в URL | Hook в React Router | Кога се използва |
| :--- | :--- | :--- | :--- |
| **Route Parameters** | `/products/:productId` | `useParams()` | Задължителна идентификация на конкретен ресурс или страница |
| **Query Strings (Search Params)** | `/products?category=laptops&sort=asc` | `useSearchParams()` | Опционални филтри, търсене, сортиране и странициране (Pagination) |
| **Location State** | *(Скрито в `history.state`)* | `useLocation().state` | Предаване на временни данни при пренасочване (напр. `from` URL преди Login) |

---

## 4. Защита на Маршрути (Route Guards) и Lazy Loading

1. **Protected Routes (Auth Guards):** В React Router защитата се реализира чрез обвиващ Layout компонент (`<RequireAuth />`). Той проверява състоянието на автентикация — ако потребителят не е влязъл, връща декларативно `<Navigate to="/login" state={{ from: location }} replace />`. Атрибутът **`replace`** заменя текущия запис в историята, за да не попада потребителят в безкраен цикъл при натискане на бутона *Back*.
2. **Route-Based Code Splitting (`lazy`):** Вместо потребителят да изтегля кода на административния панел още при влизане в началната страница, всеки маршрут се зарежда мързеливо едва при посещението му.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 01-01. React Core, JSX & Styling — Syntax](01-01-Syntax-React-Core-JSX-And-Components.md) | [➡️ Следваща: 02-01. React Router & SPA Navigation — Syntax](02-01-Syntax-React-Router-And-SPA-Navigation.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
