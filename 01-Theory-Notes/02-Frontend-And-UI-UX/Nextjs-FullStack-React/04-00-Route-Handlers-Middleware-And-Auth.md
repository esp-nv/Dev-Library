[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 03-01. Data Fetching, Server Actions & Caching — Syntax](03-01-Syntax-Data-Fetching-And-Server-Actions.md) | [➡️ Следваща: 04-01. Route Handlers, Middleware & Auth — Syntax](04-01-Syntax-Route-Handlers-Middleware-And-Auth.md)

---

# ▲ 04-00. Route Handlers (API), Middleware & Authentication (Теория)

> **Резюме:** Освен HTML страници, Next.js позволява да изграждате пълноценни REST API крайни точки (**Route Handlers** чрез файл `route.ts`), да прехващате всяка входяща заявка преди рендериране (**Middleware** чрез `middleware.ts`) и да защитите приложението чрез **HttpOnly Cookies** и **Data Access Layer (DAL)**. За разработчици с опит в **ASP.NET Core**, `route.ts` е директният еквивалент на `[ApiController]`, а `middleware.ts` — на конвейера `app.Use(...)`.

---

## 1. Route Handlers (`route.ts`) — REST API в Next.js

Докато **Server Actions** (`'use server'`) са идеални за форми и мутации вътре в самото Next.js приложение, **Route Handlers** се използват, когато ви трябва стандартен HTTP REST интерфейс — например за мобилно приложение (React Native), външни Webhooks (Stripe плащания) или публично JSON API.

### Правила за създаване на `route.ts`:
* Поставя се в папка под `src/app/` (обикновено `src/app/api/.../route.ts`).
* **Важно ограничение:** В една и съща папка **НЕ може** да има едновременно `page.tsx` и `route.ts`, защото и двата файла биха отговаряли на един и същ URL адрес!
* Експортирате функции, кръстени точно на HTTP методите с главни букви: **`GET`**, **`POST`**, **`PUT`**, **`PATCH`**, **`DELETE`**.

---

## 2. Middleware (`src/middleware.ts`) — Прехващане на Заявките

Файлът `src/middleware.ts` се поставя в корена на `src/` (на същото ниво като `app/`) и се изпълнява **автоматично преди всяка заявка** към сървъра.

| Възможност | Какво прави на практика | Аналог в ASP.NET Core |
| :--- | :--- | :--- |
| **Защита на маршрути (Auth Redirect)** | Проверява дали в заявката има сесийна бисквитка (`session`). Ако липсва и потребителят отваря `/dashboard`, го пренасочва към `/login` | `app.UseAuthentication()` + `[Authorize]` атрибут |
| **Ограничаване на обхвата (`matcher`)** | Чрез конфигурацията `config.matcher` указвате за кои URL адреси да се задейства Middleware (за да не бави статични картинки и CSS) | `app.MapWhen(...)` / Endpoint routing |
| **Добавяне на Headers** | Модифицира HTTP заглавките (например CORS, езикови настройки или Rate Limiting) | Custom Middleware клас с `InvokeAsync(HttpContext)` |

---

## 3. Архитектура на Сигурността: Defense in Depth & Data Access Layer (DAL)

В модерния Next.js сигурността се изгражда на **три нива (Defense in Depth)**, а не само в Middleware:
1. **Ниво 1 — Middleware (Оптимистична проверка):** Бързо проверява само дали сесийната бисквитка *съществува*, за да пренасочи нелогнатите потребители преди да се зареди страницата. (Middleware не трябва да прави тежки заявки към базата данни).
2. **Ниво 2 — Data Access Layer (DAL — Истинската проверка):** Отделна сървърна функция `verifySession()` (маркирана с `'server-only'`), която криптографски валидира JWT токена от **HttpOnly Cookie** и проверява ролята на потребителя (`Admin` / `User`) всеки път, когато четете или променяте данни в базата.
3. **Ниво 3 — Защита на тайните (`server-only`):** Пакетът `import 'server-only'` гарантира по време на компилация, че файл с база данни или API ключове никога няма да бъде случайно импортиран в Client Component.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 03-01. Data Fetching, Server Actions & Caching — Syntax](03-01-Syntax-Data-Fetching-And-Server-Actions.md) | [➡️ Следваща: 04-01. Route Handlers, Middleware & Auth — Syntax](04-01-Syntax-Route-Handlers-Middleware-And-Auth.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
