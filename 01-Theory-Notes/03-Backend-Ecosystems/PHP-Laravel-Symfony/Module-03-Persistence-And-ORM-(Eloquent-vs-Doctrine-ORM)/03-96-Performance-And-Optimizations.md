[⬅️ 03-05-01. Doctrine ORM & UnitOfWork CheatSheet](03-05-01-Doctrine-ORM-And-UnitOfWork-CheatSheet.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md) | [➡️ 03-97. PHP Persistence & ORM Category Cheat Sheet: Пълно обобщение ...](03-97-Category-Cheat-Sheet.md)

---

# 03-96. PHP Persistence & ORM Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на най-честите грешки в производителността на **PHP 8.3+**, **PDO**, **Eloquent** и **Doctrine ORM** (N+1 заявки, `fetchAll()` срещу поточно четене с генератори, `OFFSET` срещу keyset пагинация и масови записи / `UnitOfWork` памет), придружен с визуални блок-схеми.

## 🧭 Съдържание на темата
* [1. Оптимизация 1: N+1 заявки в цикъл срещу Eager Loading (`with()` / `JOIN FETCH`)](#1-оптимизация-1-n1-заявки-в-цикъл-срещу-eager-loading-with--join-fetch)
* [2. Оптимизация 2: `fetchAll()` в масив срещу поточно четене с `yield` (RAM памет)](#2-оптимизация-2-fetchall-в-масив-срещу-поточно-четене-с-yield-ram-памет)
* [3. Оптимизация 3: `OFFSET` пагинация срещу Keyset (Cursor) пагинация (O(N) срещу O(log N))](#3-оптимизация-3-offset-пагинация-срещу-keyset-cursor-пагинация-on-срещу-olog-n)
* [4. Оптимизация 4: Единични `INSERT`/`flush()` в цикъл срещу партидни записи и `clear()`](#4-оптимизация-4-единични-insertflush-в-цикъл-срещу-партидни-записи-и-clear)

---

## 1. ОПТИМИЗАЦИЯ 1: N+1 ЗАЯВКИ В ЦИКЪЛ СРЕЩУ EAGER LOADING (`WITH()` / `JOIN FETCH`)

### Блок-схема на проблема и решението:
```text
❌ БАВЕН ПОДХОД (Lazy Loading в foreach цикъл за 500 поръчки):
   Заявка 1:     SELECT * FROM orders LIMIT 500
   Заявки 2..501: SELECT * FROM customers WHERE id = ? (500 отделни мрежови round-trip-а!)

✅ БЪРЗ ПОДХОД (Eager Loading — 2 заявки общо):
   Заявка 1: SELECT * FROM orders LIMIT 500
   Заявка 2: SELECT * FROM customers WHERE id IN (1, 2, ..., 500)
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО И БАВНО: Всяка итерация пуска нова SQL заявка за клиента
function formatOrdersSlow(iterable $orders): array
{
    $lines = [];
    foreach ($orders as $order) {
        $lines[] = sprintf('#%d — %s', $order->id, $order->customer->email);
    }
    return $lines;
}

// ✅ ПРАВИЛНО И ОПТИМИЗИРАНО: Предварително зареждане на релацията (Eloquent)
$orders = Order::query()
    ->with('customer:id,email')
    ->limit(500)
    ->get(['id', 'customer_id']);
```
*   **Защо е по-добре:** Мрежовото закъснение (*round-trip latency*) към базата данни доминира при стотици малки заявки. Предварителното зареждане с `with()` или `JOIN FETCH` в DQL свежда броя заявки от N + 1 до константните 1–2 заявки.

---

## 2. ОПТИМИЗАЦИЯ 2: `FETCHALL()` В МАСИВ СРЕЩУ ПОТОЧНО ЧЕТЕНЕ С `YIELD` (RAM ПАМЕТ)

### Блок-схема на паметта:
```text
❌ БАВЕН ЗА ПАМЕТТА (fetchAll върху 1 000 000 реда):
   $stmt->fetchAll() ──► Държи ВСИЧКИ 1 000 000 асоциативни масива в RAM (~800 MB -> memory_limit!)

✅ ОПТИМИЗИРАН ЗА ПАМЕТТА (PHP Generator с yield — ред по ред):
   while ($row = $stmt->fetch()) { yield $row; } ──► В RAM стои САМО 1 ред в даден момент!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО ПРИ ГОЛЕМИ ЕКСПОРТИ: Зарежда целия резултат наведнъж в паметта
function loadAllRowsSlow(\PDO $pdo): array
{
    return $pdo->query('SELECT id, total_cents FROM orders')->fetchAll(\PDO::FETCH_ASSOC);
}

// ✅ ПРАВИЛНО: Поточно четене чрез Generator без натрупване на масив
/** @return \Generator<int, array{id: int, total_cents: int}> */
function streamRowsFast(\PDO $pdo): \Generator
{
    $stmt = $pdo->query('SELECT id, total_cents FROM orders');
    while (($row = $stmt->fetch(\PDO::FETCH_ASSOC)) !== false) {
        yield $row;
    }
}
```
*   **Защо е по-добре:** При CSV експорти и CLI отчети генераторът поддържа почти константна консумация на RAM вместо да удари `memory_limit` на PHP процеса.

---

## 3. ОПТИМИЗАЦИЯ 3: `OFFSET` ПАГИНАЦИЯ СРЕЩУ KEYSET (CURSOR) ПАГИНАЦИЯ (O(N) СРЕЩУ O(LOG N))

### Блок-схема на проблема и решението:
```text
❌ БАВЕН ПОДХОД (OFFSET 200000 LIMIT 50):
   DB чете и изхвърля първите 200 000 реда, преди да върне следващите 50!

✅ БЪРЗ ПОДХОД (Keyset по индекс (created_at, id)):
   WHERE (created_at, id) < (:lastCreatedAt, :lastId)
   ORDER BY created_at DESC, id DESC LIMIT 50 ──► Директен скок в B-Tree индекса!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

// ❌ БАВНО НА ДЪЛБОКИ СТРАНИЦИ
$slow = $pdo->prepare('SELECT id, total_cents FROM orders ORDER BY id DESC LIMIT 50 OFFSET :offset');

// ✅ БЪРЗО И СТАБИЛНО: Keyset по последно видяното id
$fast = $pdo->prepare(
    'SELECT id, total_cents FROM orders WHERE id < :cursor ORDER BY id DESC LIMIT 50'
);
$fast->bindValue(':cursor', $lastSeenId, \PDO::PARAM_INT);
$fast->execute();
```
*   **Защо е по-добре:** Keyset пагинацията използва директно B-Tree индекса и не пропуска или дублира редове, когато между две страници постъпват нови записи.

---

## 4. ОПТИМИЗАЦИЯ 4: ЕДИНИЧНИ `INSERT`/`FLUSH()` В ЦИКЪЛ СРЕЩУ ПАРТИДНИ ЗАПИСИ И `CLEAR()`

### Блок-схема на паметта в `UnitOfWork`:
```text
❌ СТАНДАРТЕН ЦИКЪЛ (100 000 entity-та в Doctrine EntityManager):
   persist(\$e) + flush() на всяка стъпка ──► 100 000 транзакции + identity map расте безкрайно!

✅ ПАРТИДНА ОБРАБОТКА (Batch от 250 записа + flush() + clear()):
   persist(\$e) × 250 ──► flush() (1 транзакция) ──► clear() (освобождава identity map!)
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

// ✅ ОПТИМИЗИРАНО: Партиден запис и изчистване на UnitOfWork
\$batchSize = 250;
\$i = 0;

foreach (items as item) {
    em->persist(item);
    if ((++\(i \%\)batchSize) === 0) {
        \(em->flush();\)em->clear();
    }
}
\(em->flush();\)em->clear();
```
*   **Защо е по-добре:** Намалява броя commit операции стотици пъти и не позволява на `UnitOfWork` да задържи всички обработени обекти в RAM.

---

## 5. БЪРЗ ОДИТ НА ОПТИМИЗАЦИИТЕ В PERSISTENCE & ORM

| Сценарий | Бавен подход | Оптимизиран подход | Печалба |
| :--- | :--- | :--- | :--- |
| **Четене на релации в списък** | Lazy loading в `foreach` | `with()` / `JOIN FETCH` | От $N + 1$ на 1–2 SQL заявки |
| **Голям експорт от БД** | `$stmt->fetchAll()` | `Generator` с `yield` | Почти константна RAM памет |
| **Дълбока пагинация** | `LIMIT 50 OFFSET 200000` | Keyset `WHERE id < :cursor` | Стабилен B-Tree lookup $O(\log N)$ |
| **Масов импорт в Doctrine** | `flush()` на всеки ред | Batch `flush()` + `clear()` | Десетки пъти по-бързо и без утечка на RAM |
| **Повторни prepared заявки** | `prepare()` вътре в цикъла | `prepare()` веднъж преди цикъла | Един parse/plan за целия цикъл |
| **Четене само за дисплей (ORM)** | Пълна хидратация на entity-та | `HYDRATE_ARRAY` / DTO проекция | По-малко CPU и памет за проксита |

---

[⬅️ 03-05-01. Doctrine ORM & UnitOfWork CheatSheet](03-05-01-Doctrine-ORM-And-UnitOfWork-CheatSheet.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md) | [➡️ 03-97. PHP Persistence & ORM Category Cheat Sheet: Пълно обобщение ...](03-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 03-96. PHP Persistence & ORM Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
