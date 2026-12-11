[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [➡️ Следваща: 01-00. App Router, File-Based Routing & Layouts](01-00-App-Router-And-Layouts.md)

---

# ▲ 00-Intro. Next.js vs SPA React & ASP.NET Core Паралели

> **Резюме:** **Next.js** е Full-Stack React рамка (Framework), която добавя сървърно изпълнение, файлова маршрутизация, кеширане и бекенд API крайни точки върху чистата библиотека React. Ако познавате **ASP.NET Core (MVC / Razor Pages / Blazor)**, архитектурата на Next.js ще ви се стори изключително позната — той пренася сървърната мощ на .NET в света на React и TypeScript.

---

## 1. Какъв Проблем Решава Next.js Спрямо Чистия React (SPA)?

В стандартното React приложение (създадено с Vite):
1. Браузърът изтегля почти празен `index.html` и голям JavaScript пакет (`bundle.js`).
2. Едва след като JS кодът се зареди и изпълни в браузъра, React изпраща `fetch()` заявки към API-то и рисува интерфейса.
3. **Недостатъци на чистия SPA:** Бавно първоначално зареждане на слаби устройства, лошо SEO (търсачките виждат празна страница преди изпълнението на JS) и нужда от отделен бекенд проект за всяка дребна операция.

**Next.js решава това**, като изпълнява React компонентите **първо на сървъра (Node.js)**, генерира готов HTML с данните вътре и го изпраща мигновено към браузъра, след което „съживява“ (Hydrate) само интерактивните бутони и форми.

---

## 2. Речник за .NET Разработчици: Next.js срещу ASP.NET Core

| Концепция в Next.js (App Router) | Еквивалент в ASP.NET Core | Какво прави на практика |
| :--- | :--- | :--- |
| **`app/` директория (File Routing)** | **Razor Pages (`Pages/`)** | Структурата на папките определя директно URL адресите в сайта |
| **`layout.tsx`** | **`_Layout.cshtml`** | Споделена обвивка (Header, Sidebar, Footer), която остава на екрана при навигация |
| **`page.tsx`** | **`Index.cshtml` / View** | Уникалното съдържание на конкретния URL маршрут |
| **Server Component (по подразбиране)** | **Razor View / Blazor SSR** | Изпълнява се **само на сървъра** — може да чете директно от базата данни (Prisma/SQL), без да изпраща кода си в браузъра |
| **Client Component (`'use client'`)** | **Blazor WebAssembly / JS скрипт** | Изпраща се в браузъра, за да работят `useState`, `useEffect` и `onClick` събития |
| **Server Actions (`'use server'`)** | **Razor Page `OnPostAsync()`** | Сървърна функция, която се извиква директно при изпращане на `<form>` без да пишете ръчно REST контролер |
| **`route.ts` (Route Handler)** | **ASP.NET API Controller (`[ApiController]`)** | Създава стандартни REST API крайни точки (`GET`, `POST`, `PUT`, `DELETE`), връщащи JSON |
| **`middleware.ts`** | **ASP.NET Core Middleware (`app.Use(...)`)** | Прехваща всяка входяща HTTP заявка *преди* да стигне до страницата (за проверка на JWT/Cookie и пренасочване) |

---

## 3. Структура на Един Модерен Next.js Проект

Когато създадете нов проект с `npx create-next-app@latest`, получавате следната ясна структура:

```text
my-nextjs-app/
├── src/
│   ├── app/                     # Сърцето на Next.js (App Router)
│   │   ├── layout.tsx           # Главен HTML скелет (<html> и <body>) — задължителен!
│   │   ├── page.tsx             # Начална страница (маршрут "/")
│   │   ├── globals.css          # Глобални стилове (Tailwind CSS)
│   │   ├── products/            # Папка = URL сегмент "/products"
│   │   │   ├── page.tsx         # Страница "/products"
│   │   │   └── [id]/            # Квадратни скоби = динамичен параметър "/products/42"
│   │   │       └── page.tsx     # Страница за конкретен продукт
│   │   └── api/                 # Бекенд REST крайни точки
│   │       └── health/
│   │           └── route.ts     # GET /api/health (връща JSON)
│   ├── components/              # Преизползваеми UI компоненти (бутони, карти, форми)
│   └── lib/                     # Връзка с база данни, помощни функции и валидации
├── public/                      # Статични файлове (икони, лога) — достъпни на "/logo.png"
├── next.config.ts               # Настройки на Next.js (домейни за снимки, пренасочвания)
└── package.json
```

---

## 4. Как Протича Една Заявка в Next.js? (Жизнен Цикъл)

1. Потребителят отваря `https://mysite.com`.
2. **Middleware (`middleware.ts`)** проверява дали потребителят има валидна сесия, ако маршрутът е защитен.
3. **Сървърът (Next.js Server)** намира `src/app/products/page.tsx` и го изпълнява. Тъй като по подразбиране това е **Server Component**, вътре в него можете да напишете `const products = await db.products.findMany()` директно!
4. Сървърът сглобява готовия HTML и го изпраща мигновено на браузъра (потребителят вижда данните веднага, без въртящ се спинър).
5. Браузърът зарежда минималния JavaScript само за компонентите, маркирани с **`'use client'`** (например бутон *"Добави в количката"*), и ги прави интерактивни.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [➡️ Следваща: 01-00. App Router, File-Based Routing & Layouts](01-00-App-Router-And-Layouts.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
