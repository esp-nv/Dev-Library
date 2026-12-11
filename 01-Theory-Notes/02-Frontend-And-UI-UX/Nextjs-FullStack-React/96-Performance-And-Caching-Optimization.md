[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 04-01. Route Handlers, Middleware & Auth — Syntax](04-01-Syntax-Route-Handlers-Middleware-And-Auth.md) | [➡️ Следваща: 97. Next.js Cheat Sheet](97-Category-Cheat-Sheet.md)

---

# ⚡ 96. Performance, Caching & Bundle Optimization (Next.js)

> **Резюме:** Пълен наръчник за ускоряване на **Next.js** приложенията: оптимизация на изображения с **`next/image`**, зареждане на шрифтове без премигване с **`next/font`**, поточно предаване на тежки секции със **`<Suspense>` (Streaming)**, тагирано кеширане с **`revalidateTag`** (аналог на `IMemoryCache` / Output Caching в ASP.NET Core) и намаляване на клиентския JavaScript пакет.

---

## 1. Оптимизация на Изображения (`next/image`) и Шрифтове (`next/font`)

* **Компонентът `<Image>` (от `next/image`):**
  * Автоматично преобразува тежките `.jpg`/`.png` снимки в модерни леки формати (**WebP / AVIF**).
  * Изпраща точен размер според екрана на телефона или монитора и зарежда снимките мързеливо (**Lazy Loading**), чак когато потребителят скролира до тях.
  * Изисква `width` и `height` (или `fill`), за да предотврати подскачането на страницата при зареждане (**CLS — Cumulative Layout Shift**).
* **Шрифтове (`next/font/google`):**
  * Изтегля шрифтовете по време на `build` и ги сервира локално от вашия домейн — браузърът не прави външни заявки към Google Fonts и текстът не премигва при зареждане.

### Пример с обяснения:
```tsx
import Image from 'next/image';
import { Inter } from 'next/font/google';

// Зареждаме шрифта веднъж — Next.js го оптимизира автоматично
const inter = Inter({ subsets: ['latin', 'cyrillic'] });

export function HeroBanner() {
  return (
    <section className={inter.className}>
      {/* priority казва на Next.js да зареди главната снимка веднага (без lazy load) */}
      <Image
        src="/banner.png"
        alt="Главен банер на магазина"
        width={1200}
        height={600}
        priority
        className="rounded-xl object-cover"
      />
    </section>
  );
}
```

---

## 2. Streaming със `<Suspense>` — Не Чакайте Най-Бавната Заявка!

Ако на една страница имате бързо заглавие и бавна таблица с отчети (която отнема 2 секунди в базата данни), без `<Suspense>` потребителят ще вижда бял екран цели 2 секунди. Със **`<Suspense>`** Next.js изпраща готовата страница веднага и „влива“ (Stream) бавната секция в момента, в който тя стане готова.

```tsx
import { Suspense } from 'react';

// Бавен сървърен компонент (напр. 2 секунди заявка към SQL)
async function SlowAnalyticsTable() {
  await new Promise((r) => setTimeout(r, 2000));
  return <div className="p-4 border rounded">Готова таблица с отчети!</div>;
}

export default function AnalyticsPage() {
  return (
    <div className="space-y-4">
      {/* Това заглавие се появява на 0-вата милисекунда */}
      <h1 className="text-2xl font-bold">Месечни отчети</h1>

      {/* Докато SlowAnalyticsTable се зарежда, потребителят вижда fallback скелета */}
      <Suspense fallback={<p className="animate-pulse text-slate-500">Зареждане на отчетите...</p>}>
        <SlowAnalyticsTable />
      </Suspense>
    </div>
  );
}
```

---

## 3. Прецизно Кеширане с Етикети (`next: { tags }` и `revalidateTag`)

Подобно на **Cache Tags** в ASP.NET Core, в Next.js можете да маркирате дадено `fetch()` извикване с етикет (Tag) и при промяна на данните в Server Action да изчистите **само този конкретен кеш**:

```tsx
// 1. При четене на данни: маркираме заявката с етикет 'products'
const res = await fetch('https://example.com', {
  next: { tags: ['products'] },
});

// 2. В Server Action след добавяне/редакция на продукт:
'use server';
import { revalidateTag } from 'next/cache';

export async function updateProduct() {
  // ... запис в базата данни ...
  revalidateTag('products'); // Обновява всички компоненти, ползващи етикет 'products'
}
```

---

## 4. Намаляване на Клиентския JavaScript (Bundle Size)

* **Dynamic Imports (`next/dynamic`):** Тежки библиотеки (графики, PDF визуализатори, Rich Text редактори) трябва да се зареждат динамично с `dynamic(() => import('@/components/HeavyChart'), { ssr: false })`, за да не забавят началното отваряне на сайта.
* **Преместване на `'use client'` надолу:** Никога не слагайте `'use client'` в `src/app/layout.tsx` или `src/app/page.tsx` — изнесете интерактивната част в отделен малък файл.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 04-01. Route Handlers, Middleware & Auth — Syntax](04-01-Syntax-Route-Handlers-Middleware-And-Auth.md) | [➡️ Следваща: 97. Next.js Cheat Sheet](97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
