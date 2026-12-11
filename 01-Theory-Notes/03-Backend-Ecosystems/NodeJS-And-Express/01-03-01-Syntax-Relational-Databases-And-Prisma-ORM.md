[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-03-00. Relational Databases & Prisma ORM](01-03-00-Relational-Databases-And-Prisma-ORM.md) | [➡️ Следваща: 01-04-00. NoSQL Databases & Mongoose ODM](01-04-00-NoSQL-Databases-And-Mongoose-ODM.md)

---

# 🟩 01-03-01. Prisma ORM & PostgreSQL — Syntax

> **Резюме:** Практически синтаксис за работа с **Prisma ORM** и **PostgreSQL**: дефиниране на модели и релации в `schema.prisma`, основни CLI команди за миграции, конфигуриране на Singleton `PrismaClient`, CRUD операции, `select` срещу `include`, релационно филтриране и интерактивни транзакции.

---

## 1. Дефиниране на Схема (`prisma/schema.prisma`)

```prisma
generator client {
  provider = "prisma-client-js"
}

datasource db {
  provider = "postgresql"
  url      = env("DATABASE_URL") // postgresql://user:pass@localhost:5432/mydb?schema=public
}

enum Role {
  USER
  ADMIN
}

model User {
  id        Int      @id @default(autoincrement())
  email     String   @unique
  name      String?
  role      Role     @default(USER)
  posts     Post[]   // 1:N релация (виртуално поле в Prisma)
  createdAt DateTime @default(now())
  updatedAt DateTime @updatedAt

  @@map("users") // Име на реалната таблица в PostgreSQL
}

model Post {
  id        Int      @id @default(autoincrement())
  title     String   @db.VarChar(255)
  content   String?
  published Boolean  @default(false)
  authorId  Int
  author    User     @relation(fields: [authorId], references: [id], onDelete: Cascade)
  createdAt DateTime @default(now())

  @@index([authorId])
  @@map("posts")
}
```

### Основни CLI команди:
```bash
npx prisma init                          # Създава prisma/schema.prisma и .env
npx prisma migrate dev --name init       # Създава SQL миграция, прилага я и генерира клиента
npx prisma migrate deploy                # Прилага съществуващи миграции в Production
npx prisma generate                      # Прегенерира @prisma/client след промяна в схемата
npx prisma studio                        # Отваря уеб GUI за преглед и редакция на данните
```

---

## 2. Singleton Инстанция (`src/config/prisma.js`)

```javascript
import { PrismaClient } from '@prisma/client';

// Една споделена инстанция за цялото приложение (управлява Connection Pool-а)
const prisma = new PrismaClient({
  log: process.env.NODE_ENV === 'development' ? ['query', 'warn', 'error'] : ['error'],
});

export default prisma;
```

---

## 3. CRUD Операции с `PrismaClient`

```javascript
import prisma from '../config/prisma.js';

// 1. CREATE (създаване на запис + вложено създаване на релация)
const newUser = await prisma.user.create({
  data: {
    email: 'ivan@example.com',
    name: 'Иван Петров',
    posts: {
      create: { title: 'Първа статия с Prisma', published: true },
    },
  },
});

// 2. READ (търсене по уникално поле или списък с филтри и странициране)
const user = await prisma.user.findUnique({
  where: { email: 'ivan@example.com' },
});

const publishedPosts = await prisma.post.findMany({
  where: {
    published: true,
    title: { contains: 'Prisma', mode: 'insensitive' },
  },
  orderBy: { createdAt: 'desc' },
  skip: 0,  // Offset
  take: 10, // Limit
});

// 3. UPDATE (обновяване на запис)
const updatedPost = await prisma.post.update({
  where: { id: 1 },
  data: { published: true },
});

// 4. UPSERT (обновява ако съществува, създава ако липсва)
const upsertedUser = await prisma.user.upsert({
  where: { email: 'maria@example.com' },
  update: { name: 'Мария Иванова' },
  create: { email: 'maria@example.com', name: 'Мария Иванова' },
});

// 5. DELETE (изтриване на запис)
await prisma.post.delete({
  where: { id: 1 },
});
```

---

## 4. `include` срещу `select` и Релационни Филтри

```javascript
// INCLUDE: Връща всички полета на User + свързаните постове (решава N+1)
const userWithPosts = await prisma.user.findUnique({
  where: { id: 1 },
  include: {
    posts: {
      where: { published: true },
      select: { id: true, title: true },
    },
  },
});

// SELECT: Връща САМО изрично посочените колони (пести трафик и крие чувствителни полета)
const safeUsers = await prisma.user.findMany({
  select: {
    id: true,
    email: true,
    _count: { select: { posts: true } }, // Вградено броене на релации
  },
});

// Релационно филтриране (потребители, които имат поне 1 публикуван пост)
const activeAuthors = await prisma.user.findMany({
  where: {
    posts: { some: { published: true } },
  },
});
```

---

## 5. Интерактивна Транзакция (`$transaction`)

```javascript
async function transferPostOwnership(postId, newAuthorId) {
  return await prisma.\$transaction(async (tx) => {
    const targetUser = await tx.user.findUnique({ where: { id: newAuthorId } });
    if (!targetUser) {
      throw new Error('Целевият потребител не съществува'); // Автоматичен ROLLBACK
    }

    const updatedPost = await tx.post.update({
      where: { id: postId },
      data: { authorId: newAuthorId },
    });

    return updatedPost;
  });
}
```

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-03-00. Relational Databases & Prisma ORM](01-03-00-Relational-Databases-And-Prisma-ORM.md) | [➡️ Следваща: 01-04-00. NoSQL Databases & Mongoose ODM](01-04-00-NoSQL-Databases-And-Mongoose-ODM.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
