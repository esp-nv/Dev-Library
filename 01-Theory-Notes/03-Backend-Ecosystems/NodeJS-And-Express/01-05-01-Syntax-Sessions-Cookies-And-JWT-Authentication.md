[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-05-00. Sessions, Cookies & JWT Authentication](01-05-00-Sessions-Cookies-And-JWT-Authentication.md) | [➡️ Следваща: 01-06-00. Validation, Security & Error Handling](01-06-00-Validation-Security-And-Error-Handling.md)

---

# 🟩 01-05-01. Auth, `bcrypt` & JWT — Syntax

> **Резюме:** Готови производствени рецепти за хеширане и проверка на пароли с **`bcrypt`**, генериране и верифициране на **JWT (`jsonwebtoken`)**, изпращане чрез защитени **`httpOnly` Cookies** и изграждане на **Authentication** и **Role-Based Authorization** Middlewares в Express.

---

## 1. Хеширане и Проверка на Пароли (`bcrypt`)

```javascript
import bcrypt from 'bcrypt';

const SALT_ROUNDS = 12;

// 1. При регистрация или смяна на парола
export async function hashPassword(plainPassword) {
  return await bcrypt.hash(plainPassword, SALT_ROUNDS);
}

// 2. При вход (Login) — сравнява суровата парола с хеша от базата
export async function verifyPassword(plainPassword, hashedPassword) {
  return await bcrypt.compare(plainPassword, hashedPassword);
}
```

---

## 2. JWT Помощни Функции (`src/utils/jwt.js`)

```javascript
import jwt from 'jsonwebtoken';

const JWT_SECRET = process.env.JWT_SECRET; // Минимум 32 случайни символа в .env
const JWT_EXPIRES_IN = '1d';

// Подписване на нов токен
export function signToken(payload) {
  return jwt.sign(payload, JWT_SECRET, {
    expiresIn: JWT_EXPIRES_IN,
    algorithm: 'HS256',
  });
}

// Верификация на токен (хвърля JsonWebTokenError или TokenExpiredError при невалидност)
export function verifyToken(token) {
  return jwt.verify(token, JWT_SECRET);
}
```

---

## 3. Login, Register & Logout с `httpOnly` Cookie (`src/controllers/auth.controller.js`)

Изисква пакет `cookie-parser`, регистриран в приложението (`app.use(cookieParser())`).

```javascript
import User from '../models/User.js';
import { verifyPassword } from '../utils/password.js';
import { signToken } from '../utils/jwt.js';

const COOKIE_OPTIONS = {
  httpOnly: true, // Недостъпно за document.cookie (защита от XSS)
  secure: process.env.NODE_ENV === 'production', // Само по HTTPS в Production
  sameSite: 'lax', // Защита от CSRF
  maxAge: 24 * 60 * 60 * 1000, // 1 ден в милисекунди
};

export async function login(req, res) {
  const { email, password } = req.body;

  // 1. Намиране на потребителя (изрично включваме password полето)
  const user = await User.findOne({ email }).select('+password');

  // Винаги връщаме общо съобщение (предотвратява User Enumeration атаки)
  if (!user || !(await verifyPassword(password, user.password))) {
    return res.status(401).json({ error: 'Невалиден имейл или парола' });
  }

  // 2. Генериране на JWT с минимален payload
  const token = signToken({ sub: user._id.toString(), role: user.role });

  // 3. Запис в httpOnly бисквитка
  res.cookie('auth_token', token, COOKIE_OPTIONS);

  res.json({
    user: { id: user._id, email: user.email, role: user.role },
  });
}

export function logout(req, res) {
  res.clearCookie('auth_token', {
    httpOnly: true,
    secure: process.env.NODE_ENV === 'production',
    sameSite: 'lax',
  });
  res.json({ message: 'Успешен изход от системата' });
}
```

---

## 4. Authentication & Authorization Guards (`src/middlewares/auth.middleware.js`)

```javascript
import { verifyToken } from '../utils/jwt.js';

// 1. Проверява дали потребителят е влязъл в системата (Authentication)
export function isAuth(req, res, next) {
  // Поддържа едновременно httpOnly Cookie и стандартния Bearer Authorization header
  const bearerHeader = req.headers.authorization;
  const bearerToken = bearerHeader?.startsWith('Bearer ') ? bearerHeader.split(' ')[1] : null;
  const token = req.cookies?.auth_token || bearerToken;

  if (!token) {
    return res.status(401).json({ error: 'Необходима е автентикация' });
  }

  try {
    const decoded = verifyToken(token);
    req.user = { id: decoded.sub, role: decoded.role };
    next();
  } catch (err) {
    return res.status(401).json({ error: 'Невалиден или изтекъл токен' });
  }
}

// 2. Проверява ролята на потребителя (Role-Based Authorization Factory)
export function hasRole(...allowedRoles) {
  return (req, res, next) => {
    if (!req.user || !allowedRoles.includes(req.user.role)) {
      return res.status(403).json({ error: 'Нямате права за достъп до този ресурс' });
    }
    next();
  };
}
```

### Приложение в Express Router:
```javascript
import { Router } from 'express';
import { isAuth, hasRole } from '../middlewares/auth.middleware.js';

const router = Router();

// Достъпно за всеки автентикиран потребител
router.get('/profile', isAuth, (req, res) => {
  res.json({ currentUser: req.user });
});

// Достъпно само за потребители с роля 'admin'
router.delete('/users/:id', isAuth, hasRole('admin'), (req, res) => {
  res.json({ deletedUserId: req.params.id });
});
```

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-05-00. Sessions, Cookies & JWT Authentication](01-05-00-Sessions-Cookies-And-JWT-Authentication.md) | [➡️ Следваща: 01-06-00. Validation, Security & Error Handling](01-06-00-Validation-Security-And-Error-Handling.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
