[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 02-01. Server & Client Components — Syntax](02-01-Syntax-Server-And-Client-Components.md) | [➡️ Следваща: 03-01. Data Fetching, Server Actions & Caching — Syntax](03-01-Syntax-Data-Fetching-And-Server-Actions.md)

---

# ▲ 03-00. Data Fetching, Server Actions & Caching (Теория)

> **Резюме:** В традиционните SPA приложения (React + Vite), за да запишете една форма в базата данни, трябва да създадете API контролер, да пишете `fetch('/api/...')` в клиента, да управлявате ръчно `isLoading` и след това да презаредите списъка. В Next.js **Server Components** четат данните директно на сървъра, а **Server Actions (`'use server'`)** ви позволяват да извиквате сървърни функции директно от `<form action={...}>` — точно както `OnPostAsync()` в ASP.NET Razor Pages.

---

## 1. Четене на Данни (Data Fetching) на Сървъра

В Next.js App Router имате два основни начина за зареждане на данни в Server Component:
1. **Директна заявка към база данни / ORM (Prisma, Drizzle, SQL):** Тъй като кодът се изпълнява на сървъра, няма нужда да правите HTTP заявка към самите себе си — викате директно сервизния слой (както в ASP.NET Core инжектирате `IProductService` в страницата).
2. **Разширеният `fetch()` API:** Когато комуникирате с външен REST микросървис (напр. .NET Web API), Next.js разширява стандартния браузърен `fetch()` с опции за кеширане и автоматична **дедупликация** (ако 3 компонента на една страница поискат същия URL по време на един рендер, Next.js прави само 1 реална HTTP заявка!).

### Избягване на Request Waterfalls (Водопадни Заявки):
Ако извикате два `await` един след друг, втората заявка ще чака първата да приключи. Когато данните не зависят едни от други, винаги ги стартирайте паралелно с **`Promise.all([getUsers(), getStats()])`**.

---

## 2. Какво са Server Actions (`'use server'`)?

**Server Action** е асинхронна функция, маркирана с директивата **`'use server'`**, която се изпълнява **гарантирано само на сървъра**, но може да бъде подадена директно на атрибута `action` на HTML форма (`<form action={createProduct}>`) или извикана при клик на бутон.

| Стъпка в жизнения цикъл | Какво се случва под капака | Аналог в ASP.NET Core |
| :--- | :--- | :--- |
| **1. Дефиниране** | Създавате `async function createItem(formData: FormData)` с `'use server'` | Метод `public async Task<IActionResult> OnPostAsync()` в Razor Page |
| **2. Изпращане (Submit)** | При натискане на Submit Next.js автоматично прави `POST` заявка към скрит вътрешен endpoint със сериализираните данни от формата | Стандартно `POST` изпращане на форма с Anti-Forgery Token |
| **3. Валидация & Запис** | На сървъра валидирате данните (със **Zod**) и записвате в базата данни | Валидация на `ModelState` и запис чрез EF Core |
| **4. Обновяване на UI (`revalidatePath`)** | Извиквате `revalidatePath('/products')`, което изчиства кеша и обновява списъка на екрана **без презареждане на страницата** | `RedirectToPage()` с обновени данни |

---

## 3. Прогресивно Подобрение и Състояние на Формата (`useActionState`)

* **Progressive Enhancement:** Тъй като Server Actions работят върху стандартния HTML атрибут `<form action={...}>`, формата може да се изпрати дори преди JavaScript пакетът в браузъра да е напълно зареден!
* **`useActionState` (в React 19 / модерен Next.js):** Специален React Hook за Client компоненти, който свързва форма със Server Action и автоматично ни дава:
  1. `state` — върнатите грешки от валидацията или съобщение за успех от сървъра.
  2. `formAction` — обвитата функция, която подаваме на `<form action={formAction}>`.
  3. `isPending` — булев флаг (`true`/`false`), докато сървърът обработва заявката (за да деактивираме бутона и да покажем *"Запазване..."*).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ▲ Next.js](README.md) | [⬅️ Предишна: 02-01. Server & Client Components — Syntax](02-01-Syntax-Server-And-Client-Components.md) | [➡️ Следваща: 03-01. Data Fetching, Server Actions & Caching — Syntax](03-01-Syntax-Data-Fetching-And-Server-Actions.md)

© 2026 Dev-Library / ▲ Next.js Full-Stack Architecture
