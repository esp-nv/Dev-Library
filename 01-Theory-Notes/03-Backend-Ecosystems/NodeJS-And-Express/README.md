[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [▶️ Започни от 🟩 01-00. Intro to Node.js & libuv Architecture](01-00-Intro-To-NodeJS-And-Libuv-Architecture.md)

---

# 🟩 Node.js & Express Architecture (ES2025+ / Node 22+ LTS)

Дълбочинен бекенд инженерен модул, посветен на вътрешната архитектура на **Node.js** (**V8 + `libuv` Event Loop & Thread Pool**), асинхронния **Non-blocking I/O** модел, **Streams & Buffers**, изграждането на уеб сървъри и RESTful API с **Express.js**, работа с **PostgreSQL (Prisma ORM)** и **MongoDB (Mongoose ODM)**, **Sessions, Cookies & JWT Authentication**, **Security & Validation** и **Real-Time WebSockets**.

[▶️ Започни от 01-00. Intro to Node.js & libuv Architecture](01-00-Intro-To-NodeJS-And-Libuv-Architecture.md)

---

## 📚 Съдържание на модула (Лекции & Синтаксис)

### 00. Архитектурен увод в Node.js & `libuv`
* [01-00. Intro to Node.js & `libuv` Architecture](01-00-Intro-To-NodeJS-And-Libuv-Architecture.md) — Архитектура на Node.js (V8 + `libuv` Event Loop & Thread Pool), Non-blocking I/O, CommonJS срещу ES Modules и вграденият `node:http` сървър.

### 01. Streams, Buffers, File System & Events
* [01-01-00. Streams, Buffers, FS & Events (Теория)](01-01-00-Streams-Buffers-FS-And-Events.md) — Observer шаблонът с `EventEmitter`, двоични данни с `Buffer`, четирите вида Streams (`Readable`, `Writable`, `Duplex`, `Transform`), Backpressure и `node:fs/promises`.
* [01-01-01. Streams, Buffers & FS — Syntax](01-01-01-Syntax-Streams-Buffers-FS-And-Events.md) — Практически примери с `createReadStream`, `pipeline()`, `EventEmitter`, `path` и `crypto` модулите.

### 02. Express.js Architecture, Routing & Middleware
* [01-02-00. Express.js, Routing & Middleware (Теория)](01-02-00-ExpressJS-Routing-And-Middleware.md) — Request/Response жизнен цикъл, верига от Middlewares (`next()`), модулен `express.Router()`, статични ресурси и SSR с Handlebars.
* [01-02-01. Express.js & Middleware — Syntax](01-02-01-Syntax-ExpressJS-Routing-And-Middleware.md) — Конфигурация на Express сървър, динамични маршрути (`req.params`, `req.query`), custom middlewares и Handlebars темплейти.

### 03. Relational Databases & Prisma ORM (PostgreSQL)
* [01-03-00. Relational Databases & Prisma ORM (Теория)](01-03-00-Relational-Databases-And-Prisma-ORM.md) — Интеграция на Node.js с PostgreSQL, Data Modeling, релации (`1:1`, `1:N`, `N:M`), миграции и типово-безопасни заявки с **Prisma ORM**.
* [01-03-01. Prisma ORM & PostgreSQL — Syntax](01-03-01-Syntax-Relational-Databases-And-Prisma-ORM.md) — `schema.prisma`, `PrismaClient`, CRUD операции, `include`/`select`, транзакции и релационни филтри.

### 04. NoSQL Databases & Mongoose ODM (MongoDB)
* [01-04-00. NoSQL Databases & Mongoose ODM (Теория)](01-04-00-NoSQL-Databases-And-Mongoose-ODM.md) — Документно-ориентирани бази данни (BSON), Embedded документи срещу References, схеми и модели в **Mongoose** и lifecycle hooks (`pre`/`post`).
* [01-04-01. Mongoose ODM & MongoDB — Syntax](01-04-01-Syntax-NoSQL-Databases-And-Mongoose-ODM.md) — Дефиниране на `Schema`, вградени валидатори, `populate()`, `.lean()` оптимизации и Aggregation заявки.

### 05. Sessions, Cookies & JWT Authentication
* [01-05-00. Sessions, Cookies & JWT Authentication (Теория)](01-05-00-Sessions-Cookies-And-JWT-Authentication.md) — Хеширане и солене на пароли (`bcrypt`), Stateful Sessions срещу Stateless **JWT**, `httpOnly`/`SameSite` бисквитки и RBAC Authorization Guards.
* [01-05-01. Auth, `bcrypt` & JWT — Syntax](01-05-01-Syntax-Sessions-Cookies-And-JWT-Authentication.md) — Пълен поток за регистрация/вход, подписване и верификация на JWT, `cookie-parser` и защитни middlewares.

### 06. Data Validation, Security & Global Error Handling
* [01-06-00. Validation, Security & Error Handling (Теория)](01-06-00-Validation-Security-And-Error-Handling.md) — Защита на входния периметър, централизиран Error-Handling Middleware (`(err, req, res, next)`), CORS политика, Helmet и защита от XSS / Injection атаки.
* [01-06-01. Zod Validation, Security & Errors — Syntax](01-06-01-Syntax-Validation-Security-And-Error-Handling.md) — Схеми за валидация с `Zod` / `express-validator`, custom `AppError` класове, `helmet` и `express-rate-limit`.

### 07. RESTful API Design & Layered Architecture
* [01-07-00. RESTful API Design & Layered Architecture (Теория)](01-07-00-RESTful-API-Design-And-Layered-Architecture.md) — REST принципи и именуване на ресурси, HTTP статус кодове, разделяне на слоевете (**Routes → Controllers → Services → Data Layer**), Pagination и OpenAPI/Swagger.
* [01-07-01. REST API & Layered Architecture — Syntax](01-07-01-Syntax-RESTful-API-Design-And-Layered-Architecture.md) — Шаблонна структура на Production REST API с Controller/Service архитектура, сортиране, странициране и Swagger документация.

### 08. Real-Time Communication, Background Jobs & Deployment
* [01-08-00. Real-Time WebSockets & Deployment (Теория)](01-08-00-Real-Time-WebSockets-And-Deployment.md) — HTTP Polling срещу **WebSockets (`Socket.io`)**, Rooms & Namespaces, управление на конфигурации (`.env`), Docker контейнеризация и Process Managers (PM2).
* [01-08-01. Socket.io & Production Setup — Syntax](01-08-01-Syntax-Real-Time-WebSockets-And-Deployment.md) — Конфигурация на Socket.io сървър и клиент, валидация на `process.env`, многостъпков `Dockerfile` и Graceful Shutdown.

---

## 🛠️ Инженерни Справочници (96 – 99)

* [01-96. Performance & Scaling](01-96-Performance-And-Scaling.md) — Избягване на Event Loop Blocking, `node:cluster` и `worker_threads`, Stream компресия, Database Connection Pooling и Redis кеширане.
* [01-97. Category Cheat Sheet](01-97-Category-Cheat-Sheet.md) — Бърз справочник: Node.js Core модули, Express `req`/`res` методи, Prisma срещу Mongoose заявки и HTTP статус кодове.
* [01-98. Common Errors, Edge Cases & Fixes](01-98-Common-Errors-Edge-Cases-And-Fixes.md) — `ERR_HTTP_HEADERS_SENT`, необработени Promise rejections в Express 4, CORS грешки, Memory Leaks при Streams и `.env` капани.
* [01-99. Interview Q&A, Скрити Капани & Debugging Techniques](01-99-Interview-QA-Traps-And-Debugging.md) — Топ Node.js интервю въпроси (фази на `libuv` Event Loop, `process.nextTick` vs `setImmediate`, JWT vs Sessions) и профилиране с `--inspect`.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [▶️ Започни от 🟩 01-00. Intro to Node.js & libuv Architecture](01-00-Intro-To-NodeJS-And-Libuv-Architecture.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
