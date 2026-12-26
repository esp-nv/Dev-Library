[⬅️ 11-97. Distributed Systems, EDA & Multi-Tenancy Category Cheat Sheet](11-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-99. Distributed Systems, EDA & Multi-Tenancy Interview Q&A & Debugging](11-99-Interview-QA-Traps-And-Debugging.md)

---

# 11-98. Distributed Systems, EDA & Multi-Tenancy Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Бърза диагностика и корекции за най-опасните грешки при multi-tenancy в PostgreSQL, неидемпотентни Saga компенсации, *poison* съобщения и грешно подредени събития.

## 🧭 Съдържание на темата
* [1. Липсващ `SET LOCAL app.tenant_id` във фонов worker или cron задача](#1-липсващ-set-local-app-tenant_id-във-фонов-worker-или-cron-задача)
* [2. Неидемпотентна Saga компенсация (двоен refund при retry)](#2-неидемпотентна-saga-компенсация-двоен-refund-при-retry)
* [3. Poison event, който блокира опашката в безкраен цикъл](#3-poison-event-който-блокира-опашката-в-безкраен-цикъл)
* [4. Запис на `processed_events` извън транзакцията на проекцията](#4-запис-на-processed_events-извън-транзакцията-на-проекцията)

---

## 1. ЛИПСВАЩ `SET LOCAL APP.TENANT_ID` ВЪВ ФОНОВ WORKER ИЛИ CRON ЗАДАЧА

*   **Симптом:** HTTP заявките работят нормално, но асинхронният consumer връща 0 реда или хвърля RLS violation при `INSERT`.
*   **Фикс:** Предавай `tenant_id` в плика на всяко съобщение и изпълнявай handler-а през `TenantTransactionRunner::run($envelope->tenantId, ...)` с `set_config('app.tenant_id', ..., true)`.

---

## 2. НЕИДЕМПОТЕНТНА SAGA КОМПЕНСАЦИЯ (ДВОЕН REFUND ПРИ RETRY)

*   **Симптом:** Компенсиращата стъпка за връщане на сума хвърля timeout след като платежният доставчик вече е приел операцията; при retry клиентът получава две възстановявания.
*   **Фикс:** Изпращай детерминиран ключ `saga:{saga_id}:comp:{step_name}` към външното API и пази статуса на всяка компенсация в таблицата на Saga-та.

---

## 3. POISON EVENT, КОЙТО БЛОКИРА ОПАШКАТА В БЕЗКРАЕН ЦИКЪЛ

*   **Симптом:** Повредено съобщение с невалиден JSON или неподдържана `schema_version` хвърля грешка при всяко четене и спира обработката на валидните съобщения след него.
*   **Фикс:** Разделяй детерминираните грешки на схемата от временните мрежови грешки; при невалиден payload насочвай съобщението директно към Dead-Letter Queue (DLQ) с `event_id`, причина и alert.

---

## 4. ЗАПИС НА `PROCESSED_EVENTS` ИЗВЪН ТРАНЗАКЦИЯТА НА ПРОЕКЦИЯТА

*   **Симптом:** Процесът спира между отбелязването на `event_id` като обработен и обновяването на `order_read_model`, при което поръчката завинаги остава със стар статус.
*   **Фикс:** Дръж `INSERT INTO processed_events` и `INSERT/UPDATE` върху таблицата на проекцията в една и съща PostgreSQL транзакция.

---

[⬅️ 11-97. Distributed Systems, EDA & Multi-Tenancy Category Cheat Sheet](11-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-99. Distributed Systems, EDA & Multi-Tenancy Interview Q&A & Debugging](11-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 11-98. Distributed Systems, EDA & Multi-Tenancy Common Errors, Edge Cases & Fixes (Каталог на грешките)
