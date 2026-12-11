[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-08-00. Real-Time WebSockets & Deployment](01-08-00-Real-Time-WebSockets-And-Deployment.md) | [➡️ Следваща: 01-96. Performance & Scaling](01-96-Performance-And-Scaling.md)

---

# 🟩 01-08-01. Socket.io & Production Setup — Syntax

> **Резюме:** Готови производствени шаблони за интегриране на **`Socket.io`** към Express HTTP сървър (с JWT автентикация и Rooms), Fail-Fast валидация на `process.env` със Zod, оптимизиран **Production `Dockerfile`** и имплементация на **Graceful Shutdown**.

---

## 1. Интеграция на `Socket.io` с Express и JWT Auth

```javascript
import http from 'node:http';
import { Server } from 'socket.io';
import app from './app.js';
import { verifyToken } from './utils/jwt.js';

// Обвиваме Express в стандартен node:http сървър
const httpServer = http.createServer(app);

const io = new Server(httpServer, {
  cors: {
    origin: ['http://localhost:5173'],
    credentials: true,
  },
});

// Socket.io Authentication Middleware (изпълнява се при установяване на връзката)
io.use((socket, next) => {
  const token = socket.handshake.auth?.token;
  if (!token) {
    return next(new Error('Authentication required'));
  }

  try {
    const decoded = verifyToken(token);
    socket.user = { id: decoded.sub, role: decoded.role };
    next();
  } catch {
    next(new Error('Invalid token'));
  }
});

io.on('connection', (socket) => {
  console.log(`User connected: ${socket.user.id} (Socket: ${socket.id})`);

  // Присъединяване към лична стая на потребителя за директни известия
  socket.join(`user:${socket.user.id}`);

  // Слушане за присъединяване към чат стая
  socket.on('room:join', (roomId) => {
    socket.join(roomId);
    socket.to(roomId).emit('room:notice', `Потребител ${socket.user.id} влезе в стаята`);
  });

  // Изпращане на съобщение до всички в стаята (включително подателя)
  socket.on('message:send', ({ roomId, text }) => {
    io.to(roomId).emit('message:new', {
      senderId: socket.user.id,
      text,
      timestamp: new Date().toISOString(),
    });
  });

  socket.on('disconnect', (reason) => {
    console.log(`User disconnected (${reason}): ${socket.user.id}`);
  });
});
```

---

## 2. Fail-Fast Валидация на Конфигурацията (`src/config/env.js`)

```javascript
import { z } from 'zod';

const envSchema = z.object({
  NODE_ENV: z.enum(['development', 'production', 'test']).default('development'),
  PORT: z.coerce.number().int().positive().default(3000),
  DATABASE_URL: z.string().min(1, 'DATABASE_URL е задължителен'),
  JWT_SECRET: z.string().min(32, 'JWT_SECRET трябва да е поне 32 символа'),
});

const parsed = envSchema.safeParse(process.env);

if (!parsed.success) {
  console.error('❌ Невалидна конфигурация в .env:', parsed.error.format());
  process.exit(1); // Спира процеса незабавно при старт
}

export const env = parsed.data;
```

---

## 3. Graceful Shutdown (`src/server.js`)

```javascript
import http from 'node:http';
import mongoose from 'mongoose';
import app from './app.js';
import { env } from './config/env.js';

await mongoose.connect(env.DATABASE_URL);

const server = http.createServer(app);
server.listen(env.PORT, () => {
  console.log(`🚀 Server listening on port ${env.PORT} [${env.NODE_ENV}]`);
});

async function gracefulShutdown(signal) {
  console.log(`\nПолучен сигнал ${signal}. Започва плавно спиране...`);

  // Защитен таймаут: ако не спре до 10 сек, прекратяваме принудително
  const forceExitTimer = setTimeout(() => {
    console.error('Принудително спиране поради изтекъл таймаут.');
    process.exit(1);
  }, 10_000);
  forceExitTimer.unref();

  // 1. Спираме приемането на нови HTTP заявки и чакаме активните да приключат
  server.close(async () => {
    console.log('HTTP сървърът е затворен.');
    // 2. Затваряме връзката към базата данни
    await mongoose.disconnect();
    console.log('Връзката с базата данни е затворена.');
    process.exit(0);
  });
}

process.on('SIGTERM', () => gracefulShutdown('SIGTERM'));
process.on('SIGINT', () => gracefulShutdown('SIGINT'));
```

---

## 4. Production `Dockerfile` (Node 22 Alpine)

```dockerfile
# Използваме официален лек Alpine образ с фиксирана LTS версия
FROM node:22-alpine

# Задаваме работна директория в контейнера
WORKDIR /app

# Задаваме production среда
ENV NODE_ENV=production

# 1. Копираме само dependency файловете за оптимален Docker layer cache
COPY package.json package-lock.json ./

# 2. Инсталираме само production пакетите
RUN npm ci --omit=dev && npm cache clean --force

# 3. Копираме изходния код с правилни права за потребителя 'node'
COPY --chown=node:node src ./src

# Превключваме към непривилегирован потребител (сигурност)
USER node

EXPOSE 3000

# Стартираме директно с node (без npm wrapper, за да прихващаме коректно SIGTERM)
CMD ["node", "src/server.js"]
```

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-08-00. Real-Time WebSockets & Deployment](01-08-00-Real-Time-WebSockets-And-Deployment.md) | [➡️ Следваща: 01-96. Performance & Scaling](01-96-Performance-And-Scaling.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
