[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-97. Category Cheat Sheet](01-97-Category-Cheat-Sheet.md) | [➡️ Следваща: 01-99. Interview Q&A, Скрити Капани & Debugging Techniques](01-99-Interview-QA-Traps-And-Debugging.md)

---

# 🟩 01-98. Common Errors, Edge Cases & Fixes

> **Резюме:** Каталог на най-честите системни грешки, тихи бъгове и крайни случаи в **Node.js**, **Express.js**, **Mongoose** и **Prisma** — причини за възникване и точни инженерни решения.

---

## 1. `Error [ERR_HTTP_HEADERS_SENT]: Cannot set headers after they are sent to the client`

* **Причина:** Извикали сте `res.json()`, `res.send()` или `res.redirect()` **повече от веднъж** в един и същ цикъл на заявката (най-често заради липсващ `return` пред `res.status(400).json(...)` или извикване на `next()` след вече изпратен отговор).
* **Решение:** Винаги слагайте `return` при предсрочно връщане на отговор:
  ```javascript
  // ❌ Грешно: кодът продължава надолу след res.status(400)
  if (!user) {
    res.status(404).json({ error: 'Not found' });
  }
  res.json(user); // Хвърля ERR_HTTP_HEADERS_SENT!

  // ✅ Правилно
  if (!user) {
    return res.status(404).json({ error: 'Not found' });
  }
  return res.json(user);
  ```

---

## 2. Необработени Promise Rejections в Express 4 (`UnhandledPromiseRejection`)

* **Причина:** В Express 4, ако вътре в `async (req, res, next)` възникне грешка (напр. отхвърлен Promise от базата данни) без `try/catch`, Express не я прехваща и процесът се срива.
* **Решение:** Обновете до **Express 5** (който ги хваща вградено) или обвийте handlers в helper функция `asyncHandler`:
  ```javascript
  const asyncHandler = (fn) => (req, res, next) => Promise.resolve(fn(req, res, next)).catch(next);
  router.get('/users', asyncHandler(userController.getAll));
  ```

---

## 3. Забравен `express.json()` или Грешен Ред на Middlewares

* **Симптом:** `req.body` е `undefined` при `POST` заявки с JSON тяло.
* **Причина:** Липсва `app.use(express.json())`, регистриран е **след** маршрутите (`app.use('/api', router)`), или клиентът не е изпратил хедър `Content-Type: application/json`.
* **Решение:** Регистрирайте `app.use(express.json())` в самото начало на `app.js`, преди всички рутери.

---

## 4. `Mongoose: CastError: Cast to ObjectId failed`

* **Причина:** Подаден е невалиден низ като ID в URL параметър (напр. `GET /api/products/123` вместо 24-символен хексадецимален MongoDB `ObjectId`).
* **Решение:** Валидирайте `req.params.id` чрез Zod (`z.string().regex(/^[0-9a-fA-F]{24}$/)`) или `mongoose.isValidObjectId(id)` преди заявката към базата, за да върнете чисто `400 Bad Request` вместо `500`.

---

## 5. `Mongoose: findByIdAndUpdate` Пропуска Валидаторите и Връща Стария Документ

* **Причина:** По подразбиране `findByIdAndUpdate(id, data)` връща документа **преди** промяната и **не изпълнява** валидаторите на схемата.
* **Решение:** Винаги подавайте опциите `{ new: true, runValidators: true }`:
  ```javascript
  const updated = await Product.findByIdAndUpdate(id, data, {
    new: true,           // Връща обновения документ
    runValidators: true, // Изпълнява min, max, enum, required валидациите
  });
  ```

---

## 6. CORS Грешка при Използване на Cookies (`Access-Control-Allow-Origin`)

* **Симптом:** Браузърът блокира заявката с грешка: *"The value of the 'Access-Control-Allow-Origin' header in the response must not be the wildcard '*' when the request's credentials mode is 'include'."*
* **Причина:** Когато фронтендът изпраща `httpOnly` бисквитки (`credentials: 'include'`), браузърът изрично забранява `origin: '*'`.
* **Решение:** Посочете точния домейн в `cors({ origin: 'http://localhost:5173', credentials: true })`.

---

## 7. Срив на Node.js Процес при Нехванато `'error'` Събитие в Stream / EventEmitter

* **Причина:** При `fs.createReadStream('missing-file.txt').pipe(res)`, ако файлът липсва, `ReadStream` излъчва `'error'`. Методът `.pipe()` **не препраща грешките** между потоците и сървърът крашва.
* **Решение:** Винаги използвайте `await pipeline(source, destination)` от `node:stream/promises` в `try/catch` блок.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-97. Category Cheat Sheet](01-97-Category-Cheat-Sheet.md) | [➡️ Следваща: 01-99. Interview Q&A, Скрити Капани & Debugging Techniques](01-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
