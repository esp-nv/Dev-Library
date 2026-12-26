[⬅️ 11-00. Module 11 Overview: Distributed Systems, Event-Driven Architecture & Multi-Tenancy](11-00-Distributed-Systems-EDA-And-Multi-Tenancy-Overview.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-01-01. Idempotency-Key Протокол CheatSheet](11-01-01-Idempotency-Key-Protocol-CheatSheet.md)

---

# 11-01-00. Idempotency-Key Протокол и Дедупликация на Заявки: Концепции

**Цел:** Гарантиране, че повторно изпратена променяща заявка (`POST` / `PATCH`) със същия **`Idempotency-Key`** се изпълнява веднъж и връща идентичен HTTP отговор, без да допуска паралелно двойно изпълнение или тиха подмяна на тялото.

## 1. Машина на състоянията за `(tenant_id, idempotency_key)`

```text
Няма запис ──► INSERT (status = in_progress, request_hash)
                  │
                  ├── Успех ──► UPDATE (status = completed, status_code, response_body)
                  │                │
                  │                └── Повторна заявка със същия hash ──► връща запазения отговор
                  │                └── Повторна заявка с различен hash ──► 422 Unprocessable Entity
                  │
                  └── Паралелна заявка докато status = in_progress ──► 409 Conflict (Retry-After: 1)
```

## 2. Матрица на случаите при повторен вход

| Състояние в БД | Съвпада ли `request_hash` | HTTP отговор | Поведение |
| :--- | :--- | :--- | :--- |
| **Липсва запис** | — | Изпълнява операцията | Атомарно вмъква `in_progress` чрез `UNIQUE (tenant_id, idempotency_key)` |
| **`in_progress`** | Да | `409 Conflict` + `Retry-After: 1` | Първата заявка още работи; клиентът повтаря след секунда |
| **`completed`** | Да | Запазеният статус и тяло | Добавя заглавка `Idempotent-Replayed: true`, без ново изпълнение |
| **Което и да е** | Не | `422 Unprocessable Entity` | Същият ключ е използван с различни параметри |

## 3. Защо обхватът включва `tenant_id` (и маршрута)
* Ако ключът е глобално уникален без `tenant_id`, един клиент може случайно или умишлено да блокира ключ на друг наемател.
* Нормализирането на JSON тялото (или хеширане на метода + пътя + канонизирания payload) гарантира, че повторното използване на ключ за друга сума или друг получател се хваща веднага.

---

[⬅️ 11-00. Module 11 Overview: Distributed Systems, Event-Driven Architecture & Multi-Tenancy](11-00-Distributed-Systems-EDA-And-Multi-Tenancy-Overview.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-01-01. Idempotency-Key Протокол CheatSheet](11-01-01-Idempotency-Key-Protocol-CheatSheet.md)

© 2026 Dev-Library / 11-01-00. Idempotency-Key Протокол и Дедупликация на Заявки: Концепции
