[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 03-00. Data Fetching, Server Actions & Caching](03-00-Data-Fetching-And-Server-Actions.md) | [➡️ Следваща: 04-00. Route Handlers (API), Middleware & Authentication](04-00-Route-Handlers-Middleware-And-Auth.md)

---

# ▲ 03-01. Data Fetching, Server Actions & Caching — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: паралелно зареждане на данни на сървъра с **`Promise.all`**, създаване на сървърна мутация (**Server Action** с `'use server'`) със **Zod валидация** и **`revalidatePath`**, и свързването ѝ с интерактивна форма чрез **`useActionState`**.

---

## 1. Паралелно Зареждане на Данни на Сървъра (`Promise.all`)

```tsx
// ============================================================================
// Файл: src/app/dashboard/page.tsx (SERVER COMPONENT)
// Зареждаме два независими източника на данни едновременно, за да спестим време.
// ============================================================================

async function getOrdersCount(): Promise<number> {
  // Симулираме бавна заявка към база данни (напр. 300ms)
  await new Promise((resolve) => setTimeout(resolve, 300));
  return 128;
}

async function getTotalRevenue(): Promise<number> {
  // Втора независима заявка (300ms)
  await new Promise((resolve) => setTimeout(resolve, 300));
  return 15420.5;
}

export default async function DashboardPage() {
  // ГРЕШНО (Waterfall — ще отнеме 300 + 300 = 600ms):
  // const orders = await getOrdersCount();
  // const revenue = await getTotalRevenue();

  // ПРАВИЛНО (Паралелно изпълнение — ще отнеме само ~300ms общо!):
  const [ordersCount, totalRevenue] = await Promise.all([
    getOrdersCount(),
    getTotalRevenue(),
  ]);

  return (
    <div className="grid grid-cols-2 gap-4">
      <div className="p-6 bg-white rounded-xl border">
        <p className="text-sm text-slate-500">Общо поръчки</p>
        <p className="text-2xl font-bold">{ordersCount}</p>
      </div>

      <div className="p-6 bg-white rounded-xl border">
        <p className="text-sm text-slate-500">Общ приход</p>
        <p className="text-2xl font-bold">{totalRevenue.toFixed(2)} €</p>
      </div>
    </div>
  );
}
```

---

## 2. Дефиниране на Server Action със Zod Валидация (`src/actions/productActions.ts`)

```tsx
// Задължителна директива най-отгоре: ВСИЧКИ експортирани функции в този файл
// ще се изпълняват ЕДИНСТВЕНО на сървъра!
'use server';

import { z } from 'zod';
// revalidatePath казва на Next.js да изчисти кеша за даден URL и да обнови данните
import { revalidatePath } from 'next/cache';

// 1. Схема за сървърна валидация (никога не вярваме само на браузъра!)
const CreateProductSchema = z.object({
  title: z.string().min(3, 'Името трябва да е поне 3 символа'),
  // z.coerce.number() преобразува текста от HTML input ("199.99") в число
  price: z.coerce.number().positive('Цената трябва да е положително число'),
});

// Тип на отговора, който Server Action връща към формата в браузъра
export interface ActionState {
  success: boolean;
  message: string;
  errors?: {
    title?: string[];
    price?: string[];
  };
}

// 2. Самият Server Action — приема предишното състояние и стандартния обект FormData
export async function createProductAction(
  _prevState: ActionState,
  formData: FormData
): Promise<ActionState> {
  // Извличаме стойностите по атрибута name="..." на <input> полетата
  const rawData = {
    title: formData.get('title'),
    price: formData.get('price'),
  };

  // Валидираме данните на сървъра
  const parsed = CreateProductSchema.safeParse(rawData);

  if (!parsed.success) {
    // Връщаме грешките по полета обратно към формата без да крашваме
    return {
      success: false,
      message: 'Моля, поправете грешките във формата.',
      errors: parsed.error.flatten().fieldErrors,
    };
  }

  // 3. Записваме валидните данни в базата (тук би бил вашият Prisma / SQL код)
  console.log('Записан в базата продукт:', parsed.data);

  // 4. Инвалидираме кеша на страница /products, за да се появи новият продукт веднага!
  revalidatePath('/products');

  return {
    success: true,
    message: `Продуктът "${parsed.data.title}" беше добавен успешно!`,
  };
}
```

---

## 3. Свързване на Формата със Server Action чрез `useActionState` (`src/components/NewProductForm.tsx`)

```tsx
// Тъй като използваме Hook (useActionState), компонентът е Client Component
'use client';

import { useActionState } from 'react';
import { createProductAction, ActionState } from '@/actions/productActions';

// Начално състояние преди потребителят да е натиснал бутона
const INITIAL_STATE: ActionState = {
  success: false,
  message: '',
};

export function NewProductForm() {
  // useActionState свързва нашия Server Action с формата и следи състоянието:
  // - state: последният върнат обект от сървъра (съобщение и грешки)
  // - formAction: функцията, която подаваме на <form action={...}>
  // - isPending: true, докато заявката пътува и се изпълнява на сървъра
  const [state, formAction, isPending] = useActionState(
    createProductAction,
    INITIAL_STATE
  );

  return (
    // Подаваме formAction директно на action — не ни трябва ръчен onSubmit или fetch()!
    <form action={formAction} className="max-w-md space-y-4 bg-white p-6 rounded-xl border">
      <h2 className="text-xl font-bold">Добавяне на нов продукт</h2>

      <div>
        <label htmlFor="title" className="block text-sm font-medium mb-1">
          Име на продукта
        </label>
        {/* Атрибутът name="title" е задължителен, за да го прочете formData.get('title') */}
        <input
          id="title"
          name="title"
          type="text"
          placeholder="Напр. Безжична мишка"
          className="w-full border rounded-lg px-3 py-2"
        />
        {/* Показваме сървърната грешка за това поле, ако има такава */}
        {state.errors?.title && (
          <p className="text-sm text-red-600 mt-1">{state.errors.title}</p>
        )}
      </div>

      <div>
        <label htmlFor="price" className="block text-sm font-medium mb-1">
          Цена (€)
        </label>
        <input
          id="price"
          name="price"
          type="number"
          step="0.01"
          placeholder="49.90"
          className="w-full border rounded-lg px-3 py-2"
        />
        {state.errors?.price && (
          <p className="text-sm text-red-600 mt-1">{state.errors.price}</p>
        )}
      </div>

      {/* Бутонът автоматично се блокира по време на сървърната обработка */}
      <button
        type="submit"
        disabled={isPending}
        className="w-full bg-blue-600 text-white py-2 rounded-lg font-medium disabled:opacity-50"
      >
        {isPending ? 'Запазване на сървъра...' : 'Добави продукт'}
      </button>

      {/* Общо съобщение за успех или грешка */}
      {state.message && (
        <p
          role="status"
          className={`text-sm font-medium ${
            state.success ? 'text-green-600' : 'text-red-600'
          }`}
        >
          {state.message}
        </p>
      )}
    </form>
  );
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 03-00. Data Fetching, Server Actions & Caching](03-00-Data-Fetching-And-Server-Actions.md) | [➡️ Следваща: 04-00. Route Handlers (API), Middleware & Authentication](04-00-Route-Handlers-Middleware-And-Auth.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
