[⬅️ 03-98. PHP Persistence & ORM Common Errors, Edge Cases & Fixes](03-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md)

---

# 03-99. PHP Persistence & ORM Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Подготовка за технически интервюта по PHP Persistence & ORM (**PDO**, **Eloquent**, **Doctrine ORM**, транзакции и индекси), критични подводни камъни и практическо дебъгване на SQL заявки и памет.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани (`ATTR_EMULATE_PREPARES`, DDL auto-commit в MySQL, Detached entities)](#2-скрити-капани-attr_emulate_prepares-ddl-auto-commit-в-mysql-detached-entities)
* [3. Debugging & Profiling Techniques (`EXPLAIN ANALYZE`, query logging, `memory_get_peak_usage`)](#3-debugging--profiling-techniques-explain-analyze-query-logging-memory_get_peak_usage)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Каква е архитектурната разлика между **Active Record (Eloquent)** и **Data Mapper (Doctrine ORM)**?“*
   * **Отговор:** При **Active Record** самият модел познава таблицата си и притежава методи като `save()` и `delete()`, което ускорява CRUD разработката, но смесва домейн логиката с базата. При **Data Mapper** домейн обектите са чисти PHP класове, а `EntityManager` и `UnitOfWork` управляват проследяването на промените и SQL заявките отделно.

2. **Въпрос:** *„Как работи **Unit of Work** в Doctrine ORM?“*
   * **Отговор:** Пази карта на заредените обекти (*identity map*) и оригиналните им стойности (*snapshot*). При `flush()` изчислява разликите (*changeset*), подрежда заявките според външните ключове и ги изпълнява в една транзакция.

3. **Въпрос:** *„Кога избираме оптимистично (`#[ORM\Version]`) и кога песимистично (`SELECT ... FOR UPDATE`) заключване?“*
   * **Отговор:** Оптимистичното не държи DB lock по време на потребителска редакция и хваща конфликт чак при `UPDATE ... WHERE version = :v`. Песимистичното е за кратки критични операции с чести сблъсъци, като приспадане на наличност или баланс.

4. **Въпрос:** *„Защо съставният индекс `(tenant_id, created_at, id)` не винаги помага при заявка само по `created_at`?“*
   * **Отговор:** B-Tree индексът се подрежда отляво надясно (*leftmost prefix rule*). Без равенство или диапазон по водещата колона `tenant_id` планировчикът често избира пълно сканиране на таблицата.

5. **Въпрос:** *„Как предотвратяваме deadlock при едновременно заключване на две сметки?“*
   * **Отговор:** Всички транзакции заключват редовете в еднакъв глобален ред (напр. сортирани по `id ASC` преди `SELECT ... FOR UPDATE`), плюс кратък retry при `SQLSTATE 40001`.

6. **Въпрос:** *„Какво прави `PDO::ATTR_EMULATE_PREPARES => false`?“*
   * **Отговор:** Изключва сглобяването на SQL низа в PHP клиента и изпраща шаблона и параметрите отделно към сървъра на базата данни, като запазва и нативните типове на колоните.

---

## 2. СКРИТИ КАПАНИ (`ATTR_EMULATE_PREPARES`, DDL AUTO-COMMIT В MYSQL, DETACHED ENTITIES)

1. **DDL заявките в MySQL правят имплицитен `COMMIT`:**
   * Изпълнението на `CREATE TABLE` или `ALTER TABLE` вътре в транзакция в MySQL прекратява текущата транзакция и прави последващия `rollBack()` безсилен (за разлика от PostgreSQL).
2. **Сериализирано Doctrine entity в опашка (Detached entity):**
   * Ако подадеш цяло entity в асинхронно съобщение, при изпълнение във worker-а то е откъснато от текущия `EntityManager` и може да е остаряло. Подавай само скаларния `id` и го презареждай.
3. **Скрити `SELECT`-и при `toArray()` / JSON сериализация:**
   * Достъпът до незаредена релация в ресурс или DTO тихо стартира N+1 заявки. В локална среда включи строг режим (напр. `Model::preventLazyLoading(!app()->isProduction())` в Eloquent).

---

## 3. DEBUGGING & PROFILING TECHNIQUES (`EXPLAIN ANALYZE`, QUERY LOGGING, `MEMORY_GET_PEAK_USAGE`)

*   **Проверка на реалния план на изпълнение:**
    ```sql
    EXPLAIN (ANALYZE, BUFFERS)
    SELECT id, total_cents
    FROM orders
    WHERE customer_id = 42
    ORDER BY id DESC
    LIMIT 50;
    ```
    Търси `Seq Scan` върху големи таблици, голяма разлика между очаквани и реални редове и `Sort Method: external merge Disk`.
*   **Измерване на пиковата памет при партидни скриптове:**
    ```php
    <?php

    declare(strict_types=1);

    \$peakMb = memory_get_peak_usage(true) / 1024 / 1024;
    fwrite(STDERR, sprintf("Пикова RAM: %.2f MB\n", \$peakMb));
    ```
*   **Валидация на ORM mapping и миграции преди deploy:**
    ```bash
    bin/console doctrine:schema:validate
    vendor/bin/phpunit tests/PhpDatabase
    ```

---

[⬅️ 03-98. PHP Persistence & ORM Common Errors, Edge Cases & Fixes](03-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 03: Persistence & ORM Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 03 — Persistence & ORM](README.md)

© 2026 Dev-Library / 03-99. PHP Persistence & ORM Interview Q&A, Скрити Капани & Debugging Techniques
