[⬅️ 10-97. High-Concurrency Runtimes & Resilience Category Cheat Sheet](10-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-99. High-Concurrency Runtimes & Resilience Interview Q&A & Debugging](10-99-Interview-QA-Traps-And-Debugging.md)

---

# 10-98. High-Concurrency Runtimes, API Gateways & Resilience Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Диагностика и конкретни решения за най-честите дефекти при дългоживеещи PHP процеси, rate limiting зад reverse proxy, retry логика и бекъпи.

## 🧭 Съдържание на темата
* [1. Изтичане на потребителски данни между заявки в worker mode](#1-изтичане-на-потребителски-данни-между-заявки-в-worker-mode)
* [2. Rate limit по `REMOTE_ADDR` зад load balancer (всички клиенти в един bucket)](#2-rate-limit-по-remote_addr-зад-load-balancer-всички-клиенти-в-един-bucket)
* [3. Автоматично повторение на неидемпотентен `POST` при read timeout](#3-автоматично-повторение-на-неидемпотентен-post-при-read-timeout)
* [4. Бекъпи в същия акаунт/регион без периодичен restore тест](#4-бекъпи-в-същия-акаунтрегион-без-периодичен-restore-тест)

---

## 1. ИЗТИЧАНЕ НА ПОТРЕБИТЕЛСКИ ДАННИ МЕЖДУ ЗАЯВКИ В WORKER MODE

*   **Симптом:** Под натоварване потребител B временно вижда езика, `tenant_id` или кеширан обект от предишната заявка на потребител A.
*   **Фикс:** Премахни `static` кешовете в методите и глобалните singleton-и със заявково състояние; имплементирай `ResettableInterface` за всяка услуга с контекст и извиквай `resetAll()` в `finally` блока на worker-а.

---

## 2. RATE LIMIT ПО `REMOTE_ADDR` ЗАД LOAD BALANCER (ВСИЧКИ КЛИЕНТИ В ЕДИН BUCKET)

*   **Симптом:** Един активен потребител изчерпва лимита и блокира целия сайт с `429 Too Many Requests`, защото `REMOTE_ADDR` е вътрешният IP адрес на проксито.
*   **Фикс:** Конфигурирай списък от доверени проксита (*trusted proxies*), извличай клиентския IP от `X-Forwarded-For` само когато заявката идва от доверен proxy CIDR, а за автентикирани маршрути ограничавай по `tenant_id` или `api_key_id`.

---

## 3. АВТОМАТИЧНО ПОВТОРЕНИЕ НА НЕИДЕМПОТЕНТЕН `POST` ПРИ READ TIMEOUT

*   **Симптом:** При кратко забавяне от платежен доставчик клиентът получава две идентични таксувания.
*   **Фикс:** Повтаряй `POST` заявки единствено когато изпращаш стабилен `Idempotency-Key`, генериран веднъж преди първия опит и запазен при операцията.

---

## 4. БЕКЪПИ В СЪЩИЯ АКАУНТ/РЕГИОН БЕЗ ПЕРИОДИЧЕН RESTORE ТЕСТ

*   **Симптом:** При инцидент се оказва, че WAL архивът има липсващ сегмент и PITR спира часове преди аварията.
*   **Фикс:** Съхранявай архивите в отделно object storage хранилище с object lock / versioning, следи метриката за възрастта на последния успешно архивиран WAL сегмент и автоматизирай седмично пробно възстановяване.

---

[⬅️ 10-97. High-Concurrency Runtimes & Resilience Category Cheat Sheet](10-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-99. High-Concurrency Runtimes & Resilience Interview Q&A & Debugging](10-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 10-98. High-Concurrency Runtimes, API Gateways & Resilience Common Errors, Edge Cases & Fixes (Каталог на грешките)
