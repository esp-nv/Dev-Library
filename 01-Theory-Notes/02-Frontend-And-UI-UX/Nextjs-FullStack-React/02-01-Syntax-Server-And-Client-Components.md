[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 02-00. Server & Client Components](02-00-Server-And-Client-Components.md) | [➡️ Следваща: 03-00. Data Fetching, Server Actions & Caching](03-00-Data-Fetching-And-Server-Actions.md)

---

# ▲ 02-01. Server & Client Components — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: изграждане на **Server Component**, който чете директно от базата данни на сървъра, комбинирането му с интерактивен **Client Component (`'use client'`)** за бутон *"Добави в любими"*, безопасно подаване на Server Component като **`{children}`** вътре в Client Component и управление на **SSR / SSG / ISR** режимите.

---

## 1. Server Component + Вложен Client Component (Най-честият Шаблон)

```tsx
// ============================================================================
// Файл 1: src/components/AddToFavoritesButton.tsx (CLIENT COMPONENT)
// Този файл отговаря САМО за интерактивния бутон, който потребителят натиска.
// ============================================================================

// Задължителна директива най-отгоре, защото ползваме useState и onClick!
'use client';

import { useState } from 'react';

interface AddToFavoritesButtonProps {
  productId: string;
  initialIsFavorite: boolean;
}

export function AddToFavoritesButton({
  productId,
  initialIsFavorite,
}: AddToFavoritesButtonProps) {
  // Състоянието живее в браузъра и се променя мигновено при клик
  const [isFavorite, setIsFavorite] = useState(initialIsFavorite);

  const handleToggle = () => {
    // Превключваме визуалното състояние в браузъра
    setIsFavorite((prev) => !prev);
    console.log(`Продукт ${productId} променен на любим: ${!isFavorite}`);
  };

  return (
    <button
      onClick={handleToggle}
      className={
        isFavorite
          ? 'bg-rose-600 text-white px-4 py-2 rounded-lg'
          : 'bg-slate-200 text-slate-800 px-4 py-2 rounded-lg'
      }
    >
      {isFavorite ? '♥ В любими' : '♡ Добави в любими'}
    </button>
  );
}
```

```tsx
// ============================================================================
// Файл 2: src/app/products/page.tsx (SERVER COMPONENT — по подразбиране!)
// НЯМА 'use client' -> целият код тук се изпълнява ЕДИНСТВЕНО на сървъра.
// ============================================================================

import { AddToFavoritesButton } from '@/components/AddToFavoritesButton';

interface Product {
  id: string;
  title: string;
  price: number;
}

// Можем директно да направим компонента async и да ползваме await на сървъра!
export default async function ProductsPage() {
  // 1. Четем данните на сървъра (напр. от база данни или вътрешно API)
  // Този код НИКОГА не се изпраща като JavaScript към браузъра!
  const products: Product[] = [
    { id: '101', title: 'Механична клавиатура', price: 140 },
    { id: '102', title: '4K Монитор 27"', price: 490 },
  ];

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold">Каталог с продукти</h1>

      <div className="grid gap-4 md:grid-cols-2">
        {products.map((product) => (
          <article key={product.id} className="border p-4 rounded-xl bg-white shadow-sm">
            <h2 className="text-lg font-semibold">{product.title}</h2>
            <p className="text-slate-600 mb-4">{product.price} €</p>

            {/* 2. Вграждаме малкия Client Component и му подаваме начални данни */}
            <AddToFavoritesButton productId={product.id} initialIsFavorite={false} />
          </article>
        ))}
      </div>
    </div>
  );
}
```

---

## 2. Подаване на Server Component Вътре в Client Component (`children` Pattern)

```tsx
// ============================================================================
// Файл: src/components/CollapsibleSidebar.tsx (CLIENT COMPONENT)
// Обвиващо меню с бутон за свиване/разгъване, което приема Server съдържание.
// ============================================================================
'use client';

import { useState, ReactNode } from 'react';

export function CollapsibleSidebar({ children }: { children: ReactNode }) {
  const [isOpen, setIsOpen] = useState(true);

  return (
    <aside className="border-r bg-white p-4">
      <button
        onClick={() => setIsOpen((prev) => !prev)}
        className="mb-4 text-sm font-medium text-blue-600"
      >
        {isOpen ? '« Скрий менюто' : '» Покажи менюто'}
      </button>

      {/* В {children} може спокойно да стои тежък Server Component,
          който чете от базата данни — той НЕ става клиентски! */}
      {isOpen && <div>{children}</div>}
    </aside>
  );
}
```

---

## 3. Управление на Режимите на Рендериране (SSR, SSG и ISR)

```tsx
// 1. SSG (Статична страница — кешира се при build, светкавично бърза)
export async function StaticAboutSection() {
  const res = await fetch('https://example.com', {
    cache: 'force-cache', // Изрично кеширане (поведение по подразбиране за статични данни)
  });
  const info = await res.json();
  return <p>{info.mission}</p>;
}

// 2. ISR (Incremental Static Regeneration — обновява кеша на всеки 60 секунди)
export async function CatalogPricesSection() {
  const res = await fetch('https://example.com', {
    next: { revalidate: 60 }, // На всеки 60 сек. Next.js обновява данните във фонов режим
  });
  const prices = await res.json();
  return <pre>{JSON.stringify(prices, null, 2)}</pre>;
}

// 3. SSR (Динамично при ВСЯКА заявка — никога не се кешира, за лични данни)
export async function UserNotificationsSection() {
  const res = await fetch('https://example.com', {
    cache: 'no-store', // Задължава сървъра да изтегли пресни данни при всяко отваряне
  });
  const notifications = await res.json();
  return <span>Непрочетени известия: {notifications.length}</span>;
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 02-00. Server & Client Components](02-00-Server-And-Client-Components.md) | [➡️ Следваща: 03-00. Data Fetching, Server Actions & Caching](03-00-Data-Fetching-And-Server-Actions.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
