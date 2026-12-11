[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-98. Common Errors, Edge Cases & Fixes](01-98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 🟩 01-99. Interview Q&A, Скрити Капани & Debugging Techniques

> **Резюме:** Подборка от най-често задаваните архитектурни въпроси за технически интервюта по **Node.js & Express**, класически загадки за реда на изпълнение в Event Loop-а (`process.nextTick` срещу `setImmediate`) и професионални техники за профилиране и дебъгване.

---

## 1. Архитектурни Интервю Въпроси и Отговори

### В1: Ако Node.js е Single-Threaded, как обслужва хиляди едновременни потребители?
* **Отговор:** Единствено изпълнението на нашия JavaScript код е еднонишково (на главната нишка на V8). Всички входно-изходни операции (мрежови заявки, работа с бази данни, четене на файлове) се делегират на операционната система или на многонишковия **Worker Thread Pool на `libuv`** (по подразбиране 4 нишки). Докато I/O операцията се изпълнява във фонов режим, главната нишка не чака, а обслужва други заявки и обработва резултатите чрез **Event Loop** при тяхното завършване.

### В2: Каква е разликата между `process.nextTick()` и `setImmediate()`?
* **Отговор:**
  * **`process.nextTick(cb)`** **не е част** от фазите на `libuv` Event Loop-а. Неговата опашка се изпразва **веднага след приключване на текущата синхронна операция**, преди Event Loop-ът да премине към следващата фаза (дори преди Microtasks на Promises). Рекурсивното викане на `process.nextTick()` може да блокира Event Loop-а (*I/O Starvation*).
  * **`setImmediate(cb)`** се изпълнява във фаза **Check** на `libuv` Event Loop-а — веднага след фазата **Poll** (I/O callbacks).

### В3: Кога бихте избрали Stateful Sessions (Redis) пред Stateless JWT?
* **Отговор:** Когато системата изисква **незабавно прекратяване на достъпа** (напр. при банкови приложения, смяна на парола, блокиране на компрометиран акаунт или бутон „Излез от всички устройства“). При чист Stateless JWT токенът остава валиден до изтичане на неговия `exp` срок, освен ако не въведем сървърен Blacklist (което отново го превръща в Stateful проверка).

### В4: Какво е `UV_THREADPOOL_SIZE` и кога се налага да го увеличим?
* **Отговор:** Това е променлива на средата, определяща броя на фоновите нишки в `libuv` (по подразбиране `4`, максимум `1024`). Ако сървърът извършва много едновременни файлови операции (`fs`), DNS резолюции (`dns.lookup`) или хеширане с `bcrypt`/`crypto`, 4-те нишки могат да станат тясно място (bottleneck) и увеличаването им до `8` или `16` подобрява паралелизма. *(Забележка: Мрежовите TCP/HTTP сокети НЕ използват Thread Pool-а, а неблокиращите механизми на ОС — `epoll`/`kqueue`/`IOCP`.)*

---

## 2. Загадка: Познай Изхода (Event Loop Order)

```javascript
import fs from 'node:fs';

fs.readFile(import.meta.filename, () => {
  setTimeout(() => console.log('1: setTimeout'), 0);
  setImmediate(() => console.log('2: setImmediate'));
  Promise.resolve().then(() => console.log('3: Promise.then'));
  process.nextTick(() => console.log('4: process.nextTick'));
});
```

* **Изход:**
  ```text
  4: process.nextTick
  3: Promise.then
  2: setImmediate
  1: setTimeout
  ```
* **Обяснение:** Когато callback-ът на `fs.readFile` се изпълнява, Event Loop-ът се намира във фаза **Poll**.
  1. След края на callback-а първо се изпразва опашката на **`process.nextTick`** (`4`).
  2. Веднага след това се изпразва опашката на **Promise Microtasks** (`3`).
  3. Следващата фаза след Poll в цикъла на `libuv` е **Check**, където се изпълнява **`setImmediate`** (`2`).
  4. Едва в следващата итерация на Event Loop-а се стига до фаза **Timers**, където се изпълнява **`setTimeout(..., 0)`** (`1`).

---

## 3. Техники за Debugging & Profiling в Node.js

1. **Chrome DevTools Inspector (`--inspect`):**
   Стартирайте приложението с `node --inspect src/server.js` (или `--inspect-brk` за спиране на първия ред) и отворете **`chrome://inspect`** в браузъра. Получавате пълен визуален дебъгер с Breakpoints, Watch променливи, **CPU Profiler** (за откриване на бавни функции) и **Memory Heap Snapshots** (за откриване на Memory Leaks).
2. **Structured Logging в Production:**
   Избягвайте `console.log()` в продукция, защото пише синхронно при пренасочване към файлове и не поддържа нива на важност. Използвайте бързи асинхронни JSON логери като **`Pino`** или **`Winston`** (напр. `logger.error({ err, reqId }, 'Payment failed')`), които се индексират лесно от системи като ELK, Datadog или Grafana Loki.
3. **Diagnostic Reports (`--report-on-fatalerror`):**
   Node.js може автоматично да генерира JSON диагностичен отчет при срив или изчерпване на паметта (`node --report-on-fatalerror --report-uncaught-exception src/server.js`), съдържащ състоянието на Event Loop-а, отворените сокети и използваната памет.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-98. Common Errors, Edge Cases & Fixes](01-98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
