[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 97. Next.js Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

---

# 🛠️ 98. Common Errors, Edge Cases & Fixes (Next.js)

> **Резюме:** Най-честите грешки, с които се сблъскват начинаещите в **Next.js App Router**, точното им обяснение и готови решения.

---

## 1. `Error: You're importing a component that needs useState / useEffect. It only works in a Client Component`

* **Причина:** Опитали сте да използвате React Hook (`useState`, `useEffect`, `useActionState`) или браузърно събитие (`onClick`) във файл без директивата `'use client'` (тъй като по подразбиране всички файлове са Server Components).
* **Решение:** Добавете `'use client';` на **първия ред** във файла (преди всички `import` редове) или изнесете интерактивния бутон/форма в отделен клиентски компонент.

---

## 2. `Hydration failed because the initial UI does not match what was rendered on the server` (Hydration Mismatch)

* **Причина:** HTML кодът, генериран на сървъра, се различава от този, който React генерира при първото зареждане в браузъра. Най-често се случва при използване на `new Date().toLocaleTimeString()`, `Math.random()`, `window.innerWidth` или четене от `localStorage` директно по време на рендера.
* **Решение:** Изнесете стойностите, зависещи от браузъра, вътре в `useEffect` (който се изпълнява чак след като браузърът е заредил страницата):
```tsx
'use client';
import { useState, useEffect } from 'react';

export function ClientClock() {
  const [time, setTime] = useState<string>('');

  // Изпълнява се САМО в браузъра след хидратацията — няма разминаване със сървъра!
  useEffect(() => {
    setTime(new Date().toLocaleTimeString());
  }, []);

  return <span>{time || 'Зареждане на час...'}</span>;
}
```

---

## 3. Забравен `await` пред `params`, `searchParams` или `cookies()`

* **Причина:** В модерния Next.js динамичните свойства `params`, `searchParams`, `cookies()` и `headers()` са асинхронни (връщат `Promise`). Опитът да напишете `params.id` без `await` води до `undefined` или грешка при изпълнение.
* **Решение:** Винаги ги изчаквайте с `await`:
```tsx
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params; // Задължително await!
  return <h1>Продукт #{id}</h1>;
}
```

---

## 4. Извикване на `redirect()` вътре в блок `try { ... } catch { ... }`

* **Причина:** Под капака функцията `redirect('/login')` на Next.js работи, като **хвърля специално вътрешно изключение (Error)**, за да прекъсне текущото рендериране. Ако я сложите вътре в `try/catch`, вашият `catch` блок ще „хване“ редиректа и пренасочването няма да сработи!
* **Решение:** Винаги извиквайте `redirect()` **извън и след** `try/catch` блока:
```tsx
let isSuccess = false;
try {
  await saveToDatabase();
  isSuccess = true;
} catch (error) {
  return { message: 'Грешка при запис' };
}

// Извън try/catch блока!
if (isSuccess) {
  redirect('/dashboard');
}
```

---

## 5. `Error: Functions cannot be passed directly to Client Components unless you explicitly expose it by marking it with "use server"`

* **Причина:** Опитали сте да подадете обикновена функция (напр. `onFilter={() => ...}`) като prop от Server Component към Client Component. Сървърът не може да сериализира обикновени JS функции по мрежата към браузъра.
* **Решение:** Можете да подавате само **сериализируеми данни** (strings, numbers, booleans, масиви, обикновени обекти) или истински **Server Actions** (`'use server'`).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 97. Next.js Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
