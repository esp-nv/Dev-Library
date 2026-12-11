[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-01-00. Streams, Buffers, FS & Events](01-01-00-Streams-Buffers-FS-And-Events.md) | [➡️ Следваща: 01-02-00. Express.js, Routing & Middleware](01-02-00-ExpressJS-Routing-And-Middleware.md)

---

# 🟩 01-01-01. Streams, Buffers & FS — Syntax

> **Резюме:** Практически синтаксис и готови шаблони за работа с `EventEmitter`, манипулиране на `Buffer`, поточна обработка с `stream/promises` (`pipeline`), асинхронни файлови операции с `node:fs/promises`, кросплатформени пътища с `node:path` и криптографско хеширане с `node:crypto`.

---

## 1. `EventEmitter` — Създаване и Управление на Събития

```javascript
import { EventEmitter } from 'node:events';

class OrderService extends EventEmitter {
  placeOrder(order) {
    // Бизнес логика...
    this.emit('order:created', { id: order.id, total: order.total });
  }
}

const orders = new OrderService();

// 1. Задължителен слушател за грешки (предпазва от краш на процеса)
orders.on('error', (err) => {
  console.error('OrderService error:', err.message);
});

// 2. Стандартно абониране (изпълнява се при всяко събитие)
const onOrderCreated = (payload) => {
  console.log(`Изпращане на имейл за поръчка #${payload.id}`);
};
orders.on('order:created', onOrderCreated);

// 3. Еднократно абониране (автоматично се премахва след 1-вото изпълнение)
orders.once('order:created', (payload) => {
  console.log(`Бонус за първа поръчка #${payload.id}`);
});

orders.placeOrder({ id: 101, total: 89.90 });

// 4. Премахване на слушател за предотвратяване на Memory Leak
orders.off('order:created', onOrderCreated);
```

---

## 2. `Buffer` — Двоични Операции и Конвертиране

```javascript
import { Buffer } from 'node:buffer';

// Създаване от низ (UTF-8 по подразбиране)
const textBuf = Buffer.from('Здравей, Node!', 'utf8');
console.log(textBuf.length); // 21 байта (кирилицата е по 2 байта на символ)

// Конвертиране към Base64 и Hex
const base64Str = textBuf.toString('base64');
const hexStr = textBuf.toString('hex');

// Възстановяване от Base64 обратно в текст
const decoded = Buffer.from(base64Str, 'base64').toString('utf8');

// Заделяне на нулиран буфер с фиксиран размер (безопасно, без остатъци в паметта)
const emptyBuf = Buffer.alloc(16);

// Обединяване на масив от chunks (често при четене от HTTP stream)
const chunks = [Buffer.from('{"status":'), Buffer.from('"OK"}')];
const fullBody = JSON.parse(Buffer.concat(chunks).toString('utf8'));
```

---

## 3. Streams & `pipeline()` — Поточна Обработка

### 3.1. Компресиране на голям файл с Backpressure защита (`pipeline`)
```javascript
import fs from 'node:fs';
import zlib from 'node:zlib';
import { pipeline } from 'node:stream/promises';

async function compressLogFile(inputPath, outputPath) {
  const source = fs.createReadStream(inputPath);
  const gzip = zlib.createGzip();
  const destination = fs.createWriteStream(outputPath);

  // Автоматично управлява Backpressure и затваря всички потоци при грешка
  await pipeline(source, gzip, destination);
  console.log('Файлът е компресиран успешно.');
}
```

### 3.2. Итериране на `Readable` поток с `for await...of` (Async Iterators)
Всеки `Readable` stream в Node.js имплементира `Symbol.asyncIterator`, което позволява четене с чист `async/await` синтаксис:

```javascript
import fs from 'node:fs';
import readline from 'node:readline';

async function countErrorLines(logFilePath) {
  const fileStream = fs.createReadStream(logFilePath, { encoding: 'utf8' });

  // Четене ред по ред без зареждане на целия файл в RAM
  const rl = readline.createInterface({
    input: fileStream,
    crlfDelay: Infinity,
  });

  let errorCount = 0;
  for await (const line of rl) {
    if (line.includes('[ERROR]')) {
      errorCount++;
    }
  }
  return errorCount;
}
```

---

## 4. File System (`node:fs/promises`) и `node:path`

```javascript
import fs from 'node:fs/promises';
import path from 'node:path';

// Кросплатформено изграждане на път (работи еднакво на Windows '\' и Linux '/')
const dataDir = path.join(import.meta.dirname, 'data');
const filePath = path.join(dataDir, 'users.json');

async function manageFiles() {
  // 1. Създаване на директория рекурсивно (не хвърля грешка, ако вече съществува)
  await fs.mkdir(dataDir, { recursive: true });

  // 2. Записване на JSON файл
  const users = [{ id: 1, role: 'admin' }];
  await fs.writeFile(filePath, JSON.stringify(users, null, 2), 'utf8');

  // 3. Четене и парсване на файл
  const rawData = await fs.readFile(filePath, 'utf8');
  const parsed = JSON.parse(rawData);

  // 4. Проверка за съществуване и метаданни (stat)
  const stats = await fs.stat(filePath);
  console.log(`Размер: ${stats.size} bytes | Директория ли е: ${stats.isDirectory()}`);

  // 5. Четене на съдържанието на папка с типове на елементите
  const entries = await fs.readdir(dataDir, { withFileTypes: true });
  const filesOnly = entries.filter((e) => e.isFile()).map((e) => e.name);
  console.log('Файлове:', filesOnly);
}
```

---

## 5. Вградена Криптография (`node:crypto`)

Node.js притежава мощен вграден криптографски модул без нужда от външни библиотеки за базови задачи:

```javascript
import crypto from 'node:crypto';

// 1. Генериране на криптографски сигурен UUID v4
const id = crypto.randomUUID();

// 2. Генериране на случаен токен (напр. за Reset Password линк)
const resetToken = crypto.randomBytes(32).toString('hex');

// 3. Изчисляване на SHA-256 хеш (напр. за верификация на интегритет или Webhook подпис)
const hash = crypto
  .createHash('sha256')
  .update('secret-payload')
  .digest('hex');
```

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-01-00. Streams, Buffers, FS & Events](01-01-00-Streams-Buffers-FS-And-Events.md) | [➡️ Следваща: 01-02-00. Express.js, Routing & Middleware](01-02-00-ExpressJS-Routing-And-Middleware.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
