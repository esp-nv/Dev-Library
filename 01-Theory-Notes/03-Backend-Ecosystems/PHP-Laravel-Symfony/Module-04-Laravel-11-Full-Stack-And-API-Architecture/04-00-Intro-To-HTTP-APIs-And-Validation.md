[⬅️ Предишна](../03-Databases-And-PDO/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-01-00-PSR-7-Requests-Responses-And-Middleware.md)

---

# 🐘 04-00. Въведение в HTTP, REST API & Валидация на входа (`PHP 8.3+`)

**Резюме:** Как да проектирате предвидими HTTP API услуги в **PHP 8.3+** върху стандартите **PSR-7** (immutable HTTP съобщения), **PSR-15** (middleware конвейер) и **RFC 9457** (`application/problem+json`), без да смесвате транспортния слой с домейн логиката.

---

## 1. Пътят на една HTTP заявка

```text
HTTP Request ─► PSR-15 Middleware (Request-ID, Auth, Rate Limit, Error Handler)
                     │
                     ▼
             Входна валидация & DTO (стриктни типове, граници, JSON_THROW_ON_ERROR)
                     │
                     ▼
             Домейн услуга / Repository (PDO, транзакции, домейн изключения)
                     │
                     ▼
             PSR-7 Response (200/201/204 JSON или 4xx/5xx RFC 9457 Problem Details)
```

---

## 2. Пътна карта на Module 04

1. **`04-01` — PSR-7 Requests, Responses & PSR-15 Middleware:** Работа с неизменяеми (`immutable`) обекти, корелационен `X-Request-Id` и централизирано превръщане на изключения в HTTP отговори.
2. **`04-02` — JSON Parsing & Strict Input Validation:** Безопасно декодиране с `JSON_THROW_ON_ERROR`, валидация към `readonly` DTO и събиране на грешки по полета (`422 Unprocessable Content`).
3. **`04-03` — REST Status Codes, Pagination & RFC 9457 Errors:** Коректен избор между `400`, `401`, `403`, `404`, `409` и `422`, keyset пагинация с курсор и единен формат `application/problem+json`.
4. **`04-04` — Authentication, JWT/HMAC Verification & Rate Limiting:** Проверка на подписи с `hash_equals()`, защита от replay и token-bucket / sliding-window лимитиране.
5. **`04-05` — Outbound HTTP Clients, Timeouts & Idempotency Keys:** Конфигуриране на connect/total таймаути, ограничени retry опити за идемпотентни методи и `Idempotency-Key` при `POST` плащания/поръчки.

---

## 3. Базови правила на границата на API

* **Не вярвайте на `Content-Type` и суровия JSON:** Винаги декодирайте с `JSON_THROW_ON_ERROR`, ограничете дълбочината (`depth: 32`) и проверявайте дали коренът е JSON обект, преди да достъпите ключовете.
* **Разделяйте грешките по причина:** Синтактично счупен JSON връща `400 Bad Request`, валиден JSON с липсващо или невалидно поле връща `422 Unprocessable Content`, а конфликт с уникален индекс (`UniqueConstraintViolation` от Module 03) връща `409 Conflict`.
* **Никога не връщайте stack trace или SQLSTATE в HTTP отговора:** Логвайте пълното изключение с `request_id`, а към клиента връщайте кратък, стабилен `type`/`code` идентификатор.

---

[⬅️ Предишна](../03-Databases-And-PDO/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-01-00-PSR-7-Requests-Responses-And-Middleware.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
