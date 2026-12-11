[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-07-00. RESTful API Design & Layered Architecture](01-07-00-RESTful-API-Design-And-Layered-Architecture.md) | [➡️ Следваща: 01-08-00. Real-Time WebSockets & Deployment](01-08-00-Real-Time-WebSockets-And-Deployment.md)

---

# 🟩 01-07-01. REST API & Layered Architecture — Syntax

> **Резюме:** Пълен практически шаблон за разделяне на Express приложение на слоеве (**Route → Controller → Service**), имплементация на **Offset Pagination**, динамично филтриране и сортиране, и интегриране на интерактивна **Swagger UI** документация.

---

## 1. Препоръчителна Файлова Структура на Проекта

```text
src/
├── config/          # База данни, env променливи, Swagger конфигурация
├── controllers/     # Обработка на HTTP req/res
├── middlewares/     # Auth, Zod validate, Global Error Handler
├── models/          # Mongoose схеми или Prisma репозитории
├── routes/          # Express рутери (/api/v1/...)
├── schemas/         # Zod валидационни схеми
├── services/        # Чиста бизнес логика (без req/res)
├── utils/           # AppError, JWT, помощни функции
├── app.js           # Express конфигурация
└── server.js        # Стартиране на сървъра и връзка с базата
```

---

## 2. Service Layer (`src/services/product.service.js`)

Чиста бизнес логика — приема обикновени аргументи и хвърля `AppError`, без да познава Express:

```javascript
import Product from '../models/Product.js';
import { AppError } from '../utils/AppError.js';

export async function getAllProducts({ page = 1, limit = 10, category, sort = '-createdAt' }) {
  const filter = {};
  if (category) {
    filter.category = category;
  }

  const skip = (page - 1) * limit;

  // Изпълняваме заявката за данните и броенето паралелно с Promise.all
  const [items, totalItems] = await Promise.all([
    Product.find(filter).sort(sort).skip(skip).limit(limit).lean(),
    Product.countDocuments(filter),
  ]);

  return {
    items,
    pagination: {
      page,
      limit,
      totalItems,
      totalPages: Math.ceil(totalItems / limit),
      hasNextPage: page * limit < totalItems,
    },
  };
}

export async function getProductById(id) {
  const product = await Product.findById(id).lean();
  if (!product) {
    throw new AppError('Продуктът не е намерен', 404);
  }
  return product;
}

export async function createProduct(data, ownerId) {
  return await Product.create({ ...data, owner: ownerId });
}

export async function deleteProduct(id, userId, userRole) {
  const product = await Product.findById(id);
  if (!product) {
    throw new AppError('Продуктът не е намерен', 404);
  }

  // Проверка за собственост (Ownership) или администраторска роля
  if (product.owner.toString() !== userId && userRole !== 'admin') {
    throw new AppError('Нямате права да изтриете този продукт', 403);
  }

  await product.deleteOne();
}
```

---

## 3. Controller Layer (`src/controllers/product.controller.js`)

Тънък слой, който свързва HTTP протокола със Service слоя:

```javascript
import * as productService from '../services/product.service.js';

export async function listProducts(req, res) {
  const page = Math.max(1, Number(req.query.page) || 1);
  const limit = Math.min(100, Math.max(1, Number(req.query.limit) || 10));
  const { category, sort } = req.query;

  const result = await productService.getAllProducts({ page, limit, category, sort });
  res.status(200).json(result);
}

export async function getProduct(req, res) {
  const product = await productService.getProductById(req.params.id);
  res.status(200).json({ data: product });
}

export async function createProduct(req, res) {
  const created = await productService.createProduct(req.body, req.user.id);
  res.status(201).location(`/api/v1/products/${created._id}`).json({ data: created });
}

export async function removeProduct(req, res) {
  await productService.deleteProduct(req.params.id, req.user.id, req.user.role);
  res.sendStatus(204); // 204 No Content без тяло на отговора
}
```

---

## 4. Routing Layer (`src/routes/product.routes.js`)

```javascript
import { Router } from 'express';
import * as productController from '../controllers/product.controller.js';
import { isAuth } from '../middlewares/auth.middleware.js';
import { validate } from '../middlewares/validate.middleware.js';
import { createProductSchema } from '../schemas/product.schema.js';

const router = Router();

router
  .route('/')
  .get(productController.listProducts)
  .post(isAuth, validate(createProductSchema), productController.createProduct);

router
  .route('/:id')
  .get(productController.getProduct)
  .delete(isAuth, productController.removeProduct);

export default router;
```

---

## 5. Интегриране на Swagger UI (`swagger-ui-express`)

```javascript
import express from 'express';
import swaggerUi from 'swagger-ui-express';
import fs from 'node:fs';
import yaml from 'js-yaml';

const app = express();

// Зареждане на OpenAPI спецификация от YAML файл
const swaggerDocument = yaml.load(fs.readFileSync('./openapi.yaml', 'utf8'));

// Достъпно на http://localhost:3000/api-docs
app.use('/api-docs', swaggerUi.serve, swaggerUi.setup(swaggerDocument));
```

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-07-00. RESTful API Design & Layered Architecture](01-07-00-RESTful-API-Design-And-Layered-Architecture.md) | [➡️ Следваща: 01-08-00. Real-Time WebSockets & Deployment](01-08-00-Real-Time-WebSockets-And-Deployment.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
