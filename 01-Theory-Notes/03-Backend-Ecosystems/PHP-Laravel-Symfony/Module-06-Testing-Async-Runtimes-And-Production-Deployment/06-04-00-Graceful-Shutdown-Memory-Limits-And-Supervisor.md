[⬅️ Предишна](06-03-01-Retries-Exponential-Backoff-And-DLQ-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-01-Graceful-Shutdown-Memory-Limits-And-Supervisor-CheatSheet.md)

---

# 🐘 06-04-00. Graceful Shutdown (`pcntl`), Memory Limits & Supervisor — Теория & Капани

**Резюме:** Как дългоживеещите **PHP 8.3+ CLI worker** процеси реагират безопасно на `SIGTERM` / `SIGINT` чрез `pcntl_async_signals(true)`, защо трябва да се саморестартират при достигнат лимит на паметта, брой задачи или време на работа и как да конфигурирате **Supervisor** (`stopwaitsecs`), за да не прекъсва активна задача при deploy.

---

## 1. Контролирано спиране (`SIGTERM`) между две задачи

При нов deploy Supervisor или Kubernetes изпраща `SIGTERM` и изчаква `stopwaitsecs` / `terminationGracePeriodSeconds`, преди да убие процеса със `SIGKILL`:

```text
SIGTERM пристига по средата на задача #42
   │
   ▼
pcntl handler вдига само флаг: \$shouldStop = true (НЕ вика exit() веднага!)
   │
   ▼
Задача #42 завършва нормално (DB COMMIT + ACK)
   │
   ▼
Главният цикъл проверява shouldStop() ─► true ─► затваря ресурси ─► exit(0)
```

Включването на `pcntl_async_signals(true)` доставя сигналите без нужда от остарялото `declare(ticks=1)` и без да накъсва текущата бизнес операция.

---

## 2. Предпазни прагове за саморестартиране

| Праг | Какво предотвратява | Типична стойност |
| :--- | :--- | :--- |
| **`maxMemoryBytes`** (`memory_get_usage(true)`) | Бавни течове на памет в разширения или статични кешове | `192–256 MiB` (под PHP `memory_limit`) |
| **`maxJobs`** | Натрупани вътрешни буфери и фрагментация | `500–2 000` задачи |
| **`maxUptimeSeconds`** | Остарели TCP/TLS/DB сесии и DNS промени | `1 800–3 600` секунди |

Когато някой от праговете се достигне, worker-ът излиза с код **`0`**, а Supervisor (`autorestart=true`, `startsecs=5`) веднага вдига чист процес.

---

## 3. Чести капани при дългоживеещи PHP worker-и

* **Извикване на `exit(0)` директно вътре в `pcntl_signal` callback-а:** Прекъсва текущата задача по средата на SQL заявка или външно плащане. В callback-а единствено променяйте булев флаг.
* **`stopwaitsecs` по-малък от максималната продължителност на една задача:** По подразбиране в Supervisor `stopwaitsecs=10`. Ако задачата трае 45 секунди, Supervisor изпраща `SIGKILL` на 10-ата секунда. Задайте `stopwaitsecs` поне с 15–30 секунди над максималния таймаут на задачата.
* **Проверка на `memory_get_usage(false)` вместо `memory_get_usage(true)`:** Аргументът `true` отчита реално заделената памет от системния алокатор (тази, която следи и PHP `memory_limit`), а не само текущо заетите PHP променливи.

---

[⬅️ Предишна](06-03-01-Retries-Exponential-Backoff-And-DLQ-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-01-Graceful-Shutdown-Memory-Limits-And-Supervisor-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
