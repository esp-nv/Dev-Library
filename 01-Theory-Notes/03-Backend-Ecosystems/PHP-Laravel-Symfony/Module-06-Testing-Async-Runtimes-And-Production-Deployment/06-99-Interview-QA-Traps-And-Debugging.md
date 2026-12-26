[⬅️ 06-98. PHP Async Workers & Queues Common Errors, Edge Cases & Fixes](06-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md)

---

# 06-99. PHP Async Workers & Queues Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Подготовка за технически интервюта по надеждна фонова обработка (**Transactional Outbox**, *at-least-once* доставка, идемпотентност, **DLQ**, **Graceful Shutdown** и разпределени заключвания), скрити капани и практическа диагностика в продукция.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани (Липсващо `ext-pcntl`, неатомарно обновяване на lease, тиха DLQ опашка)](#2-скрити-капани-липсващо-ext-pcntl-неатомарно-обновяване-на-lease-тиха-dlq-опашка)
* [3. Debugging & Profiling Techniques (Outbox lag, DLQ инспекция, Supervisor)](#3-debugging--profiling-techniques-outbox-lag-dlq-инспекция-supervisor)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Защо в разпределените системи проектираме за **at-least-once** доставка + идемпотентни consumer-и вместо да разчитаме на **exactly-once**?“*
   * **Отговор:** Мрежов timeout след обработката, но преди `ACK` винаги може да предизвика повторно изпращане. Дедупликацията по стабилен `message_id` в същата транзакция с бизнес промяната дава практически *effectively-once* ефект.

2. **Въпрос:** *„Как работи **Transactional Outbox** от запис до доставка?“*
   * **Отговор:** Командата записва бизнес промяната и реда в `outbox_messages` в една DB транзакция. Отделен relay процес извлича непубликуваните редове със `SKIP LOCKED`, праща ги към брокера и попълва `published_at`.

3. **Въпрос:** *„Кога едно съобщение трябва да отиде директно в **DLQ** без retry?“*
   * **Отговор:** При постоянни грешки (*poison pill*) като невалиден JSON, нарушение на схема или несъществуващ домейн обект, където повторното изпълнение би върнало абсолютно същия провал.

4. **Въпрос:** *„Как гарантираш, че deploy няма да прекъсне фонова задача по средата?“*
   * **Отговор:** Worker-ът слуша `SIGTERM` чрез `pcntl_async_signals(true)`, вдига флаг `$shouldStop = true` и излиза чисто (`exit(0)`) чак след края на текущата задача, а Supervisor има достатъчен `stopwaitsecs`.

5. **Въпрос:** *„Защо jitter е задължителен при експоненциален backoff?“*
   * **Отговор:** Ако 5000 задачи се провалят в една и съща секунда при кратък срив, без случаен jitter всички ще се върнат синхронно на 5-ата, 10-ата и 20-ата секунда и ще претоварят отново услугата.

6. **Въпрос:** *„Как предотвратяваш застъпване на `cron` задача в клъстер от 3 сървъра?“*
   * **Отговор:** Чрез разпределен lease lock в БД или Redis с уникален `owner_token`, краен TTL по общия часовник, периодично подновяване (`renew()`) при дълги партиди и условно освобождаване по `owner_token`.

---

## 2. СКРИТИ КАПАНИ (ЛИПСВАЩО `EXT-PCNTL`, НЕАТОМАРНО ОБНОВЯВАНЕ НА LEASE, ТИХА DLQ ОПАШКА)

1. **Регистриран `pcntl_signal()` без `pcntl_async_signals(true)`:**
   * Без `pcntl_async_signals(true)` (или ръчен `pcntl_signal_dispatch()`) PHP изобщо не извиква сигналния handler и процесът стои до `SIGKILL`.
2. **Непочиствана таблица `outbox_messages` и `processed_messages`:**
   * Дори при бързи индекси милиони стари записи забавят vacuum и архивирането. Планирай партидно изтриване по `published_at` / `processed_at` след договорения retention прозорец.
3. **DLQ без алерти:**
   * Прехвърлянето в `failed` спира безкрайните цикли, но без аларма за брой и възраст на най-старото съобщение бизнес провалите остават незабелязани с дни.

---

## 3. DEBUGGING & PROFILING TECHNIQUES (OUTBOX LAG, DLQ ИНСПЕКЦИЯ, SUPERVISOR)

```sql
-- Брой чакащи Outbox съобщения и възраст на най-старото (в секунди)
SELECT
    COUNT(*) AS pending_count,
    EXTRACT(EPOCH FROM (NOW() - MIN(created_at)))::INT AS oldest_lag_seconds
FROM outbox_messages
WHERE published_at IS NULL;
```

```bash
# Проверка на Messenger DLQ и преиграване след фикс
bin/console messenger:failed:show
bin/console messenger:failed:retry --force

# Контрол на Supervisor worker процесите
supervisorctl status app-worker:*
supervisorctl restart app-worker:*

# Изолирани тестове на Module 06
vendor/bin/phpunit tests/PhpAsync
```

---

[⬅️ 06-98. PHP Async Workers & Queues Common Errors, Edge Cases & Fixes](06-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md)

© 2026 Dev-Library / 06-99. PHP Async Workers & Queues Interview Q&A, Скрити Капани & Debugging Techniques
