[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-04-01. Mongoose ODM & MongoDB — Syntax](01-04-01-Syntax-NoSQL-Databases-And-Mongoose-ODM.md) | [➡️ Следваща: 01-05-01. Auth, bcrypt & JWT — Syntax](01-05-01-Syntax-Sessions-Cookies-And-JWT-Authentication.md)

---

# 🟩 01-05-00. Sessions, Cookies & JWT Authentication (Теория)

> **Резюме:** Удостоверяването на самоличността (**Authentication**) и контролът на достъпа (**Authorization**) са фундаментът на сигурността в уеб приложенията. Този урок разглежда криптографското съхранение на пароли чрез **`bcrypt`**, сравнява **Stateful Sessions** със **Stateless JWT (JSON Web Tokens)**, обяснява сигурното предаване чрез **`httpOnly` Cookies** и описва архитектурата на **RBAC (Role-Based Access Control)** Middlewares.

---

## 1. Authentication срещу Authorization

* **Authentication (Автентикация — `401 Unauthorized`):** *„Кой си ти?“* — Процесът на потвърждаване на самоличността на потребителя (чрез имейл/парола, OAuth, API ключ) и издаване на удостоверение (сесия или токен).
* **Authorization (Оторизация — `403 Forbidden`):** *„Какво имаш право да правиш?“* — Проверка дали вече разпознатият потребител притежава необходимата роля (`admin`, `editor`) или собственост (`ownerId === user.id`) за достъп до конкретен ресурс.

---

## 2. Криптографско Хеширане на Пароли (`bcrypt`)

Паролите **никога** не се съхраняват в чист текст и **никога** не се криптират (криптирането е обратимо). Използват се еднопосочни криптографски хеш функции, специално проектирани да бъдат бавни срещу Brute-Force и Rainbow Table атаки:

* **Salt (Сол):** Криптографски случаен низ, генериран уникално за всеки потребител и добавян към паролата преди хеширане. Така двама потребители с една и съща парола имат напълно различни хешове в базата.
* **Cost Factor / Salt Rounds (напр. `12`):** Определя броя итерации (\(2^{12} = 4096\)), като умишлено забавя изчислението до ~250–300 ms — незабележимо за легитимния потребител при вход, но пагубно за атакуващ, опитващ милиони комбинации в секунда.
* **Алтернативи:** Освен `bcrypt`, съвременният стандарт на OWASP препоръчва **Argon2id** (устойчив и на GPU/ASIC атаки).

---

## 3. Stateful Sessions срещу Stateless JWT

HTTP е **Stateless** протокол — сървърът не помни предишните заявки. Съществуват два основни архитектурни модела за поддържане на автентикационно състояние:

| Критерий | Stateful Sessions (Cookie + Session Store) | Stateless JWT (JSON Web Tokens) |
| :--- | :--- | :--- |
| **Къде се пази състоянието** | На сървъра (в паметта, Redis или база данни); клиентът получава само `sessionId` | В самия токен при клиента (самоописващ се криптографски подписан JSON) |
| **Проверка при заявка** | Изисква четене от Session Store (Redis/DB) при всяка заявка | **Не изисква** заявка към базата (само математическа проверка на подписа) |
| **Моментално прекратяване (Revocation)** | **Мигновено** (изтривате записа от Redis и потребителят е изхвърлен) | Трудно преди изтичане (`exp`), изисква Token Blacklist или кратки Access + Refresh токени |
| **Хоризонтално мащабиране** | Изисква споделен Session Store (напр. Redis) между инстанциите | Мащабира се тривиално — всеки сървър валидира подписа със споделения `JWT_SECRET` |

---

## 4. Анатомия на JWT (JSON Web Token)

Един JWT представлява три Base64Url-кодирани части, разделени с точки: `Header.Payload.Signature`

```text
eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9   <-- 1. Header (Алгоритъм: HS256, Тип: JWT)
.
eyJzdWIiOiI0MiIsInJvbGUiOiJhZG1pbiJ9   <-- 2. Payload (Claims: sub, role, iat, exp)
.
SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_ad  <-- 3. Signature: HMACSHA256(base64(Header) + "." + base64(Payload), SECRET)
```

> **Критично правило за сигурност:** *Payload частта на JWT е **кодирана (Base64Url), а НЕ криптирана**! Всеки може да я декодира и прочете съдържанието ѝ. Никога не поставяйте пароли, ЕГН или чувствителни лични данни вътре в JWT payload.*

---

## 5. Къде да Съхраняваме Токена: `httpOnly` Cookies срещу `localStorage`

* **`localStorage` / `sessionStorage`:** Достъпни са през JavaScript (`window.localStorage`). Ако в сайта има дори една **XSS (Cross-Site Scripting)** уязвимост, зловреден скрипт може да прочете токена и да го изпрати на атакуващия.
* **`httpOnly` Cookie (Индустриален стандарт за уеб):**
  * **`httpOnly: true`:** Браузърът **забранява** достъпа до бисквитката от JavaScript (`document.cookie`), което я защитава от XSS кражба.
  * **`secure: true`:** Изпраща се само по криптирана **HTTPS** връзка.
  * **`sameSite: 'lax'` или `'strict'`:** Защитава от **CSRF (Cross-Site Request Forgery)** атаки при заявки от външни домейни.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-04-01. Mongoose ODM & MongoDB — Syntax](01-04-01-Syntax-NoSQL-Databases-And-Mongoose-ODM.md) | [➡️ Следваща: 01-05-01. Auth, bcrypt & JWT — Syntax](01-05-01-Syntax-Sessions-Cookies-And-JWT-Authentication.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
