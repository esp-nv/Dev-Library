[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 01-00. App Router, File-Based Routing & Layouts](01-00-App-Router-And-Layouts.md) | [➡️ Следваща: 02-00. Server Components (RSC) vs Client Components](02-00-Server-And-Client-Components.md)

---

# ▲ 01-01. App Router, File-Based Routing & Layouts — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: създаване на главен **`RootLayout`** (`src/app/layout.tsx`), вложен **Dashboard Layout**, динамична страница **`[id]/page.tsx`** с `await params` и `notFound()`, автоматичен екранен индикатор **`loading.tsx`** и активна навигация с **`<Link>`**.

---

## 1. Главен Root Layout (`src/app/layout.tsx`) — Задължителният Скелет

```tsx
// Импортираме типа Metadata за SEO заглавия и описания на страницата
import type { Metadata } from 'next';
// Импортираме глобалните CSS стилове (напр. Tailwind CSS) за цялото приложение
import './globals.css';
// Импортираме нашия компонент за навигационно меню
import { Navbar } from '@/components/Navbar';

// Този обект автоматично генерира <title> и <meta name="description"> в <head>
export const metadata: Metadata = {
  title: 'Моят Next.js Магазин',
  description: 'Учебен Full-Stack проект с Next.js и TypeScript',
};

// RootLayout обвива ВСЯКА страница в приложението.
// { children } е специален React prop, на чието място Next.js поставя текущия page.tsx
export default function RootLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    // В RootLayout ЗАДЪЛЖИТЕЛНО имаме <html> и <body> (само тук, никъде другаде!)
    <html lang="bg">
      <body className="min-h-screen flex flex-col bg-slate-50 text-slate-900">
        {/* Общо меню, което остава на екрана при всяка смяна на страница */}
        <Navbar />

        {/* Тук се зарежда съдържанието на конкретната страница (page.tsx) */}
        <main className="flex-1 container mx-auto p-6">
          {children}
        </main>

        <footer className="border-t py-4 text-center text-sm text-slate-500">
          © 2026 Всички права запазени
        </footer>
      </body>
    </html>
  );
}
```

---

## 2. Навигация с Активен Линк (`src/components/Navbar.tsx`)

```tsx
// Тъй като използваме Hook (usePathname), който чете текущия URL в браузъра,
// задължително слагаме директивата 'use client' най-отгоре във файла!
'use client';

// Link е специален компонент на Next.js за бърза навигация без презареждане
import Link from 'next/link';
// usePathname ни казва на кой URL адрес се намира потребителят в момента
import { usePathname } from 'next/navigation';

const NAV_ITEMS = [
  { href: '/', label: 'Начало' },
  { href: '/products', label: 'Продукти' },
  { href: '/about', label: 'За нас' },
];

export function Navbar() {
  // Връща например "/" или "/products"
  const pathname = usePathname();

  return (
    <header className="bg-white border-b px-6 py-4">
      <nav className="flex gap-6">
        {NAV_ITEMS.map((item) => {
          // Проверяваме дали текущият URL съвпада с адреса на линка
          const isActive = pathname === item.href;

          return (
            <Link
              key={item.href}
              href={item.href}
              // Ако линкът е активен, го оцветяваме в синьо и удебеляваме текста
              className={
                isActive
                  ? 'font-bold text-blue-600 underline'
                  : 'text-slate-600 hover:text-slate-900'
              }
            >
              {item.label}
            </Link>
          );
        })}
      </nav>
    </header>
  );
}
```

---

## 3. Динамична Страница (`src/app/products/[id]/page.tsx`) с `await params`

```tsx
// notFound() е вградена функция, която веднага показва 404 страницата
import { notFound } from 'next/navigation';
import Link from 'next/link';

// Описваме типа на props, които Next.js подава на страница в папка [id]
interface ProductPageProps {
  // В модерния Next.js params е Promise и трябва да се изчака с await!
  params: Promise<{ id: string }>;
}

// Страниците в Next.js могат да бъдат async функции (изпълняват се на сървъра!)
export default async function ProductDetailsPage({ params }: ProductPageProps) {
  // 1. Извличаме динамичното id от URL адреса (напр. при /products/42 -> id = "42")
  const { id } = await params;

  // 2. Симулираме проверка в база данни (тук обикновено има заявка към DB или API)
  const product = id === '999' ? null : { id, name: `Лаптоп Pro #${id}`, price: 1850 };

  // 3. Ако продуктът не съществува, прекратяваме и рендерираме not-found.tsx (404)
  if (!product) {
    notFound();
  }

  return (
    <section className="space-y-4">
      {/* Бутон за връщане към списъка с продукти */}
      <Link href="/products" className="text-sm text-blue-600 hover:underline">
        ← Обратно към всички продукти
      </Link>

      <h1 className="text-2xl font-bold">{product.name}</h1>
      <p className="text-lg">Цена: {product.price} €</p>
    </section>
  );
}
```

---

## 4. Автоматичен Индикатор за Зареждане (`src/app/products/loading.tsx`) и 404 (`src/app/not-found.tsx`)

```tsx
// ============================================================================
// Файл: src/app/products/loading.tsx
// Next.js автоматично показва този компонент, докато products/page.tsx
// зарежда асинхронни данни на сървъра!
// ============================================================================
export default function ProductsLoading() {
  return (
    <div className="p-8 text-center text-slate-500 animate-pulse">
      Зареждане на каталога с продукти...
    </div>
  );
}
```

```tsx
// ============================================================================
// Файл: src/app/not-found.tsx
// Показва се при несъществуващ URL или при извикване на notFound()
// ============================================================================
import Link from 'next/link';

export default function NotFound() {
  return (
    <div className="py-16 text-center space-y-4">
      <h2 className="text-3xl font-bold">404 — Страницата не е намерена</h2>
      <p className="text-slate-600">Търсеният от вас ресурс не съществува или е преместен.</p>
      <Link
        href="/"
        className="inline-block bg-blue-600 text-white px-4 py-2 rounded-lg"
      >
        Към началната страница
      </Link>
    </div>
  );
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 01-00. App Router, File-Based Routing & Layouts](01-00-App-Router-And-Layouts.md) | [➡️ Следваща: 02-00. Server Components (RSC) vs Client Components](02-00-Server-And-Client-Components.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
