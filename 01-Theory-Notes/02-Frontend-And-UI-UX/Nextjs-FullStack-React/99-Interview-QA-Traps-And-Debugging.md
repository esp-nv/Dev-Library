[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 🎯 99. Interview Q&A, Скрити Капани & Debugging (Next.js)

> **Резюме:** Подбрани въпроси за технически интервюта по **Next.js**, класически архитектурни капани и практични техники за дебъгване на сървърни и клиентски компоненти.

---

## 1. Въпроси и Отговори за Технически Интервюта

### Q1: Какво представлява Hydration (Хидратацията) в Next.js?
**Отговор:** Когато потребител отвори страница в Next.js, сървърът първо изпраща готов статичен HTML, за да може съдържанието да се визуализира мигновено на екрана (добро FCP и SEO). След това браузърът изтегля JavaScript кода само за **Client Components** (`'use client'`) и React „прикачва“ слушателите за събития (`onClick`, `onChange`) и състоянието (`useState`) към вече съществуващите HTML елементи — този процес се нарича **Hydration**.

### Q2: Каква е разликата между Server Action (`'use server'`) и Route Handler (`route.ts`)?
**Отговор:**
* **Server Action** е RPC-подобна сървърна функция, създадена специално за мутации на данни от UI компоненти и HTML форми вътре в самото Next.js приложение (поддържа прогресивно подобрение, `useActionState` и автоматично ревалидиране на кеша с `revalidatePath`).
* **Route Handler (`route.ts`)** е стандартен HTTP REST endpoint (`GET`, `POST`, `DELETE`), който се използва за външни клиенти (мобилни приложения, Webhooks от платежни системи) или когато трябва да върнете суров файл/поток.

### Q3: Защо импортирането на Server Component директно вътре в Client Component не работи и как се заобикаля?
**Отговор:** Когато поставите `'use client'` най-отгоре във файл, Next.js създава „клиентска граница“ — всеки модул, импортиран директно в този файл, автоматично се пакетира в клиентския JavaScript bundle. За да вградите сървърен компонент вътре в клиентски (напр. сървърна таблица вътре в клиентски табове или модал), го подавате отгоре като prop **`children`** (Composition Pattern), така че той да се рендерира на сървъра и да се вмъкне като готов слот.

### Q4: Каква е разликата между `layout.tsx` и `template.tsx`?
**Отговор:** И двата файла обвиват дъщерните страници, но **`layout.tsx` запазва състоянието си** и не се монтира наново при навигация между съседни маршрути, докато **`template.tsx` създава чисто нова инстанция** при всяка промяна на URL адреса (полезно за анимации при влизане в страница или зануляване на форма/аналитика при всяко посещение).

---

## 2. Скрити Капани в Next.js (Logical Traps)

### Капан 1: Изтичане на чувствителни полета от базата данни към Client Component
* **Проблем:** В Server Component правите `const user = await db.user.findUnique(...)`, който съдържа `passwordHash` или `internalSecret`, и подавате целия обект `<UserProfileCard user={user} />` на Client Component. Next.js сериализира целия `user` обект в HTML-а и чувствителните полета стават видими в браузъра!
* **Решение:** Винаги създавайте чист **DTO (Data Transfer Object)** на сървъра (точно както правите с ViewModels / DTOs в ASP.NET Core), преди да подадете данни на Client Component:
```tsx
// Безопасно подаване само на публичните полета (DTO)
const safeUserDto = { id: user.id, name: user.name, avatarUrl: user.avatarUrl };
return <UserProfileCard user={safeUserDto} />;
```

### Капан 2: `next/navigation` срещу `next/router`
* **Проблем:** В по-стари туториали се използва `import { useRouter } from 'next/router'`, което в App Router хвърля грешка `NextRouter was not mounted`.
* **Решение:** В App Router винаги импортирайте навигационните инструменти от **`next/navigation`**.

---

## 3. Дебъгване в Next.js (Server vs Browser)

1. **Къде излиза `console.log()`?**
   * В **Server Component** или **Server Action** — `console.log()` се отпечатва **в терминала (конзолата на сървъра)**, а *не* в конзолата на браузъра!
   * В **Client Component (`'use client'`)** — `console.log()` се отпечатва **в DevTools конзолата на браузъра** (F12).
2. **Дебъгване с Breakpoints във VS Code:** Можете да стартирате Next.js с `NODE_OPTIONS='--inspect' npm run dev` и да закачите VS Code Debugger, за да спирате изпълнението на сървърните компоненти и Server Actions на конкретен ред — точно както дебъгвате C# код във Visual Studio.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
