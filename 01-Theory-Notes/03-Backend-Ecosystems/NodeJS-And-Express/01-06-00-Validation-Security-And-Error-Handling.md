[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-05-01. Auth, bcrypt & JWT — Syntax](01-05-01-Syntax-Sessions-Cookies-And-JWT-Authentication.md) | [➡️ Следваща: 01-06-01. Zod Validation, Security & Errors — Syntax](01-06-01-Syntax-Validation-Security-And-Error-Handling.md)

---

# 🟩 01-06-00. Data Validation, Security & Global Error Handling (Теория)

> **Резюме:** Всеки входен пакет от клиента е потенциално опасен, докато не бъде валидиран и санитизиран. Този урок разглежда архитектурата на входната валидация чрез декларативни схеми (**Zod**), централизираната обработка на грешки в Express (**Operational vs Programmer Errors**), защитата на HTTP заглавията (**Helmet**), правилата на **CORS** и предотвратяването на **NoSQL Injection**, **XSS** и **Brute-Force** атаки.

---

## 1. Валидация на Входния Периметър (Schema-Based Validation)

Никога не разчитайте единствено на фронтенд валидацията — всеки може да изпрати директна HTTP заявка през `curl` или Postman. Валидацията трябва да се извършва на границата на системата (преди контролера и базата данни) за **трите канала**: `req.body`, `req.params` и `req.query`.

### Защо Schema Validation (Zod) вместо ръчни `if` проверки?
* **Декларативност и четимост:** Правилата за типове, дължини, формати (email, UUID) и трансформации (`.trim()`, `.toLowerCase()`) са описани на едно място.
* **Предотвратяване на Mass Assignment / Prototype Pollution:** Схемите автоматично премахват непознати полета от `req.body` (напр. ако атакуващ подаде `{ "email": "...", "role": "admin" }`, непозволеното поле `role` се отрязва преди да стигне до базата).
* **Тип-безопасност в Runtime:** Гарантира, че `req.body.age` е действително `number`, а не обект или масив.

---

## 2. Архитектура на Глобалния Error Handling

В добре структурирания бекенд контролерите и сървисите **не форматират HTTP грешки поотделно**, а хвърлят стандартизирани грешки, които се улавят от един **Global Error-Handling Middleware** накрая на веригата.

### Двата фундаментални типа грешки:
1. **Operational Errors (Оперативни / Очаквани грешки):** Предвидими ситуации по време на нормална работа (напр. невалидни входни данни `400`, изтекъл токен `401`, липсващ ресурс `404`, дублиран имейл `409`). Системата знае как да ги обработи и връща ясно, контролирано съобщение на клиента.
2. **Programmer Errors (Програмни бъгове):** Неочаквани дефекти в кода (напр. `TypeError: Cannot read properties of undefined`, грешна SQL/Mongo заявка, липсваща променлива на средата).
   * **Златно правило за сигурност:** В Production среда **никога** не изпращайте `err.stack` или сурови съобщения от базата данни към клиента! Логвайте пълната грешка вътрешно, а на клиента върнете генерично `500 Internal Server Error`.

---

## 3. Ключови Уеб Уязвимости и Защитни Механизми (OWASP)

| Атака / Риск | Механизъм на атаката | Защита в Node.js & Express |
| :--- | :--- | :--- |
| **NoSQL Operator Injection** | Подаване на JSON обект вместо низ в логин заявка: `{ "email": { "$ne": null }, "password": ... }`, което заобикаля проверката в MongoDB | Строга валидация на типовете (Zod гарантира, че `email` е `string`, а не обект) + санитизация |
| **XSS (Cross-Site Scripting)** | Инжектиране на зловреден `<script>` таг в коментари или профилни данни | Екраниране на изхода при SSR (`{{var}}`), санитизация на HTML вход, `Content-Security-Policy` хедър и `httpOnly` бисквитки |
| **CORS Misconfiguration** | Зловреден сайт прави заявки от името на логнат потребител към вашето API | Изричен списък (Allowlist) на доверени домейни в `cors({ origin: [...] })`, никога `origin: '*'` в комбинация с `credentials: true` |
| **Brute-Force / DoS** | Автоматизирани опити за отгатване на пароли или наводняване на API с хиляди заявки | **Rate Limiting** (`express-rate-limit`) по IP адрес (напр. макс. 5 опита за вход на 15 минути) и лимит на размера на JSON тялото (`express.json({ limit: '100kb' })`) |
| **Information Disclosure** | Заглавието `X-Powered-By: Express` разкрива на атакуващите използвания стек и версия | Използване на **`helmet()`**, който премахва `X-Powered-By` и добавя защитни HTTP хедъри (`HSTS`, `X-Content-Type-Options`, `X-Frame-Options`) |

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-05-01. Auth, bcrypt & JWT — Syntax](01-05-01-Syntax-Sessions-Cookies-And-JWT-Authentication.md) | [➡️ Следваща: 01-06-01. Zod Validation, Security & Errors — Syntax](01-06-01-Syntax-Validation-Security-And-Error-Handling.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
