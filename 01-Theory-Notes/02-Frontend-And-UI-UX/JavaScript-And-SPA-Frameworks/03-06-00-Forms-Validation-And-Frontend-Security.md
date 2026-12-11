[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-05-01. Zustand & TanStack Query — Syntax](03-05-01-Syntax-Client-State-Vs-Server-State.md) | [➡️ Следваща: 03-06-01. React Hook Form, Reactive Forms & Zod — Syntax](03-06-01-Syntax-Forms-Validation-And-Frontend-Security.md)

---

# ⚛️ 03-06-00. Forms, Validation & Frontend Security (Теория)

> **Резюме:** Потребителските форми са основният канал за въвеждане на данни в SPA приложенията и най-честият източник на производителни проблеми и уязвимости. Този урок сравнява **Controlled срещу Uncontrolled компоненти**, разглежда архитектурата на **React Hook Form** и **Angular Reactive Forms**, споделената декларативна валидация със **Zod (Single Source of Truth)** и ключовите защити във фронтенда срещу **XSS**, **CSRF** и **Open Redirect** атаки.

---

## 1. Controlled срещу Uncontrolled Компоненти

В уеб браузъра DOM елементите (`<input>`, `<select>`, `<textarea>`) притежават собствено вътрешно състояние. Съществуват два архитектурни подхода за управлението им:

| Критерий | Controlled Components (Управлявани) | Uncontrolled Components (Неуправлявани) |
| :--- | :--- | :--- |
| **Източник на истината** | Състоянието на фреймуърка (`useState` / `FormControl`) — подава се чрез `value` + `onChange` | Самият DOM възел в браузъра — чете се при нужда чрез `ref` или `FormData` |
| **Ре-рендери при писане** | Пререндерира компонента **при всяко натискане на клавиш** | **Нулеви ре-рендери** по време на писане (максимална производителност при големи форми) |
| **Кога се използва** | Динамично маскиране на вход (кредитна карта), мигновено търсене | Стандартни и големи форми за регистрация, настройки, поръчки (**React Hook Form**) |

### Как работи React Hook Form?
**React Hook Form** комбинира най-доброто от двата свята: използва **Uncontrolled** DOM референции (`register('email')`), за да избегне ре-рендерите при всяко натискане на клавиш, но пререндерира изолирано само когато се промени валидационният статус (`errors`, `isSubmitting`, `isValid`).

---

## 2. Споделена Валидация със Zod (Full-Stack Single Source of Truth)

В съвременните TypeScript монорепозитории (или споделени пакети) дефинирате **една Zod схема**, която се използва едновременно:
1. **На Фронтенда:** За мигновена обратна връзка към потребителя (`onBlur` / `onSubmit`) и автоматично извличане на TypeScript типа на формата чрез `z.infer<typeof schema>`.
2. **На Бекенда (Express / NestJS):** За строга защита на API входа.

> **Правило:** *Фронтенд валидацията е **само за по-добро потребителско изживяване (UX)** — тя никога не замества сървърната валидация.*

---

## 3. Сигурност във Фронтенда (Frontend Security Checklist)

### 3.1. XSS (Cross-Site Scripting) и Sanitization
React и Angular по подразбиране **екранират (escape)** всички текстови низове, поставени в шаблоните (`{userInput}` или `{{ userInput }}`), превръщайки `<script>` в безопасен текст `&lt;script&gt;`. Уязвимостите възникват, когато разработчикът умишлено заобиколи тази защита:
* **Опасни API-та:** `dangerouslySetInnerHTML` (React), `[innerHTML]` / `bypassSecurityTrustHtml()` (Angular), `element.innerHTML = ...` (Vanilla JS) и динамични `href={userUrl}` (атакуващият може да подаде `javascript:alert(document.cookie)`).
* **Защита:** Винаги санитизирайте суровия HTML с доказана библиотека като **`DOMPurify`** преди рендериране и валидирайте, че външните линкове започват с `http://` или `https://`.

### 3.2. Сигурно Съхранение на Токени и CSRF
* **Избягвайте `localStorage` за JWT токени:** Всеки инсталиран npm пакет или XSS скрипт има пълен достъп до `window.localStorage`. Използвайте **`httpOnly; Secure; SameSite=Lax`** бисквитки, управлявани от сървъра.
* **Изпращане на бисквитки при Cross-Origin заявки:** Когато фронтендът (`https://example.com`) комуникира с бекенд на друг поддомейн (`https://example.com`), `fetch` и `axios` **не изпращат бисквитки по подразбиране**. Трябва изрично да подадете `credentials: 'include'` (в `fetch`) или `withCredentials: true` (в `axios` / Angular `HttpClient`).

### 3.3. Защита от Open Redirect при Login
Ако след вход пренасочвате потребителя към параметър от URL адреса (`?returnUrl=/dashboard`), винаги проверявайте дали пътят е **относителен вътрешен път** (`returnUrl.startsWith('/') && !returnUrl.startsWith('//')`), за да не може атакуващ да изпрати фишинг линк `/login?returnUrl=https://evil-site.com`.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-05-01. Zustand & TanStack Query — Syntax](03-05-01-Syntax-Client-State-Vs-Server-State.md) | [➡️ Следваща: 03-06-01. React Hook Form, Reactive Forms & Zod — Syntax](03-06-01-Syntax-Forms-Validation-And-Frontend-Security.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
