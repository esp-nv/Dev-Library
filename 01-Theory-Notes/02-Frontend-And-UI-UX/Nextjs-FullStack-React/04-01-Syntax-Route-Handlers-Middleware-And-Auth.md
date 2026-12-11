[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 04-00. Route Handlers, Middleware & Auth](04-00-Route-Handlers-Middleware-And-Auth.md) | [➡️ Следваща: 96. Performance, Caching & Bundle Optimization](96-Performance-And-Caching-Optimization.md)

---

# ▲ 04-01. Route Handlers, Middleware & Auth — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: създаване на REST API крайни точки (**`GET` и `POST` в `route.ts`**), прехващане и защита на страници чрез **`src/middleware.ts`** и изграждане на сигурен сървърен **Data Access Layer (`verifySession`)** с **`HttpOnly` Cookies**.

---

## 1. Създаване на REST API Endpoint (`src/app/api/tasks/route.ts`)

```tsx
// NextRequest и NextResponse са разширени класове на Next.js върху стандартните
// уеб Request и Response обекти (аналог на HttpRequest и IActionResult в ASP.NET)
import { NextRequest, NextResponse } from 'next/server';
import { z } from 'zod';

// Примерни данни в паметта (в реален проект тук четете от база данни)
const tasks = [
  { id: '1', title: 'Научи Next.js App Router', completed: true },
  { id: '2', title: 'Свържи бекенд API', completed: false },
];

// 1. Обработка на GET /api/tasks (връща списък в JSON формат)
export async function GET(request: NextRequest) {
  // Четене на query параметър от URL, напр. /api/tasks?completed=true
  const completedFilter = request.nextUrl.searchParams.get('completed');

  if (completedFilter !== null) {
    const isCompleted = completedFilter === 'true';
    const filtered = tasks.filter((t) => t.completed === isCompleted);
    return NextResponse.json(filtered, { status: 200 });
  }

  // Връщаме JSON масив със статус код 200 OK
  return NextResponse.json(tasks, { status: 200 });
}

// Схема за валидация на входящото JSON тяло при POST заявка
const CreateTaskSchema = z.object({
  title: z.string().min(3, 'Заглавието трябва да е поне 3 символа'),
});

// 2. Обработка на POST /api/tasks (създава нов запис)
export async function POST(request: NextRequest) {
  try {
    // Парсваме JSON тялото от заявката
    const body = await request.json();
    const parsed = CreateTaskSchema.safeParse(body);

    // Ако данните са невалидни, връщаме статус 400 Bad Request
    if (!parsed.success) {
      return NextResponse.json(
        { error: 'Невалидни данни', details: parsed.error.flatten() },
        { status: 400 }
      );
    }

    const newTask = {
      id: String(Date.now()),
      title: parsed.data.title,
      completed: false,
    };
    tasks.push(newTask);

    // Връщаме създадения обект със статус 201 Created
    return NextResponse.json(newTask, { status: 201 });
  } catch {
    return NextResponse.json(
      { error: 'Невалиден JSON формат в заявката' },
      { status: 400 }
    );
  }
}
```

---

## 2. Защита на Маршрути с Middleware (`src/middleware.ts`)

```tsx
// Този файл стои директно в src/middleware.ts и се изпълнява ПРЕДИ зареждане на страницата
import { NextRequest, NextResponse } from 'next/server';

// Списък с маршрути, които изискват потребителят да е влязъл в профила си
const PROTECTED_ROUTES = ['/dashboard', '/profile', '/settings'];

export function middleware(request: NextRequest) {
  // Взимаме пътя от URL адреса (например "/dashboard")
  const { pathname } = request.nextUrl;

  // Проверяваме дали текущият адрес започва с някой от защитените маршрути
  const isProtected = PROTECTED_ROUTES.some((route) =>
    pathname.startsWith(route)
  );

  if (isProtected) {
    // Четем сесийната бисквитка (Cookie) от входящата HTTP заявка
    const sessionToken = request.cookies.get('session_token')?.value;

    // Ако няма токен, пренасочваме незабавно към /login
    if (!sessionToken) {
      const loginUrl = new URL('/login', request.url);
      // Запазваме адреса, към който е тръгнал потребителят, за да го върнем там след вход
      loginUrl.searchParams.set('callbackUrl', pathname);
      return NextResponse.redirect(loginUrl);
    }
  }

  // Позволяваме на заявката да продължи нормално към страницата
  return NextResponse.next();
}

// Ограничаваме Middleware да НЕ се пуска за системни файлове и картинки
export const config = {
  matcher: ['/((?!_next/static|_next/image|favicon.ico).*)'],
};
```

---

## 3. Data Access Layer & HttpOnly Cookie Сесия (`src/lib/auth.ts`)

```tsx
// Тази директива гарантира, че файлът НИКОГА няма да попадне в браузъра!
import 'server-only';

import { cookies } from 'next/headers';
import { redirect } from 'next/navigation';

// 1. Записване на сигурна HttpOnly бисквитка при успешен вход (извиква се в Server Action)
export async function createSessionCookie(jwtToken: string) {
  // В модерния Next.js cookies() е асинхронна функция и се чака с await
  const cookieStore = await cookies();

  cookieStore.set('session_token', jwtToken, {
    httpOnly: true, // JavaScript в браузъра НЕ може да чете бисквитката (защита от XSS!)
    secure: process.env.NODE_ENV === 'production', // Изпраща се само по HTTPS в production
    sameSite: 'lax', // Защита от CSRF атаки
    path: '/',
    maxAge: 60 * 60 * 24 * 7, // Валидност: 7 дни в секунди
  });
}

// 2. Проверка на сесията вътре в защитена Server страница или Server Action
export async function verifySession() {
  const cookieStore = await cookies();
  const token = cookieStore.get('session_token')?.value;

  if (!token) {
    // Ако няма валидна сесия, пренасочваме към страницата за вход
    redirect('/login');
  }

  // Тук в реален проект верифицирате подписа на JWT токена (напр. с библиотеката jose)
  return {
    userId: 'user-42',
    role: 'Admin',
  };
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 04-00. Route Handlers, Middleware & Auth](04-00-Route-Handlers-Middleware-And-Auth.md) | [➡️ Следваща: 96. Performance, Caching & Bundle Optimization](96-Performance-And-Caching-Optimization.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
