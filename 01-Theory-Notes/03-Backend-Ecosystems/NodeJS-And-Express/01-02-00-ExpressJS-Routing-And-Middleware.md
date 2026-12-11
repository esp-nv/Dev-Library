[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-01-01. Streams, Buffers & FS — Syntax](01-01-01-Syntax-Streams-Buffers-FS-And-Events.md) | [➡️ Следваща: 01-02-01. Express.js & Middleware — Syntax](01-02-01-Syntax-ExpressJS-Routing-And-Middleware.md)

---

# 🟩 01-02-00. Express.js Architecture, Routing & Middleware (Теория)

> **Резюме:** **Express.js** е минималистичен уеб фреймуърк върху вградения `node:http` модул, изграден изцяло около конвейер (pipeline) от функции, наречени **Middlewares**. Този урок разглежда жизнения цикъл на HTTP заявката в Express, веригата за обработка чрез `next()`, модулното маршрутизиране с **`express.Router()`**, обслужването на статични ресурси и разликите между **Express 4** и **Express 5** при асинхронни грешки.

---

## 1. Архитектура на Express.js и Middleware Pipeline

В суровия `node:http` сървър разработчиците трябва ръчно да парсват URL адреси, да четат потоци от байтове за `req.body`, да задават хедъри и да пишат големи `if/else` конструкции за маршрутизация. Express.js абстрахира тези задачи, като превръща обработката на всяка заявка в поредица от малки, изолирани стъпки (**Middleware Stack**).

```text
[HTTP Request] ──▶ [Middleware 1: Logger] ──next()──▶ [Middleware 2: JSON Parser]
                                                               │
                                                             next()
                                                               ▼
[HTTP Response] ◀── [Route Handler: Controller] ◀──next()── [Middleware 3: Auth Guard]
```

### Какво е Middleware?
Middleware е функция с достъп до обекта на заявката (`req`), обекта на отговора (`res`) и следващата функция във веригата (`next`):

```javascript
function middleware(req, res, next) { ... }
```

Всяка Middleware функция може да направи **едно от следните четири неща**:
1. Да изпълни произволен код (напр. логване на времето за заявката).
2. Да модифицира обектите `req` или `res` (напр. `express.json()` закача парснатия обект към `req.body`, а Auth Guard закача `req.user`).
3. Да **прекрати цикъла заявка–отговор**, като изпрати отговор към клиента (`res.json()`, `res.send()`, `res.status(401).end()`).
4. Да извика **`next()`**, предавайки контрола на следващия Middleware. *Ако нито изпрати отговор, нито извика `next()`, заявката увисва (hangs) до изтичане на таймаута на клиента.*

---

## 2. Видове Middlewares и Ред на Изпълнение

Редът на регистриране чрез `app.use()` и `app.METHOD()` е **строго последователен** (отгоре надолу):

1. **Application-level Middleware:** Регистрират се директно върху инстанцията `app` (`app.use(...)`, `app.get(...)`). Изпълняват се за всяка заявка или за конкретен път.
2. **Router-level Middleware:** Работят по същия начин, но са обвързани с изолирана инстанция на `express.Router()`.
3. **Built-in Middleware:** Вградени в Express:
   * `express.json()` — парсва входящи заявки с `Content-Type: application/json` в `req.body`.
   * `express.urlencoded({ extended: true })` — парсва HTML форми (`application/x-www-form-urlencoded`).
   * `express.static('public')` — обслужва директно статични файлове (HTML, CSS, изображения, клиентски JS).
4. **Third-party Middleware:** Външни npm пакети (напр. `cors`, `helmet`, `morgan`, `cookie-parser`).
5. **Error-handling Middleware:** Специални функции с **4 аргумента** — `(err, req, res, next)`. Express разпознава броя на параметрите (`fn.length === 4`) и прескача всички нормални middlewares, когато се извика `next(err)`.

---

## 3. Routing (Маршрутизация) и Извличане на Данни

Маршрутизацията определя как приложението отговаря на клиентска заявка към конкретен **URI (път)** и **HTTP метод** (`GET`, `POST`, `PUT`, `PATCH`, `DELETE`).

### Трите основни канала за подаване на данни от клиента:

| Източник | Свойство в `req` | Пример за URL / Заявка | Типична употреба |
| :--- | :--- | :--- | :--- |
| **Route Parameters** | `req.params` | `GET /api/users/42` (`{ id: '42' }`) | Идентификация на конкретен ресурс |
| **Query String** | `req.query` | `GET /api/products?sort=price&page=2` | Филтриране, сортиране, странициране |
| **Request Body** | `req.body` | `POST /api/login` (`{ "email": "..." }`) | Създаване или обновяване на данни (изисква body parser) |

> **Модулна архитектура с `express.Router()`:** Вместо всички маршрути да живеят в `index.js`, всеки домейн (напр. `users`, `products`, `orders`) има собствен Router файл, който се монтира в главното приложение чрез `app.use('/api/products', productsRouter)`.

---

## 4. Server-Side Rendering (SSR) с Express и Handlebars

Освен като REST API сървър, Express често се използва за рендериране на динамични HTML страници на сървъра чрез **Template Engines** (като **Handlebars / `express-handlebars`**, EJS или Pug).

* **Принцип на работа:** Сървърът извлича данните от базата, подава ги на HTML шаблон (`.hbs`), компилира крайния HTML документ и го изпраща към браузъра (`res.render('catalog', { products })`).
* **Layouts & Partials:** Позволяват споделяне на обща обвивка (`main.hbs` с `<header>` и `<footer>`) и преизползваеми UI фрагменти (напр. `{{> productCard}}`).
* **Сигурност по подразбиране:** Изразът `{{variable}}` автоматично екранира HTML символите (защита от XSS атаки), докато `{{{rawHtml}}}` ги вмъква директно (използва се само за проверено съдържание).

---

## 5. Express 4 срещу Express 5: Асинхронни Грешки

* **Капанът в Express 4:** Express 4 не улавя автоматично отхвърлени Promises (`rejected Promises`) вътре в `async` route handlers. Ако в `async (req, res) => { ... }` възникне грешка без `try/catch` и `next(err)`, процесът в Node.js се срива с `UnhandledPromiseRejection`.
* **Подобрението в Express 5:** Express 5 автоматично улавя отхвърлените Promises от `async` функции и ги препраща към Error-Handling Middleware-а без нужда от допълнителни обвивки (wrappers).

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-01-01. Streams, Buffers & FS — Syntax](01-01-01-Syntax-Streams-Buffers-FS-And-Events.md) | [➡️ Следваща: 01-02-01. Express.js & Middleware — Syntax](01-02-01-Syntax-ExpressJS-Routing-And-Middleware.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
