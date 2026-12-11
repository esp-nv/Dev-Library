[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-03-01. Angular Signals & RxJS — Syntax](03-03-01-Syntax-Angular-Architecture-DI-And-Signals.md) | [➡️ Следваща: 03-04-01. React Router & Angular Router — Syntax](03-04-01-Syntax-Client-Side-Routing-And-Guards.md)

---

# ⚛️ 03-04-00. Client-Side Routing & Navigation Guards (Теория)

> **Резюме:** В Single-Page Applications навигацията между екраните се извършва без презареждане на страницата от сървъра. Този урок разглежда механизма на **Browser History API (`pushState`)**, изискванията за **SPA Fallback на уеб сървъра**, проектирането на **Nested Routes (Вложени маршрути и Layout обвивки)**, **Route-Based Code Splitting (Lazy Loading)** и **Navigation Guards** за защита на маршрути.

---

## 1. Как Работи Client-Side Routing (`History API`)

В традиционните уеб сайтове промяната на `window.location.href` кара браузъра да изпрати нова HTTP `GET` заявка към сървъра. Клиентските рутери (**React Router**, **Angular Router**, **TanStack Router**) използват вградения в браузъра **HTML5 History API**:

1. Когато потребителят кликне върху `<Link to="/products/42">` (React) или `<a routerLink="/products/42">` (Angular), рутерът прехваща събитието (`e.preventDefault()`).
2. Извиква **`window.history.pushState(state, '', '/products/42')`**, което променя адреса в лентата на браузъра и добавя запис в историята, **без да изпраща заявка до сървъра**.
3. Рутерът сравнява новия URL път с конфигурираната таблица от маршрути и рендерира съответния компонент.
4. При натискане на бутоните **Back / Forward** на браузъра се задейства събитието `popstate`, на което рутерът реагира, като синхронизира интерфейса.

### Критично изискване за Production сървърите (SPA Fallback):
Ако потребителят отвори директно `https://myapp.com` или натисне `F5` (Refresh) на вътрешен маршрут, браузърът изпраща HTTP `GET /dashboard/settings` заявка към сървъра (Nginx, Apache, Express, Vercel). Тъй като физически файл `/dashboard/settings` на сървъра не съществува, сървърът трябва да бъде конфигуриран да връща основния **`index.html`** за всички непознати маршрути (т.нар. `try_files $uri /index.html;`), за да може клиентският рутер да поеме навигацията.

---

## 2. Nested Routes (Вложени Маршрути и Layout Архитектура)

Модерните уеб приложения имат йерархична структура — например обща навигационна лента и странично меню (`DashboardLayout`), вътре в които се сменя само централното съдържание (`/dashboard/analytics`, `/dashboard/users`, `/dashboard/billing`):

```text
/dashboard                  ──▶ Рендерира <DashboardLayout> (Sidebar + Header)
 ├── /dashboard/analytics   ──▶ Рендерира <AnalyticsPage> вътре в <Outlet />
 └── /dashboard/users       ──▶ Рендерира <UsersPage> вътре в <Outlet />
```

* **`<Outlet />` (React Router) / `<router-outlet>` (Angular):** Специален маркер-компонент в родителския Layout, указващ точното място, където да се вмъкне активният дъщерен маршрут. При смяна на дъщерния маршрут родителският Layout **не се унищожава** и запазва състоянието си (напр. скрол позицията на страничното меню).

---

## 3. Route-Based Code Splitting (Lazy Loading)

Ако приложението има 50 страници (включително тежък администраторски панел с графики и текстов редактор), зареждането на целия код при отваряне на началната страница забавя драстично първоначалното зареждане (Initial Load).

* **Решението Lazy Loading:** Всеки маршрут се пакетира в отделен JavaScript файл (**Chunk**) чрез динамичен **`import('./pages/AdminPage')`**. Браузърът изтегля кода на администраторския панел **едва когато потребителят действително навигира към `/admin`**.

---

## 4. Navigation Guards (Защита на Маршрути)

**Navigation Guards** са прехващачи (interceptors) в процеса на маршрутизация, които решават дали потребителят има право да влезе или да напусне даден маршрут:

| Тип Guard | Предназначение | Типично действие при отказ |
| :--- | :--- | :--- |
| **Authentication Guard (`canActivate`)** | Проверява дали потребителят е влязъл в системата | Пренасочва към `/login` (като запазва целевия URL в `returnUrl` за връщане след вход) |
| **Role / Permission Guard** | Проверява дали потребителят притежава роля (`admin`) | Пренасочва към `/403-forbidden` или началната страница |
| **Unsaved Changes Guard (`canDeactivate`)** | Предупреждава потребителя при опит да напусне страница с непопълнена/незапазена форма | Показва потвърдителен диалог („Имате незапазени промени. Сигурни ли сте?“) |

> **Правило за сигурност:** *Клиентските Route Guards подобряват UX (скриват екрани без права), но **не са реална защита на данните**, защото всеки потребител може да модифицира JavaScript кода в браузъра си. Истинската авторизация винаги се извършва на бекенда при всяка API заявка.*

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-03-01. Angular Signals & RxJS — Syntax](03-03-01-Syntax-Angular-Architecture-DI-And-Signals.md) | [➡️ Следваща: 03-04-01. React Router & Angular Router — Syntax](03-04-01-Syntax-Client-Side-Routing-And-Guards.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
