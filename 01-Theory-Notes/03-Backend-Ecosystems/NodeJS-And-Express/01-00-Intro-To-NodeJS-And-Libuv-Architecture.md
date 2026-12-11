[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [➡️ Следваща: 01-01-00. Streams, Buffers, FS & Events](01-01-00-Streams-Buffers-FS-And-Events.md)

---

# 🟩 01-00. Intro to Node.js & `libuv` Architecture

> **Резюме:** Node.js не е език за програмиране и не е уеб фреймуърк — той е **кросплатформена сървърна среда за изпълнение (JavaScript Runtime)**, изградена върху двигателя **V8** на Google и C библиотеката **`libuv`**. Този урок разглежда вътрешната архитектура на Node.js, механизма на **Non-blocking I/O**, разликите между **CommonJS** и **ES Modules** и анатомията на базовия HTTP сървър.

---

## 1. Вътрешна Архитектура на Node.js

За разлика от браузъра, където JavaScript взаимодейства с DOM и Web APIs, в Node.js езикът получава директен достъп до операционната система (файлова система, мрежови сокети, процеси) чрез C++ връзки (**Node.js Bindings**).

```text
┌──────────────────────────────────────────────────────────┐
│                 JavaScript Application Code              │
├──────────────────────────────────────────────────────────┤
│          Node.js Standard Library (node:fs, http...)     │
├──────────────────────────────────────────────────────────┤
│                 Node.js C++ Bindings (N-API)             │
├───────────────────────────┬──────────────────────────────┤
│         V8 Engine         │            libuv             │
│  (JS Execution, Heap,     │  (Event Loop, Async I/O,     │
│   Call Stack, GC)         │   Thread Pool - 4 threads)   │
└───────────────────────────┴──────────────────────────────┘
```

### Ключови компоненти:
1. **V8 Engine (C++):** Компилира JavaScript кода директно до машинен код (чрез Ignition интерпретатора и TurboFan JIT компилатора) и управлява паметта (Memory Heap и Garbage Collection).
2. **`libuv` (C):** Библиотеката, която осигурява **Event Loop-а** и асинхронния вход/изход (I/O). Тя абстрахира разликите между операционните системи (използвайки `epoll` в Linux, `kqueue` в macOS и `IOCP` в Windows).
3. **Worker Thread Pool (`libuv`):** По подразбиране съдържа **4 нишки** (`UV_THREADPOOL_SIZE`), които поемат тежки операции, за които операционната система няма неблокиращ системен интерфейс (напр. файлови операции `fs`, криптография `crypto`, компресия `zlib` и DNS заявки).

---

## 2. Single-Threaded Event Loop и Non-Blocking I/O

Традиционните многонишкови сървъри (Thread-per-Request) заделят отделна нишка и RAM памет за всяка входяща клиентска заявка. При хиляди едновременни връзки нишките прекарват по-голямата част от времето си в чакане (I/O Wait) за отговор от база данни или диск.

Node.js решава този проблем чрез **Single-Threaded Event Loop** за изпълнение на JavaScript кода и делегиране на I/O операциите:

1. **Пристига заявка:** Главната нишка (Main Thread) приема заявката и регистрира I/O операцията (напр. заявка към PostgreSQL) в `libuv` заедно с callback/Promise.
2. **Освобождаване на нишката:** Главната нишка **не чака** резултата, а веднага обслужва следващата входяща заявка.
3. **Завършване на I/O:** Когато базата данни върне отговор, `libuv` поставя callback функцията в съответната опашка на Event Loop-а.
4. **Изпълнение на резултата:** Веднага щом Call Stack-ът на V8 е празен, Event Loop-ът изтегля callback-а и го изпълнява.

### Фази на `libuv` Event Loop (в една итерация / Tick):
* **Timers:** Изпълнява `setTimeout()` и `setInterval()`, чието време е изтекло.
* **Pending Callbacks:** Изпълнява системни I/O callbacks, отложени от предишния цикъл.
* **Idle, Prepare:** Вътрешни фази на `libuv`.
* **Poll:** Извлича нови I/O събития и изпълнява I/O callbacks (сърцето на Event Loop-а).
* **Check:** Изпълнява callbacks, регистрирани чрез `setImmediate()`.
* **Close Callbacks:** Изпълнява събития при затваряне на ресурси (напр. `socket.on('close', ...)`).

> **Критично правило:** *Никога не блокирайте главната нишка (Event Loop Blocking) със синхронни CPU-интензивни изчисления (напр. огромни цикли, синхронно парсване на гигантски JSON или `fs.readFileSync` при заявка), защото това спира обслужването на **всички** потребители едновременно.*

---

## 3. CommonJS (`require`) срещу ES Modules (`import`)

Node.js поддържа два модулни стандарта. В модерните проекти (Node 20/22+ LTS) **ES Modules (ESM)** е предпочитаният стандарт:

| Характеристика | CommonJS (CJS) | ES Modules (ESM) |
| :--- | :--- | :--- |
| **Синтаксис** | `const fs = require('node:fs');` / `module.exports = ...` | `import fs from 'node:fs';` / `export default ...` |
| **Зареждане** | **Синхронно** (по време на изпълнение / Runtime) | **Асинхронно** (статичен анализ преди изпълнение) |
| **Активиране** | По подразбиране за `.js` или изрично с `.cjs` | `"type": "module"` в `package.json` или разширение `.mjs` |
| **Top-level `await`** | Не се поддържа | Поддържа се директно на най-горно ниво |
| **Вградени променливи** | Има `__dirname` и `__filename` | Няма; използват се `import.meta.dirname` и `import.meta.filename` |

> **Добра практика:** Винаги използвайте префикса **`node:`** при импортиране на вградени модули (напр. `import http from 'node:http'`), за да избегнете конфликти с външни npm пакети и да ускорите резолюцията.

---

## 4. Анатомия на вградения HTTP сървър (`node:http`)

Преди да използваме фреймуърци като Express.js, важно е да разберем как Node.js обработва сурови HTTP заявки на ниско ниво:

```javascript
import http from 'node:http';

const PORT = process.env.PORT || 3000;

const server = http.createServer((req, res) => {
  const { method, url } = req;

  if (method === 'GET' && url === '/api/health') {
    res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
    res.end(JSON.stringify({ status: 'OK', uptime: process.uptime() }));
    return;
  }

  res.writeHead(404, { 'Content-Type': 'application/json; charset=utf-8' });
  res.end(JSON.stringify({ error: 'Route not found' }));
});

server.listen(PORT, () => {
  console.log(`Server running at http://localhost:${PORT}`);
});
```

* **`req` (`http.IncomingMessage`):** Представлява входящата заявка и е **Readable Stream** (тялото на `POST`/`PUT` заявка пристига на парчета — `chunks`).
* **`res` (`http.ServerResponse`):** Представлява изходящия отговор и е **Writable Stream** (позволява поточно изпращане на данни до клиента).

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [➡️ Следваща: 01-01-00. Streams, Buffers, FS & Events](01-01-00-Streams-Buffers-FS-And-Events.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
