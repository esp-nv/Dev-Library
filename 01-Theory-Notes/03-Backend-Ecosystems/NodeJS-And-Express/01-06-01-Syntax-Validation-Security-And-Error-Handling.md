[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-06-00. Validation, Security & Error Handling](01-06-00-Validation-Security-And-Error-Handling.md) | [➡️ Следваща: 01-07-00. RESTful API Design & Layered Architecture](01-07-00-RESTful-API-Design-And-Layered-Architecture.md)

---

# 🟩 01-06-01. Zod Validation, Security & Errors — Syntax

> **Резюме:** Практически шаблони за изграждане на универсален **Zod Validation Middleware**, собствен клас за оперативни грешки **`AppError`**, централизиран **Global Error Handler** (разпознаващ грешки от Zod, Mongoose, Prisma и JWT) и конфигурация за сигурност с **`helmet`**, **`cors`** и **`express-rate-limit`**.

---

## 1. Custom `AppError` Клас (`src/utils/AppError.js`)

```javascript
export class AppError extends Error {
  constructor(message, statusCode = 500, details = null) {
    super(message);
    this.statusCode = statusCode;
    this.isOperational = true; // Маркира грешката като предвидима оперативна грешка
    this.details = details;
    Error.captureStackTrace(this, this.constructor);
  }
}
```

---

## 2. Универсален Zod Validation Middleware (`src/middlewares/validate.middleware.js`)

```javascript
import { z } from 'zod';
import { AppError } from '../utils/AppError.js';

// Валидира едновременно body, params и query спрямо подадена Zod схема
export function validate(schema) {
  return (req, res, next) => {
    const result = schema.safeParse({
      body: req.body,
      params: req.params,
      query: req.query,
    });

    if (!result.success) {
      const formattedErrors = result.error.issues.map((issue) => ({
        field: issue.path.join('.'),
        message: issue.message,
      }));
      return next(new AppError('Невалидни входни данни', 400, formattedErrors));
    }

    // Заменяме входните данни със санитизираните и типизирани стойности от Zod
    req.body = result.data.body ?? req.body;
    req.params = result.data.params ?? req.params;
    req.query = result.data.query ?? req.query;
    next();
  };
}
```

### Примерна Zod Схема (`src/schemas/auth.schema.js`):
```javascript
import { z } from 'zod';

export const registerSchema = z.object({
  body: z.object({
    email: z.string().trim().toLowerCase().email('Невалиден имейл адрес'),
    password: z
      .string()
      .min(8, 'Паролата трябва да е минимум 8 символа')
      .max(72, 'Паролата не може да надвишава 72 символа'),
    name: z.string().trim().min(2).max(50),
  }),
});
```

---

## 3. Централизиран Global Error Handler (`src/middlewares/error.middleware.js`)

```javascript
export function globalErrorHandler(err, req, res, next) {
  let statusCode = err.statusCode || 500;
  let message = err.message || 'Вътрешна грешка на сървъра';
  let details = err.details || null;

  // 1. Обработка на Mongoose Duplicate Key Error (код 11000)
  if (err.code === 11000) {
    statusCode = 409;
    const duplicateField = Object.keys(err.keyValue || {})[0];
    message = `Стойността за поле '${duplicateField}' вече съществува`;
  }

  // 2. Обработка на Mongoose CastError (невалиден ObjectId)
  if (err.name === 'CastError') {
    statusCode = 400;
    message = `Невалиден идентификатор: ${err.value}`;
  }

  // 3. Обработка на Prisma Unique Constraint (P2002) и Record Not Found (P2025)
  if (err.code === 'P2002') {
    statusCode = 409;
    message = 'Запис с тези уникални данни вече съществува';
  }
  if (err.code === 'P2025') {
    statusCode = 404;
    message = 'Търсеният ресурс не беше намерен';
  }

  // Логване на сървърни/програмни грешки
  if (statusCode >= 500) {
    console.error('[CRITICAL ERROR]:', err);
  }

  const isProd = process.env.NODE_ENV === 'production';

  res.status(statusCode).json({
    status: statusCode >= 500 ? 'error' : 'fail',
    message: isProd && !err.isOperational && statusCode === 500
      ? 'Възникна неочаквана грешка на сървъра'
      : message,
    ...(details && { details }),
    ...(!isProd && { stack: err.stack }),
  });
}
```

---

## 4. Production Security Setup: `helmet`, `cors` и `rate-limit`

```javascript
import express from 'express';
import helmet from 'helmet';
import cors from 'cors';
import rateLimit from 'express-rate-limit';

const app = express();

// 1. Защитни HTTP хедъри
app.use(helmet());

// 2. Стриктна CORS политика с Allowlist
const allowedOrigins = ['http://localhost:5173', 'https://example.com'];
app.use(
  cors({
    origin: (origin, callback) => {
      // Разрешава заявки без origin (напр. mobile apps / server-to-server) или от разрешените домейни
      if (!origin || allowedOrigins.includes(origin)) {
        return callback(null, true);
      }
      callback(new Error('Not allowed by CORS'));
    },
    credentials: true, // Позволява изпращане на httpOnly Cookies
  })
);

// 3. Ограничаване на заявките (Rate Limiting) за защита от Brute-Force
const authLimiter = rateLimit({
  windowMs: 15 * 60 * 1000, // 15 минути
  max: 10, // Максимум 10 опита от един IP адрес
  standardHeaders: true,
  legacyHeaders: false,
  message: { error: 'Твърде много опити. Опитайте отново след 15 минути.' },
});

app.use('/api/auth/login', authLimiter);
```

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-06-00. Validation, Security & Error Handling](01-06-00-Validation-Security-And-Error-Handling.md) | [➡️ Следваща: 01-07-00. RESTful API Design & Layered Architecture](01-07-00-RESTful-API-Design-And-Layered-Architecture.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
