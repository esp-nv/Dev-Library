[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-02-00. Express.js, Routing & Middleware](01-02-00-ExpressJS-Routing-And-Middleware.md) | [➡️ Следваща: 01-03-00. Relational Databases & Prisma ORM](01-03-00-Relational-Databases-And-Prisma-ORM.md)

---

# 🟩 01-02-01. Express.js & Middleware — Syntax

> **Резюме:** Готови шаблони и синтаксис за конфигуриране на **Express.js** сървър, създаване на модулни маршрути с **`express.Router()`**, писане на персонализирани Middlewares, обработка на `params`/`query`/`body`, настройка на **Handlebars** за SSR и централизиран Error Handler.

---

## 1. Базова Конфигурация на Express Сървър (`src/app.js`)

```javascript
import express from 'express';
import path from 'node:path';
import productsRouter from './routes/products.routes.js';

const app = express();

// 1. Вградени Middlewares за парсване на тялото на заявката ( с лимит за сигурност)
app.use(express.json({ limit: '100kb' }));
app.use(express.urlencoded({ extended: true }));

// 2. Обслужване на статични файлове от папка public/
app.use('/static', express.static(path.join(import.meta.dirname, 'public')));

// 3. Custom Application-Level Logger Middleware
app.use((req, res, next) => {
  const start = performance.now();
  res.on('finish', () => {
    const duration = (performance.now() - start).toFixed(2);
    console.log(`${req.method} ${req.originalUrl} -> ${res.statusCode} (${duration}ms)`);
  });
  next();
});

// 4. Монтиране на модулни рутери
app.use('/api/products', productsRouter);

// 5. Fallback 404 Handler за несъществуващи маршрути
app.use((req, res) => {
  res.status(404).json({ error: `Route ${req.method} ${req.originalUrl} not found` });
});

// 6. Централизиран Error-Handling Middleware (задължително 4 параметъра!)
app.use((err, req, res, next) => {
  const status = err.statusCode || 500;
  res.status(status).json({
    error: err.message || 'Internal Server Error',
  });
});

export default app;
```

---

## 2. Модулен `express.Router()` и `params` / `query` / `body`

```javascript
// src/routes/products.routes.js
import { Router } from 'express';

const router = Router();

// Middleware, специфичен само за този рутер
router.use((req, res, next) => {
  req.requestTimestamp = Date.now();
  next();
});

// GET /api/products?category=laptops&limit=10
router.get('/', async (req, res) => {
  const { category, limit = 20 } = req.query;
  res.json({
    filters: { category: category || 'all', limit: Number(limit) },
    items: [],
  });
});

// GET /api/products/:id
router.get('/:id', async (req, res) => {
  const { id } = req.params;
  res.json({ id, name: 'Mechanical Keyboard' });
});

// POST /api/products
router.post('/', async (req, res) => {
  const { title, price } = req.body;

  if (!title || typeof price !== 'number') {
    return res.status(400).json({ error: 'Invalid title or price' });
  }

  // Статус 201 Created при успешно създаване на ресурс
  res.status(201).json({ id: crypto.randomUUID(), title, price });
});

// Верижно дефиниране на методи за един и същ път (router.route)
router
  .route('/:id/reviews')
  .get((req, res) => res.json({ productId: req.params.id, reviews: [] }))
  .post((req, res) => res.status(201).json({ message: 'Review added' }));

export default router;
```

---

## 3. Конфигуриране на Handlebars (`express-handlebars`) за SSR

```javascript
import express from 'express';
import { engine } from 'express-handlebars';
import path from 'node:path';

const app = express();

// Настройка на .hbs разширение и директории
app.engine('hbs', engine({ extname: '.hbs', defaultLayout: 'main' }));
app.set('view engine', 'hbs');
app.set('views', path.join(import.meta.dirname, 'views'));

app.get('/catalog', (req, res) => {
  const products = [
    { id: 1, title: 'Monitor 27"', price: 450, inStock: true },
    { id: 2, title: 'USB-C Hub', price: 65, inStock: false },
  ];

  // Рендерира views/catalog.hbs вътре в views/layouts/main.hbs
  res.render('catalog', {
    pageTitle: 'Каталог продукти',
    products,
    hasProducts: products.length > 0,
  });
});
```

### Примерен шаблон (`views/catalog.hbs`):
```handlebars
<h1>{{pageTitle}}</h1>

{{#if hasProducts}}
  <ul class="product-list">
    {{#each products}}
      <li>
        <strong>{{title}}</strong> — {{price}} лв.
        {{#unless inStock}}<span class="badge">Изчерпан</span>{{/unless}}
      </li>
    {{/each}}
  </ul>
{{else}}
  <p>Няма налични продукти.</p>
{{/if}}
```

---

## 4. Основни Методи на Обекта `res` (Cheat Sheet)

| Метод | Описание | Пример |
| :--- | :--- | :--- |
| `res.status(code)` | Задава HTTP статус код (връща `res` за chaining) | `res.status(201).json(data)` |
| `res.json(obj)` | Сериализира обект до JSON и задава `Content-Type: application/json` | `res.json({ ok: true })` |
| `res.send(body)` | Изпраща низ, Buffer или HTML с автоматичен `Content-Type` | `res.send('<h1>Hello</h1>')` |
| `res.sendStatus(code)` | Задава статус кода и изпраща текстовото му описание | `res.sendStatus(204)` (No Content) |
| `res.redirect([status], url)` | Пренасочва клиента (по подразбиране статус `302`) | `res.redirect(301, '/new-url')` |
| `res.set(header, val)` | Задава произволен HTTP хедър на отговора | `res.set('Cache-Control', 'no-store')` |
| `res.download(path)` | Изпраща файл като прикачен ресурс (`Content-Disposition`) | `res.download('./reports/q1.pdf')` |

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-02-00. Express.js, Routing & Middleware](01-02-00-ExpressJS-Routing-And-Middleware.md) | [➡️ Следваща: 01-03-00. Relational Databases & Prisma ORM](01-03-00-Relational-Databases-And-Prisma-ORM.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
