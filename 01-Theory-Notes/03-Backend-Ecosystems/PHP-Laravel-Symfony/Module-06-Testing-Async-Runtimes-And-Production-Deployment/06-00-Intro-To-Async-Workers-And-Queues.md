[⬅️ Предишна](../04-HTTP-APIs-And-Validation/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-01-00-Job-Envelopes-Idempotency-And-Deduplication.md)

---

# 🐘 06-00. Въведение в асинхронни worker-и, опашки и фонова надеждност (`PHP 8.3+`)

**Резюме:** Как да изнесете бавните и ненадеждни операции (имейли, PDF генериране, webhook доставка, синхронизация с външни API-та) извън HTTP цикъла чрез дългоживеещи **PHP CLI worker** процеси, **Transactional Outbox**, идемпотентни задачи и контролирано спиране (`SIGTERM` / `SIGINT`).

---

## 1. Поток на надеждна фонова задача

```text
HTTP Request ─► DB транзакция: бизнес промяна + запис в outbox_messages ─► COMMIT
                                                                              │
                                                                              ▼
CLI Worker   ◄─ Outbox Relay (чете непубликувани редове, праща към брокер) ───┘
     │
     ├──► Дедупликация по message_id (at-least-once доставка)
     ├──► Изпълнение на handler (с таймаут и memory guard)
     └──► Успех (ACK) или Retry с backoff ─► след N опита: Dead-Letter Queue (DLQ)
```

---

## 2. Пътна карта на Module 05

1. **`06-01` — Job Envelopes, Idempotency & Deduplication:** Версиониран JSON плик (`message_id`, `type`, `attempt`, `occurred_at`, `payload`) и защита срещу повторно изпълнение при *at-least-once* доставка.
2. **`06-02` — Transactional Outbox & Relay Polling:** Атомарен запис на домейн промяната и събитието в една PDO транзакция без проблема с „двойния запис“ (DB + брокер).
3. **`06-03` — Retries, Exponential Backoff & Dead-Letter Queues (DLQ):** Разграничаване между временни (retryable) и постоянни (poison pill) грешки, таван на опитите и безопасно преиграване от DLQ.
4. **`06-04` — Graceful Shutdown (`pcntl`), Memory Limits & Supervisor:** Реакция на `SIGTERM`/`SIGINT` между две задачи, саморестартиране при достигнат лимит на паметта или брой задачи и healthcheck heartbeat.
5. **`06-05` — Scheduled Jobs, Distributed Locks & Overlap Prevention:** Предотвратяване на едновременно стартиране на една и съща cron задача между множество контейнери чрез lease заключване с TTL.

---

## 3. Базови правила за дългоживеещи PHP worker-и

* **Проектирайте всяка задача за *at-least-once* доставка:** Дори брокерът да е стабилен, worker процесът може да падне точно след запис в базата данни и преди да изпрати `ACK`. Задачата трябва да е безопасна при повторно пускане със същия `message_id`.
* **Предавайте идентификатори и малък контекст, не големи обекти:** Вместо да сериализирате цели релационни графи или бинарни файлове в опашката, подавайте `order_id` / `object_key` и зареждайте актуалното състояние при изпълнение.
* **Рестартирайте worker процеса периодично:** За разлика от PHP-FPM, CLI worker-ът живее с часове. Проверявайте `memory_get_usage(true)` и броя обработени задачи след всяко съобщение и излизайте чисто (`exit(0)`), за да може Supervisor / Kubernetes да стартира свеж процес.

---

[⬅️ Предишна](../04-HTTP-APIs-And-Validation/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-01-00-Job-Envelopes-Idempotency-And-Deduplication.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
