[⬅️ 08-97. PHP Observability, Caching & Profiling Category Cheat Sheet](08-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-99. PHP Observability, Caching & Profiling Interview Q&A & Debugging](08-99-Interview-QA-Traps-And-Debugging.md)

---

# 08-98. PHP Observability, Caching & Profiling Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Диагностика и конкретни решения за най-честите оперативни грешки при метрики, логове, Redis кеширане и продукционно профилиране.

## 🧭 Съдържание на темата
* [1. Взрив на кардиналността в метриките (`user_id`, `order_id`, суров URL)](#1-взрив-на-кардиналността-в-метриките-user_id-order_id-суров-url)
* [2. Изтичане на токени и лични данни в логовете](#2-изтичане-на-токени-и-лични-данни-в-логовете)
* [3. Блокиране на Redis с `KEYS *` и липса на `maxmemory-policy`](#3-блокиране-на-redis-с-keys--и-липса-на-maxmemory-policy)
* [4. Проверка на зависимости вътре в `/health/live`](#4-проверка-на-зависимости-вътре-в-healthlive)

---

## 1. ВЗРИВ НА КАРДИНАЛНОСТТА В МЕТРИКИТЕ (`USER_ID`, `ORDER_ID`, СУРОВ URL)

*   **Симптом:** Prometheus / collector рязко вдига RAM и започва да изпуска scrape-ове.
*   **Причина:** Неограничени стойности като `/orders/918273` или `user_id` са подадени като етикети (*labels*).
*   **Фикс:** Използвай шаблона на маршрута (`/orders/{id}`), HTTP метода (`GET`, `POST`) и класа на статуса (`2xx`, `4xx`, `5xx`). Дръж `request_id` и `order_id` само в логовете и trace атрибутите.

---

## 2. ИЗТИЧАНЕ НА ТОКЕНИ И ЛИЧНИ ДАННИ В ЛОГОВЕТЕ

*   **Симптом:** Пълни `Authorization: Bearer ...` заглавки, пароли или платежни данни попадат в централизираната система за логове.
*   **Фикс:** Не логвай сурови масиви `$_POST` / `getHeaders()`. Логвай изрично избрани полета и прилагай централен Monolog processor за маскиране на чувствителни ключове.

---

## 3. БЛОКИРАНЕ НА REDIS С `KEYS *` И ЛИПСА НА `MAXMEMORY-POLICY`

| Грешка | Последствие в продукция | Фикс |
| :--- | :--- | :--- |
| **`KEYS catalog:*`** | Спира всички клиенти на еднонишковия Redis докато обходи цялото пространство | Ползвай `SCAN` с `COUNT 200` или версионирани ключове |
| **Смесване на кеш и опашки в един Redis с `allkeys-lru`** | При натиск върху паметта Redis изтрива задачи от опашката | Раздели кеша (`allkeys-lru`) от опашките/lock-овете (`noeviction`) |
| **Xdebug включен в продукционен контейнер** | Силен спад на пропускателната способност и висока латентност | Дръж Xdebug само в dev stage; в prod ползвай sampling profiler |

---

## 4. ПРОВЕРКА НА ЗАВИСИМОСТИ ВЪТРЕ В `/HEALTH/LIVE`

*   **Симптом:** Кратко забавяне на PostgreSQL кара Kubernetes да рестартира всички PHP pod-ове едновременно (cascading failure).
*   **Фикс:** Дръж `/health/live` напълно независим от външни мрежови услуги, а проверката на БД и Redis премести в `/health/ready`.

---

[⬅️ 08-97. PHP Observability, Caching & Profiling Category Cheat Sheet](08-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-99. PHP Observability, Caching & Profiling Interview Q&A & Debugging](08-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 08-98. PHP Observability, Caching & Profiling Common Errors, Edge Cases & Fixes (Каталог на грешките)
