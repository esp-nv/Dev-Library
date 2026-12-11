[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 96. Performance, Caching & Bundle Optimization](96-Performance-And-Caching-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 📋 97. Next.js Cheat Sheet (App Router)

> **Резюме:** Бърз ежедневен справочник с CLI командите на Next.js, всички специални файлове и папки в App Router, сървърните функции (`cookies`, `headers`, `redirect`, `notFound`, `revalidatePath`) и клиентските навигационни Hooks.

---

## 1. CLI Команди за Работа с Проекта

* **Създаване на нов проект (TypeScript + Tailwind + App Router):** `npx create-next-app@latest my-app`
* **Стартиране на сървър за разработка (с Turbopack):** `npm run dev`
* **Създаване на финална Production компилация:** `npm run build`
* **Локално тестване на Production компилацията:** `npm run start`

---

## 2. Специални Файлове и Папки в `src/app/`

* **`layout.tsx`:** Споделена обвивка (Header/Footer), която приема `{ children }` и не се пререндерира при навигация.
* **`page.tsx`:** Уникалният екран за конкретния URL маршрут (прави папката публично достъпна).
* **`loading.tsx`:** Автоматичен екран за зареждане (`<Suspense>`), докато страницата изчаква данни.
* **`error.tsx`:** Автоматичен Error Boundary (задължително започва с `'use client'`).
* **`not-found.tsx`:** Персонализирана страница 404 (задейства се при `notFound()`).
* **`route.ts`:** REST API endpoint (`GET`, `POST`, `PUT`, `DELETE`), връщащ `NextResponse.json(...)`.
* **`src/middleware.ts`:** Код, който прехваща всяка заявка *преди* да стигне до страниците.
* **`[id]/`:** Динамичен сегмент от URL адреса (достъпен чрез `const { id } = await params`).
* **`[...slug]/`:** Catch-all сегмент (хваща `/docs/a/b/c` като масив `['a', 'b', 'c']`).
* **`(group)/`:** Групираща папка за организация на кода — името в скобите **не** влиза в URL адреса.

---

## 3. Основни Сървърни Функции (Server Components & Server Actions)

* **`cookies()` (от `next/headers`):** Четене и запис на HTTP бисквитки (`const cookieStore = await cookies()`).
* **`headers()` (от `next/headers`):** Четене на входящите HTTP заглавки (`const headersList = await headers()`).
* **`redirect('/login')` (от `next/navigation`):** Пренасочва потребителя към друг URL (използва се в Server Components и Server Actions).
* **`notFound()` (от `next/navigation`):** Прекратява рендера и показва най-близкия `not-found.tsx`.
* **`revalidatePath('/products')` (от `next/cache`):** Изчиства кеша за даден URL път след промяна в базата данни.
* **`revalidateTag('products')` (от `next/cache`):** Изчиства кеша за всички заявки, маркирани с този таг.

---

## 4. Клиентски Навигационни Инструменти (`'use client'`)

* **`<Link href="/about">` (от `next/link`):** SPA навигация без презареждане на страницата + автоматичен prefetch.
* **`useRouter()` (от `next/navigation`):** Програмна навигация в клиентски код (`router.push('/dashboard')`, `router.back()`, `router.refresh()`).
* **`usePathname()` (от `next/navigation`):** Връща текущия URL път (напр. `"/products"`).
* **`useSearchParams()` (от `next/navigation`):** Чете query параметрите от URL адреса в браузъра (`searchParams.get('q')`).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 96. Performance, Caching & Bundle Optimization](96-Performance-And-Caching-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
