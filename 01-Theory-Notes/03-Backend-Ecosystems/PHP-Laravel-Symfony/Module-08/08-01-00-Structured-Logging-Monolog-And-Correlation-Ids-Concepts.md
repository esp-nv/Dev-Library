[⬅️ 08-00. Module 08 Overview: Observability, Caching & Performance Profiling](08-00-Observability-Caching-And-Performance-Profiling-Overview.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-01-01. Structured Logging, Monolog & Correlation IDs CheatSheet](08-01-01-Structured-Logging-Monolog-And-Correlation-Ids-CheatSheet.md)

---

# 08-01-00. Structured Logging, Monolog & Correlation IDs: Концепции

**Цел:** Проектиране на машинно четими логове с **Monolog 3**, проследяване на една заявка през HTTP, опашки и външни API-та чрез `X-Request-Id` и защита от изтичане на тайни и лични данни.

## 1. Свободен текст срещу структуриран JSON лог

| Критерий | Свободен текст (`LineFormatter`) | Структуриран JSON (`JsonFormatter`) |
| :--- | :--- | :--- |
| **Търсене по поле** | Чупливи регулярни изрази | Директно филтриране (`event = "payment.failed"`) |
| **Многоредови stack trace-ове** | Разбиват записа на десетки редове | Целият контекст стои в един атомарен JSON ред |
| **Агрегация и алерти** | Трудна и бавна | Моментално броене по `error_code` или `tenant_id` |

## 2. Път на корелационния идентификатор (`X-Request-Id`)

```text
Клиент / API Gateway
   │  X-Request-Id (приема се само валиден ASCII токен <= 64 символа; иначе нов UUIDv7)
   ▼
HTTP Middleware
   ├── добавя request_id в Monolog processor (влиза във всеки лог на заявката)
   ├── предава X-Request-Id към изходящите HTTP заявки и Outbox метаданните
   └── връща X-Request-Id в HTTP отговора (клиентът го цитира при поддръжка)
```

## 3. Семантика на нивата на логване (PSR-3)
* **`Debug`:** Детайлна диагностика; изключено по подразбиране в продукция.
* **`Info`:** Нормални бизнес събития с нисък обем (`order.created`, `invoice.issued`).
* **`Warning`:** Възстановимо отклонение (`payment_gateway.retry`, `cache.fallback_to_db`).
* **`Error`:** Неуспешна операция за конкретна заявка или задача, изискваща внимание.
* **`Critical` / `Alert`:** Недостъпна основна зависимост или повреда на критичен процес.

## 4. Защита на входа и данните
1. **Валидирай входящия `X-Request-Id`:** Никога не записвай произволен низ от заглавка без проверка на дължина и допустими символи (`^[A-Za-z0-9._-]{8,64}$`), за да избегнеш log injection и огромни полета.
2. **Маскирай рекурсивно чувствителните ключове:** `password`, `authorization`, `cookie`, `set-cookie`, `token`, `secret`, `api_key`, `iban` и номера на карти се подменят с `[REDACTED]` в централен processor.

---

[⬅️ 08-00. Module 08 Overview: Observability, Caching & Performance Profiling](08-00-Observability-Caching-And-Performance-Profiling-Overview.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-01-01. Structured Logging, Monolog & Correlation IDs CheatSheet](08-01-01-Structured-Logging-Monolog-And-Correlation-Ids-CheatSheet.md)

© 2026 Dev-Library / 08-01-00. Structured Logging, Monolog & Correlation IDs: Концепции
