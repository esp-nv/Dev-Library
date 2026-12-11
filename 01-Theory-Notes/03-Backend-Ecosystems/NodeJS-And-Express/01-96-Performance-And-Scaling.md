[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-08-01. Socket.io & Production Setup — Syntax](01-08-01-Syntax-Real-Time-WebSockets-And-Deployment.md) | [➡️ Следваща: 01-97. Category Cheat Sheet](01-97-Category-Cheat-Sheet.md)

---

# 🟩 01-96. Performance & Scaling

> **Резюме:** Високата производителност в Node.js зависи от запазването на Event Loop-а свободен (нисък **Event Loop Lag**), ефективното използване на многоядрени процесори чрез **`node:cluster`** и **`node:worker_threads`**, оптимизацията на заявките към базите данни и кеширането с **Redis**.

---

## 1. Защита на Event Loop-а от Блокиране

Тъй като JavaScript кодът се изпълнява в една главна нишка, всяка синхронна операция над **10–20 ms** забавя отговорите за всички останали потребители:

* **Никога не използвайте `*Sync` методи в Route Handlers:** Заменете `fs.readFileSync`, `crypto.pbkdf2Sync` и `zlib.gzipSync` с техните асинхронни еквиваленти (`fs/promises`, `crypto.pbkdf2`).
* **Внимание при големи JSON обекти:** `JSON.parse()` и `JSON.stringify()` са синхронни. Ограничавайте размера на входящия JSON (`express.json({ limit: '100kb' })`) и използвайте Streams при експорт на големи отчети.
* **Измерване на Event Loop Lag:** Използвайте `monitorEventLoopDelay()` от вградения модул `node:perf_hooks`, за да следите дали главната нишка се претоварва.

---

## 2. Вертикално Мащабиране: `node:cluster` срещу `node:worker_threads`

Един стандартен Node.js процес използва само **1 CPU ядро**. За да оползотворим сървър с 8 или 16 ядра, използваме два различни механизма според вида на натоварването:

| Механизъм | Архитектура | Кога се използва |
| :--- | :--- | :--- |
| **`node:cluster` (или PM2 Cluster)** | Стартира $N$ независими Node.js процеса (по 1 на ядро), които споделят един и същ TCP порт (`3000`) и разпределят входящите HTTP заявки (Round-Robin) | **I/O-интензивни уеб сървъри** — увеличава пропускателната способност (Requests/sec) пропорционално на броя ядра |
| **`node:worker_threads`** | Създава леки нишки вътре в *същия* процес, със собствен V8 Isolate и Event Loop, които могат да споделят памет чрез `SharedArrayBuffer` | **CPU-интензивни изчисления** — обработка на изображения/видео, парсване на огромни CSV/XML файлове, сложни криптографски алгоритми |

```javascript
// Примерен шаблон с node:cluster
import cluster from 'node:cluster';
import os from 'node:os';
import http from 'node:http';
import app from './app.js';

if (cluster.isPrimary) {
  const numCPUs = os.availableParallelism();
  for (let i = 0; i < numCPUs; i++) {
    cluster.fork();
  }
  cluster.on('exit', (worker) => {
    console.warn(`Worker ${worker.process.pid} crashed. Spawning replacement...`);
    cluster.fork();
  });
} else {
  http.createServer(app).listen(3000);
}
```

---

## 3. Database & Network Оптимизации

1. **Индексиране и Проекции:** Винаги добавяйте индекси на колоните/полетата в `WHERE`, `ORDER BY` и Foreign Keys. Извличайте само нужните полета (`select` в Prisma, `.select('...').lean()` в Mongoose).
2. **Паралелно изпълнение на независими заявки:** Вместо последователен `await`, използвайте `Promise.all()`:
   ```javascript
   // ❌ Бавно (последователно: 120ms + 100ms = 220ms)
   const user = await prisma.user.findUnique({ where: { id } });
   const orders = await prisma.order.findMany({ where: { userId: id } });

   // ✅ Бързо (паралелно: max(120ms, 100ms) = 120ms)
   const [user, orders] = await Promise.all([
     prisma.user.findUnique({ where: { id } }),
     prisma.order.findMany({ where: { userId: id } }),
   ]);
   ```
3. **HTTP Компресия (`compression`):** Активирайте Gzip / Brotli компресия за JSON отговори над 1 KB (намалява мрежовия трафик с 70–85%).
4. **Redis Cache-Aside шаблон:** За често четени и рядко променяни данни (напр. продуктов каталог) проверявайте първо в **Redis** (`GET catalog:featured`) с TTL (напр. `EX 300` секунди) и правете заявка към базата само при Cache Miss.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-08-01. Socket.io & Production Setup — Syntax](01-08-01-Syntax-Real-Time-WebSockets-And-Deployment.md) | [➡️ Следваща: 01-97. Category Cheat Sheet](01-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
