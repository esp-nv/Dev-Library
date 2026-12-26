[⬅️ Предишна](../Module-05-Symfony-7-Enterprise-Architecture/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../../README.md)

---

# 🐘 Module 06 — Async Workers, Queues & Production Reliability (`PHP 8.3+`)

**Резюме:** Пълен практически справочник за надеждна фонова обработка в **PHP 8.3+** — от версионирани пликове за задачи и дедупликация при *at-least-once* доставка до **Transactional Outbox** с `FOR UPDATE SKIP LOCKED`, **exponential backoff + jitter** и **DLQ**, контролирано спиране (`pcntl` + **Supervisor**) и разпределени lease заключвания за периодични задачи.

---

## Съдържание

| Тема | Теория & Капани (`-00`) | Syntax & Cheat Sheet (`-01`) |
| :--- | :--- | :--- |
| **06-00. Въведение** | [06-00-Intro-To-Async-Workers-And-Queues.md](06-00-Intro-To-Async-Workers-And-Queues.md) | — |
| **06-01. Job Envelopes & Deduplication** | [06-01-00-Job-Envelopes-Idempotency-And-Deduplication.md](06-01-00-Job-Envelopes-Idempotency-And-Deduplication.md) | [06-01-01-Job-Envelopes-Idempotency-And-Deduplication-CheatSheet.md](06-01-01-Job-Envelopes-Idempotency-And-Deduplication-CheatSheet.md) |
| **06-02. Transactional Outbox & Relay Polling** | [06-02-00-Transactional-Outbox-And-Relay-Polling.md](06-02-00-Transactional-Outbox-And-Relay-Polling.md) | [06-02-01-Transactional-Outbox-And-Relay-Polling-CheatSheet.md](06-02-01-Transactional-Outbox-And-Relay-Polling-CheatSheet.md) |
| **06-03. Retries, Backoff & DLQ** | [06-03-00-Retries-Exponential-Backoff-And-DLQ.md](06-03-00-Retries-Exponential-Backoff-And-DLQ.md) | [06-03-01-Retries-Exponential-Backoff-And-DLQ-CheatSheet.md](06-03-01-Retries-Exponential-Backoff-And-DLQ-CheatSheet.md) |
| **06-04. Graceful Shutdown & Supervisor** | [06-04-00-Graceful-Shutdown-Memory-Limits-And-Supervisor.md](06-04-00-Graceful-Shutdown-Memory-Limits-And-Supervisor.md) | [06-04-01-Graceful-Shutdown-Memory-Limits-And-Supervisor-CheatSheet.md](06-04-01-Graceful-Shutdown-Memory-Limits-And-Supervisor-CheatSheet.md) |
| **06-05. Scheduled Jobs & Distributed Locks** | [06-05-00-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention.md](06-05-00-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention.md) | [06-05-01-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention-CheatSheet.md](06-05-01-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention-CheatSheet.md) |



| **06-96** | [PHP Async Workers & Queues Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)](06-96-Performance-And-Optimizations.md) | `SKIP LOCKED`, адаптивен backoff sleep, партидно маркиране и рециклиране по RAM |
| **06-97** | [PHP Async Workers & Queues Category Cheat Sheet: Пълно обобщение по категории & Библиотеки](06-97-Category-Cheat-Sheet.md) | Outbox/dedup схеми, backoff с jitter, `pcntl`, lease lock и Supervisor |
| **06-98** | [PHP Async Workers & Queues Common Errors, Edge Cases & Fixes (Каталог на грешките)](06-98-Common-Errors-And-Fixes.md) | Dual write проблем, `owner_token` при unlock, `SIGKILL` и transient/permanent грешки |
| **06-99** | [PHP Async Workers & Queues Interview Q&A, Скрити Капани & Debugging Techniques](06-99-Interview-QA-Traps-And-Debugging.md) | Top 6 Senior въпроса, `pcntl_async_signals`, Outbox lag и DLQ диагностика |

---

## Бърза проверка на примерите

```bash
vendor/bin/phpunit tests/PhpAsync
```

Всички тестове в модула работят изолирано върху SQLite `:memory:` и инжектирани сонди за време, памет и jitter.

---

[⬅️ Предишна](../Module-05-Symfony-7-Enterprise-Architecture/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../../README.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
