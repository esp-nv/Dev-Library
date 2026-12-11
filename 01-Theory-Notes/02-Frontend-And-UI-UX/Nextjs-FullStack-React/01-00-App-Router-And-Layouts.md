[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 00-Intro. Next.js Architecture](00-Intro-Nextjs-Architecture.md) | [➡️ Следваща: 01-01. App Router, File-Based Routing & Layouts — Syntax](01-01-Syntax-App-Router-And-Layouts.md)

---

# ▲ 01-00. App Router, File-Based Routing & Layouts (Теория)

> **Резюме:** В Next.js не пишете централен конфигурационен файл с маршрути (както `createBrowserRouter` в React Router или `MapControllerRoute` в ASP.NET). Вместо това **самите папки в директорията `src/app/` определят URL адресите**, а специални имена на файлове (`page.tsx`, `layout.tsx`, `loading.tsx`, `error.tsx`) задават ролята на всеки екран.

---

## 1. Как Работи Файловата Маршрутизация (File-Based Routing)?

Правилото в Next.js App Router е изключително просто:
* **Всяка папка в `src/app/`** представлява сегмент от URL адреса.
* **Само папка, която съдържа файл `page.tsx`**, става публично достъпен уеб адрес. Ако създадете папка `src/app/components/` без `page.tsx`, тя **няма** да е достъпна в браузъра (можете спокойно да държите помощни файлове в нея).

### Примери за съответствие между Папки и URL:

| Път във файловата система | URL адрес в браузъра | Аналог в ASP.NET Razor Pages |
| :--- | :--- | :--- |
| `src/app/page.tsx` | `/` (Начална страница) | `Pages/Index.cshtml` |
| `src/app/about/page.tsx` | `/about` | `Pages/About.cshtml` |
| `src/app/blog/posts/page.tsx` | `/blog/posts` | `Pages/Blog/Posts.cshtml` |
| `src/app/blog/[slug]/page.tsx` | `/blog/hello-world` (Динамичен) | `Pages/Blog/Details.cshtml` (`@page "{slug}"`) |
| `src/app/(marketing)/pricing/page.tsx` | `/pricing` (**Route Group** — скобите се игнорират в URL!) | Папка за организация без промяна на маршрута |

---

## 2. Специалната Йерархия на Файловете в една Папка

Във всяка папка от маршрута Next.js разпознава следните специални файлове и автоматично ги обвива един в друг:

1. **`layout.tsx` (Споделена обвивка — аналог на `_Layout.cshtml`):**
   * Съдържа общия дизайн (Header, Navigation, Sidebar, Footer) и приема дъщерното съдържание чрез `{children}`.
   * **Важно свойство:** При преминаване от `/dashboard/settings` към `/dashboard/profile`, `layout.tsx` **НЕ се пререндерира и не губи състоянието си** (например въведения текст в търсачката в менюто остава запазен).
   * Най-горният `src/app/layout.tsx` (**Root Layout**) е задължителен и единствено той съдържа таговете `<html>` и `<body>`.
2. **`page.tsx` (Уникалното съдържание на страницата):**
   * Рендерира се вътре в `{children}` на най-близкия родителски `layout.tsx`.
3. **`loading.tsx` (Автоматичен Skeleton / Spinner):**
   * Next.js автоматично обвива `page.tsx` в React `<Suspense fallback={<Loading />}>`. Докато страницата зарежда данни от базата на сървъра, потребителят веднага вижда този индикатор.
4. **`error.tsx` (Защита от срив — Error Boundary):**
   * Ако в страницата възникне неочаквана грешка, вместо целият сайт да стане бял, се показва този компонент с бутон за повторен опит (`reset()`), докато менюто в `layout.tsx` остава работещо.
5. **`not-found.tsx` (Страница 404):**
   * Показва се автоматично при несъществуващ адрес или когато извикате функцията `notFound()` (например продукт с такова ID не е намерен в базата).

---

## 3. Динамични Маршрути и Модерният Next.js (Async `params`)

Когато името на папката е заградено в квадратни скоби — например **`[id]`** или **`[slug]`** — Next.js приема всяка стойност на това място в URL адреса и я подава на страницата като prop `params`.

> **Критично правило в модерния Next.js (v15+ / v16+):** Свойствата `params` (пътните параметри като `/products/42`) и `searchParams` (query параметрите като `?sort=asc`) са **Promises (асинхронни)**! Затова винаги ги четем с ключовата дума **`await`** вътре в `async` компонент.

---

## 4. Навигация Между Страниците (`<Link>` и `usePathname`)

* **`<Link href="/about">` (от `next/link`):** Основният начин за навигация. За разлика от стандартния HTML таг `<a href="...">`, `<Link>` **не презарежда страницата**, а в допълнение предварително изтегля (Prefetch) кода на целевата страница във фонов режим, щом линкът се появи на екрана!
* **`usePathname()` (от `next/navigation`):** Връща текущия URL път (напр. `"/products"`), за да оцветите активния линк в навигацията (аналог на `<NavLink>` от React Router).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 00-Intro. Next.js Architecture](00-Intro-Nextjs-Architecture.md) | [➡️ Следваща: 01-01. App Router, File-Based Routing & Layouts — Syntax](01-01-Syntax-App-Router-And-Layouts.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
