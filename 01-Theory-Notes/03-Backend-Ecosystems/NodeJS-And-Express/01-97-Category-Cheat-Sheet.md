[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-96. Performance & Scaling](01-96-Performance-And-Scaling.md) | [➡️ Следваща: 01-98. Common Errors, Edge Cases & Fixes](01-98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 🟩 01-97. Category Cheat Sheet

> **Резюме:** Бърз инженерен справочник за най-използваните вградени модули на **Node.js 22+**, обектите `req`/`res` в **Express.js**, сравнителна таблица на операциите в **Prisma ORM** срещу **Mongoose ODM** и основните **HTTP статус кодове**.

---

## 1. Node.js Core Модули (`node:*`)

| Модул | Ключови методи и свойства | Предназначение |
| :--- | :--- | :--- |
| **`node:fs/promises`** | `readFile`, `writeFile`, `appendFile`, `rm`, `mkdir`, `readdir`, `stat` | Асинхронни файлови операции |
| **`node:path`** | `join()`, `resolve()`, `basename()`, `extname()`, `parse()` | Кросплатформено манипулиране на файлови пътища |
| **`node:stream/promises`** | `pipeline(src, ...transforms, dest)`, `finished(stream)` | Безопасно свързване на потоци с Backpressure |
| **`node:crypto`** | `randomUUID()`, `randomBytes(n)`, `createHash('sha256')`, `timingSafeEqual()` | Криптографски токени, хешове и сигурни сравнения |
| **`node:events`** | `on()`, `once()`, `off()`, `emit()`, `removeAllListeners()` | Събитийно-ориентирана архитектура (`EventEmitter`) |
| **`node:os`** | `cpus()`, `availableParallelism()`, `freemem()`, `totalmem()`, `platform()` | Системна информация и брой CPU нишки |

---

## 2. Express.js `req` и `res` Справочник

| Свойство / Метод | Описание | Пример |
| :--- | :--- | :--- |
| `req.params` | Динамични параметри от пътя (`/users/:id`) | `const { id } = req.params;` |
| `req.query` | Query string параметри (`?page=1&sort=asc`) | `const { page } = req.query;` |
| `req.body` | Парснато тяло на заявката (изисква `express.json()`) | `const { email } = req.body;` |
| `req.headers` | Входящи HTTP хедъри (винаги с малки букви) | `req.headers['authorization']` |
| `req.cookies` | Бисквитки (изисква `cookie-parser`) | `req.cookies.auth_token` |
| `req.ip` | IP адрес на клиента (задайте `app.set('trust proxy', 1)` зад Nginx) | `console.log(req.ip)` |
| `res.status(code).json(data)` | Изпраща JSON отговор с конкретен HTTP статус код | `res.status(201).json(item)` |
| `res.sendStatus(code)` | Изпраща празен отговор само със статус код | `res.sendStatus(204)` |
| `res.cookie(name, val, opts)` | Задава `Set-Cookie` хедър в отговора | `res.cookie('sid', id, { httpOnly: true })` |

---

## 3. Prisma ORM (PostgreSQL) срещу Mongoose ODM (MongoDB)

| Операция | Prisma ORM (PostgreSQL) | Mongoose ODM (MongoDB) |
| :--- | :--- | :--- |
| **Създаване** | `prisma.user.create({ data })` | `User.create(data)` |
| **Търсене по ID** | `prisma.user.findUnique({ where: { id } })` | `User.findById(id).lean()` |
| **Търсене на 1 запис** | `prisma.user.findFirst({ where: { email } })` | `User.findOne({ email }).lean()` |
| **Списък + Филтър** | `prisma.user.findMany({ where: { role: 'USER' } })` | `User.find({ role: 'user' }).lean()` |
| **Проекция (Полета)** | `select: { id: true, email: true }` | `.select('email role')` |
| **Зареждане на релация** | `include: { posts: true }` | `.populate('posts')` |
| **Сортиране & Лимит** | `orderBy: { createdAt: 'desc' }, skip: 0, take: 10` | `.sort({ createdAt: -1 }).skip(0).limit(10)` |
| **Обновяване** | `prisma.user.update({ where: { id }, data })` | `User.findByIdAndUpdate(id, data, { new: true })` |
| **Изтриване** | `prisma.user.delete({ where: { id } })` | `User.findByIdAndDelete(id)` |
| **Броене** | `prisma.user.count({ where })` | `User.countDocuments(where)` |

---

## 4. HTTP Статус Кодове за REST API

* **`200 OK`:** Успешна `GET`, `PUT` или `PATCH` заявка.
* **`201 Created`:** Успешно създаден нов ресурс при `POST` заявка.
* **`204 No Content`:** Успешно изпълнена операция без тяло в отговора (типично за `DELETE`).
* **`400 Bad Request`:** Невалиден синтаксис на заявката или неуспешна схема валидация (Zod).
* **`401 Unauthorized`:** Липсващ, невалиден или изтекъл токен (клиентът не е автентикиран).
* **`403 Forbidden`:** Клиентът е автентикиран, но няма роля или права за този ресурс.
* **`404 Not Found`:** Ресурсът с подаденото ID или маршрутът не съществува.
* **`409 Conflict`:** Конфликт със състоянието на ресурса (напр. имейлът вече е регистриран).
* **`422 Unprocessable Entity`:** Семантична/бизнес грешка в данните (напр. недостатъчна наличност).
* **`429 Too Many Requests`:** Превишен лимит на заявките (Rate Limiting).
* **`500 Internal Server Error`:** Неочаквана програмна грешка на сървъра.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-96. Performance & Scaling](01-96-Performance-And-Scaling.md) | [➡️ Следваща: 01-98. Common Errors, Edge Cases & Fixes](01-98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
