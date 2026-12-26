[⬅️ 06-05-01. Scheduled Jobs, Distributed Locks & Overlap Prevention CheatSheet](06-05-01-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention-CheatSheet.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md) | [➡️ 06-97. PHP Async Workers & Queues Category Cheat Sheet: Пълно обобщение ...](06-97-Category-Cheat-Sheet.md)

---

# 06-96. PHP Async Workers & Queues Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на най-честите грешки в производителността на **PHP 8.3+ фонови worker-и, опашки и планировчици** (конкурентен polling на Outbox таблицата със `SKIP LOCKED`, партидно публикуване и потвърждаване, празно въртене при празна опашка срещу backoff sleep и контрол на паметта в дългоживеещи CLI процеси), придружен с визуални блок-схеми.

## 🧭 Съдържание на темата
* [1. Оптимизация 1: Блокиращ `FOR UPDATE` върху Outbox срещу `FOR UPDATE SKIP LOCKED`](#1-оптимизация-1-блокиращ-for-update-върху-outbox-срещу-for-update-skip-locked)
* [2. Оптимизация 2: Агресивен `while (true)` polling без пауза срещу адаптивен backoff sleep](#2-оптимизация-2-агресивен-while-true-polling-без-пауза-срещу-адаптивен-backoff-sleep)
* [3. Оптимизация 3: Единичен запис по запис в Outbox relay срещу партидно извличане и маркиране](#3-оптимизация-3-единичен-запис-по-запис-в-outbox-relay-срещу-партидно-извличане-и-маркиране)
* [4. Оптимизация 4: Безкрайно живеещ PHP worker срещу контролирано рециклиране по памет и задачи](#4-оптимизация-4-безкрайно-живеещ-php-worker-срещу-контролирано-рециклиране-по-памет-и-задачи)

---

## 1. ОПТИМИЗАЦИЯ 1: БЛОКИРАЩ `FOR UPDATE` ВЪРХУ OUTBOX СРЕЩУ `FOR UPDATE SKIP LOCKED`

### Блок-схема на проблема и решението:
```text
❌ БАВЕН ПОДХОД (4 relay worker-а с обикновен FOR UPDATE):
   Worker 1 заключва редове 1..50
   Worker 2, 3 и 4 ВИСЯТ и чакат същите редове 1..50 (lock contention)!

✅ БЪРЗ ПОДХОД (FOR UPDATE SKIP LOCKED — паралелни партиди без чакане):
   Worker 1 взема редове 1..50
   Worker 2 прескача заключените и веднага взема редове 51..100!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО ПРИ ПОВЕЧЕ ОТ 1 RELAY ПРОЦЕС: Всички чакат едни и същи редове
$slowSql = <<<'SQL'
    SELECT id, topic, payload_json
    FROM outbox_messages
    WHERE published_at IS NULL AND next_attempt_at <= :now
    ORDER BY id ASC
    LIMIT 50
    FOR UPDATE
SQL;

// ✅ ПРАВИЛНО И ОПТИМИЗИРАНО: Всеки worker взема свободна партида без блокиране
$fastSql = <<<'SQL'
    SELECT id, topic, payload_json
    FROM outbox_messages
    WHERE published_at IS NULL AND next_attempt_at <= :now
    ORDER BY id ASC
    LIMIT 50
    FOR UPDATE SKIP LOCKED
SQL;
```
*   **Защо е по-добре:** При хоризонтално мащабиране на relay процесите `SKIP LOCKED` премахва опашките от чакащи транзакции и увеличава пропускателната способност линейно с броя worker-и.

---

## 2. ОПТИМИЗАЦИЯ 2: АГРЕСИВЕН `WHILE (TRUE)` POLLING БЕЗ ПАУЗА СРЕЩУ АДАПТИВЕН BACKOFF SLEEP

### Блок-схема на CPU натоварването:
```text
❌ БЕЗ ПАУЗА ПРИ ПРАЗНА ОПАШКА:
   1000 празни SELECT заявки/сек × 8 worker-а ──► 100% CPU на DB без нито едно съобщение!

✅ АДАПТИВЕН BACKOFF (50 ms -> 100 ms -> 200 ms -> таван 1000 ms, нулира се при работа):
   Има работа ──► 0 ms пауза (максимална скорост)
   Празна опашка ──► плавно удвояване на паузата до 1 s (почти 0% CPU)!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

$idleMs = 50;

while (!$shouldStop) {
    $processed = $worker->runBatch(50);
    if ($processed > 0) {
        $idleMs = 50;
        continue;
    }

    usleep($idleMs * 1000);
    $idleMs = min(1000, $idleMs * 2);
}
```
*   **Защо е по-добре:** Когато има натрупани задачи, worker-ът обработва партида след партида без забавяне; в тихите периоди не залива базата данни с празни заявки.

---

## 3. ОПТИМИЗАЦИЯ 3: ЕДИНИЧЕН ЗАПИС ПО ЗАПИС В OUTBOX RELAY СРЕЩУ ПАРТИДНО ИЗВЛИЧАНЕ И МАРКИРАНЕ

### Блок-схема на транзакциите:
```text
❌ ЕДИНИЧЕН РЕЖИМ (100 съобщения):
   100 × (BEGIN + SELECT LIMIT 1 + publish + UPDATE + COMMIT) = 400 DB round-trip-а!

✅ ПАРТИДЕН РЕЖИМ (Batch от 50 съобщения):
   2 × (SELECT LIMIT 50 SKIP LOCKED + publish + групов UPDATE WHERE id IN (...))!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

/** @param list<int> $publishedIds */
function markBatchPublished(\PDO $pdo, array $publishedIds, string $nowUtc): void
{
    if ($publishedIds === []) {
        return;
    }

    $placeholders = implode(', ', array_fill(0, count($publishedIds), '?'));
    $stmt = $pdo->prepare(
        "UPDATE outbox_messages SET published_at = ? WHERE id IN ({$placeholders})"
    );
    $stmt->execute([$nowUtc, ...$publishedIds]);
}
```
*   **Защо е по-добре:** Груповото маркиране на успешно публикуваните ID-та намалява броя `UPDATE` заявки и дисковите `fsync` операции десетки пъти.

---

## 4. ОПТИМИЗАЦИЯ 4: БЕЗКРАЙНО ЖИВЕЕЩ PHP WORKER СРЕЩУ КОНТРОЛИРАНО РЕЦИКЛИРАНЕ ПО ПАМЕТ И ЗАДАЧИ

### Блок-схема на жизнения цикъл:
```text
❌ БЕЗ ПРАГОВЕ ЗА РЕСТАРТ:
   Дни работа ──► фрагментирана RAM + остарели TCP/TLS сокети ──► внезапен OOM kill насред задача!

✅ ЧИСТ ИЗХОД МЕЖДУ ДВЕ ЗАДАЧИ (Supervisor autorestart=true):
   memory_get_usage(true) >= 256 MB ИЛИ jobs >= 1000 ИЛИ uptime >= 3600 s ──► exit(0)
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

function shouldRecycleWorker(
    int \$processedJobs,
    int \$startedAtUnix,
    int \$nowUnix,
    int \$memoryLimitBytes = 268_435_456,
): bool {
    return memory_get_usage(true) >= \$memoryLimitBytes
        || \$processedJobs >= 1000
        || (nowUnix - startedAtUnix) >= 3600;
}
```
*   **Защо е по-добре:** Рестартът се случва винаги след приключване на текущата задача, а Supervisor веднага вдига свеж процес с чиста памет и валидни връзки.

---

## 5. БЪРЗ ОДИТ НА ОПТИМИЗАЦИИТЕ В ASYNC WORKERS & QUEUES

| Сценарий | Бавен подход | Оптимизиран подход | Печалба |
| :--- | :--- | :--- | :--- |
| **Няколко Outbox relay процеса** | `SELECT ... FOR UPDATE` | `SELECT ... FOR UPDATE SKIP LOCKED` | Линейно мащабиране без блокиране |
| **Празна опашка в цикъл** | Непрекъснат `while (true)` | Адаптивен backoff (`50 ms` -> `1000 ms`) | Почти 0% CPU в покой |
| **Потвърждаване на Outbox** | `UPDATE` за всяко съобщение поотделно | Групов `UPDATE ... WHERE id IN (...)` | Десетки пъти по-малко DB round-trip-и |
| **Дългоживеещ CLI worker** | Без лимит за памет/време | `exit(0)` при праг + Supervisor `autorestart` | Нула OOM убийства насред задача |
| **Повторни опити при срив** | Фиксирана пауза без jitter | Експоненциален backoff + jitter | Няма retry storm след възстановяване |
| **Частичен индекс за Outbox** | Пълен индекс по цялата таблица | `WHERE published_at IS NULL` индекс | Малък и бърз работен индекс |

---

[⬅️ 06-05-01. Scheduled Jobs, Distributed Locks & Overlap Prevention CheatSheet](06-05-01-Scheduled-Jobs-Distributed-Locks-And-Overlap-Prevention-CheatSheet.md) | [📂 Назад към 🐘 Module 06: Async Workers, Queues & Production Reliability Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 06 — Async Workers, Queues & Production Reliability](README.md) | [➡️ 06-97. PHP Async Workers & Queues Category Cheat Sheet: Пълно обобщение ...](06-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 06-96. PHP Async Workers & Queues Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
