[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 01-01. App Router, File-Based Routing & Layouts — Syntax](01-01-Syntax-App-Router-And-Layouts.md) | [➡️ Следваща: 02-01. Server & Client Components — Syntax](02-01-Syntax-Server-And-Client-Components.md)

---

# ▲ 02-00. Server Components (RSC) vs Client Components & Rendering Modes (Теория)

> **Резюме:** Най-важната архитектурна концепция в съвременния Next.js е разделението на приложението между **Server Components** (изпълняват се единствено на сървъра, подобно на Razor Views в ASP.NET Core) и **Client Components** (изпращат се и в браузъра, за да осигурят интерактивност с `useState` и `onClick`). Този урок обяснява кога да използвате всеки тип, как да ги комбинирате правилно и какви режими на рендериране поддържа Next.js (**SSR**, **SSG** и **ISR**).

---

## 1. Server Components срещу Client Components

В Next.js **всеки компонент по подразбиране е Server Component**, освен ако най-отгоре във файла не напишете директивата **`'use client'`**.

| Критерий | Server Component (По подразбиране) | Client Component (`'use client'`) |
| :--- | :--- | :--- |
| **Къде се изпълнява?** | **Само на сървъра** (Node.js) | Първоначално се пререндерира до HTML на сървъра, след което се **хидратира (Hydrate)** и изпълнява в браузъра |
| **Директен достъп до DB / Secrets** | **Да** — може да чете директно от SQL/Prisma и да ползва тайни `process.env.DB_PASSWORD` | **Не** — кодът му се вижда от потребителя в браузъра |
| **React Hooks (`useState`, `useEffect`)** | **Не** — сървърът няма състояние на кликове в браузъра | **Да** — пълна поддръжка на всички React Hooks |
| **Browser Events (`onClick`, `onChange`)** | **Не** | **Да** |
| **Browser APIs (`window`, `localStorage`)** | **Не** | **Да** |
| **Влияние върху JS Bundle в браузъра** | **0 KB** (кодът му никога не се изтегля от клиента!) | Увеличава размера на JS пакета, изтеглян от браузъра |
| **Аналог в ASP.NET Core** | **Razor View (`.cshtml`) / Blazor Static SSR** | **Blazor WebAssembly / Vanilla JS в браузъра** |

---

## 2. Златното Правило за Архитектура: „Листата са Клиентски“

Добрата практика в Next.js е **да държите максимална част от дървото като Server Components**, а да слагате `'use client'` само върху най-малките интерактивни „листа“ (например бутон *"Харесай"*, форма за търсене или модален прозорец).

### Важно правило при влагане (Composition Pattern):
* **Server Component МОЖЕ да импортира Client Component.**
* **Client Component НЕ МОЖЕ директно да импортира Server Component** (защото всичко, импортирано в клиентски файл, автоматично става клиентско).
* **Решението (Slot / `children` pattern):** Можете да подадете Server Component като **`{children}`** вътре в Client Component! Така сървърният компонент си остава сървърен, а клиентският само го обвива (например интерактивен страничен панел или модален прозорец).

---

## 3. Режими на Рендериране в Next.js (SSG, SSR и ISR)

Next.js автоматично избира стратегията на рендериране за всяка страница според това как тя чете данни:

1. **Static Site Generation (SSG — Статично генериране при Build):**
   * Страницата се генерира веднъж до чист HTML файл по време на `npm run build` и се сервира мигновено от CDN.
   * *Кога се ползва:* Блог статии, документация, страница „За нас“, маркетингови страници.
2. **Server-Side Rendering (SSR — Динамично рендериране при всяка заявка):**
   * Страницата се генерира на сървъра **наново при всяко посещение**, когато четете `cookies()`, `headers()`, `searchParams` или правите некеширана заявка (`cache: 'no-store'`).
   * *Кога се ползва:* Потребителски профил, количка за пазаруване, персонализирано табло (Dashboard).
3. **Incremental Static Regeneration (ISR — Хибриден режим):**
   * Страницата се сервира статично (светкавично бързо), но се обновява автоматично във фонов режим на зададен интервал (напр. на всеки 60 секунди чрез `next: { revalidate: 60 }`).
   * *Кога се ползва:* Каталог с продукти в онлайн магазин, новинарски портали, ценови листи.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 01-01. App Router, File-Based Routing & Layouts — Syntax](01-01-Syntax-App-Router-And-Layouts.md) | [➡️ Следваща: 02-01. Server & Client Components — Syntax](02-01-Syntax-Server-And-Client-Components.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
