[⬅️ 06-97. PHP Async Workers & Queues Category Cheat Sheet: Пълно обобщение ...](06-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md) | [➡️ 06-99. PHP Async Workers & Queues Interview Q&A, Скрити Капани & Debugging](06-99-Interview-QA-Traps-And-Debugging.md)

---

# 06-98. PHP Async Workers & Queues Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Практически наръчник за диагностициране и фиксиране на най-честите повреди при **Transactional Outbox**, идемпотентни consumer-и, **DLQ**, `SIGTERM` / `SIGKILL` спиране и разпределени `cron` заключвания, заедно с гранични случаи (**Edge Cases**) и разделение между временни (*transient*) и постоянни (*permanent*) грешки.

## 🧭 Съдържание на темата
* [1. Грешки при публикуване извън транзакцията (Dual Write проблем)](#1-грешки-при-публикуване-извън-транзакцията-dual-write-проблем)
* [2. Грешки при освобождаване на чужд lease lock без проверка на `owner_token`](#2-грешки-при-освобождаване-на-чужд-lease-lock-без-проверка-на-owner_token)
* [3. Гранични случаи (Edge Cases): Повторна доставка, `SIGKILL`, часовниково отместване и DLQ replay](#3-гранични-случаи-edge-cases-повторна-доставка-sigkill-часовниково-отместване-и-dlq-replay)
* [4. Класификация на грешките (Transient vs Permanent) и Exception Chaining](#4-класификация-на-грешките-transient-vs-permanent-и-exception-chaining)
* [5. Подробна справка: Кога възниква всяка грешка и в коя фаза?](#5-подробна-справка-кога-възниква-всяка-грешка-и-в-коя-фаза)

---

## 1. ГРЕШКИ ПРИ ПУБЛИКУВАНЕ ИЗВЪН ТРАНЗАКЦИЯТА (DUAL WRITE ПРОБЛЕМ)

### Записана поръчка в БД, но изгубено събитие към брокера (или обратното)
*   **Причина:** Писането в базата данни и изпращането към външен брокер не споделят една транзакция. Срив между двете стъпки оставя системата в несъгласувано състояние.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО: Dual write — ако брокерът откаже след commit(), събитието се губи завинаги
// \$pdo->commit();
// broker->publish('order.created', payload);

// ✅ ПРАВИЛНО: Запис на бизнес данните и Outbox реда в една и съща DB транзакция
\$pdo->beginTransaction();
try {
    \$orderStmt->execute(\(orderParams);\)outboxStmt->execute(\(outboxParams);\)pdo->commit();
} catch (\Throwable \$e) {
    if (\(pdo->inTransaction()) {\)pdo->rollBack();
    }
    throw \$e;
}
```

---

## 2. ГРЕШКИ ПРИ ОСВОБОЖДАВАНЕ НА ЧУЖД LEASE LOCK БЕЗ ПРОВЕРКА НА `OWNER_TOKEN`

### Два `cron` процеса работят едновременно след дълга пауза
*   **Причина:** Процес A се бави по-дълго от TTL-а; заключването изтича и Процес B го придобива. Когато Процес A най-сетне приключи и изпълни `DELETE FROM job_locks WHERE job_name = :name`, той изтрива заключването на Процес B.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО: Изтрива заключването независимо кой го притежава в момента
// \(pdo->prepare('DELETE FROM job_locks WHERE job_name = ?')->execute([\)jobName]);

// ✅ ПРАВИЛНО: Сравнение по уникалния owner_token на текущото изпълнение
\$stmt = \(pdo->prepare( 'DELETE FROM job_locks WHERE job_name = :job AND owner_token = :token' );\)stmt->execute([':job' => jobName, ':token' => ownerToken]);
```

---

## 3. ГРАНИЧНИ СЛУЧАИ (EDGE CASES): ПОВТОРНА ДОСТАВКА, `SIGKILL`, ЧАСОВНИКОВО ОТМЕСТВАНЕ И DLQ REPLAY

| Граничен случай (Edge Case) | Какво се чупи в Runtime | Как се фиксира правилно |
| :--- | :--- | :--- |
| **Брокерът доставя едно и също съобщение 2 пъти** | Двойно таксуване или два изпратени имейла | Записвай `(consumer_name, message_id)` в уникален индекс вътре в транзакцията |
| **`stopwaitsecs` е по-кратък от максималната задача** | Supervisor праща `SIGKILL` и прекъсва задачата по средата | Задай `stopwaitsecs` поне `15–30s` над таймаута на единична задача |
| **Различно системно време между сървърите** | Преждевременно изтичане на lease заключвания | Синхронизирай с NTP и изчислявай TTL по часовника на базата (`NOW()`) |
| **Повторно пускане на съобщение от DLQ** | Веднага се проваля отново, ако броячът `attempts` е на максимума | Нулирай `attempts = 1` и запази `message_id` за идемпотентност |

---

## 4. КЛАСИФИКАЦИЯ НА ГРЕШКИТЕ (TRANSIENT VS PERMANENT) И EXCEPTION CHAINING

```php
<?php

declare(strict_types=1);

final class TransientJobException extends \RuntimeException {}
final class PermanentJobException extends \LogicException {}

function classifyFailure(\Throwable \$error): \Throwable
{
    if (\(error instanceof \InvalidArgumentException \vert{}\vert{}\)error instanceof \JsonException) {
        return new PermanentJobException('Повредено съобщение — директно към DLQ.', 0, \$error);
    }

    return new TransientJobException('Временна грешка — подлежи на retry.', 0, \$error);
}
```

---

## 5. ПОДРОБНА СПРАВКА: КОГА ВЪЗНИКВА ВСЯКА ГРЕШКА И В КОЯ ФАЗА?

| Клас / Сценарий | Фаза на възникване | При какво възниква (Точна причина) | Пример и как се предотвратява |
| :--- | :--- | :--- | :--- |
| **`TransientJobException`** | **Runtime (worker / relay)** | Timeout, `502`/`503`, временен DB deadlock | Retry с експоненциален backoff и jitter |
| **`PermanentJobException`** | **Runtime (consumer)** | Невалидна схема, липсващо задължително поле | Директно маршрутизиране към DLQ без retry |
| **Duplicate key в `processed_messages`** | **Runtime (consumer `COMMIT`)** | Повторна доставка (*at-least-once*) | Приеми като успешно обработено и потвърди (`ACK`) |
| **`SIGKILL` (exit code `137`)** | **Deploy / OOM** | Превишен `stopwaitsecs` или контейнерен RAM лимит | По-голям `stopwaitsecs` и ранно рециклиране по памет |
| **Изгубена MySQL връзка (`2006`)** | **Runtime (дълъг idle)** | Сървърът е затворил неактивния сокет (`wait_timeout`) | Рециклирай worker-а периодично или пресвържи преди партидата |

---

[⬅️ 06-97. PHP Async Workers & Queues Category Cheat Sheet: Пълно обобщение ...](06-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md) | [➡️ 06-99. PHP Async Workers & Queues Interview Q&A, Скрити Капани & Debugging](06-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 06-98. PHP Async Workers & Queues Common Errors, Edge Cases & Fixes (Каталог на грешките)
