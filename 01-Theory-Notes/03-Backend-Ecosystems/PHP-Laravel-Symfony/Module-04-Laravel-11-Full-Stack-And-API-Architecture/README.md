[⬅️ Предишна](../03-Databases-And-PDO/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../05-Async-Workers-And-Queues/05-00-Intro-To-Async-Workers-And-Queues.md)

---

# 🐘 Module 04 — HTTP, REST APIs & Input Validation (`PHP 8.3+`)

**Резюме:** Пълен практически справочник за изграждане на предвидими HTTP API услуги в **PHP 8.3+** върху стандартите **PSR-7**, **PSR-15**, **PSR-17**, **PSR-18** и **RFC 9457** (`application/problem+json`) — от middleware конвейер и строга JSON валидация до keyset пагинация, HMAC-SHA256 подписи, token-bucket rate limiting и безопасни retry политики с `Idempotency-Key`.

---

## Съдържание

| Тема | Теория & Капани (`-00`) | Syntax & Cheat Sheet (`-01`) |
| :--- | :--- | :--- |
| **04-00. Въведение** | [04-00-Intro-To-HTTP-APIs-And-Validation.md](04-00-Intro-To-HTTP-APIs-And-Validation.md) | — |
| **04-01. PSR-7 & PSR-15 Middleware** | [04-01-00-PSR-7-Requests-Responses-And-Middleware.md](04-01-00-PSR-7-Requests-Responses-And-Middleware.md) | [04-01-01-PSR-7-Requests-Responses-And-Middleware-CheatSheet.md](04-01-01-PSR-7-Requests-Responses-And-Middleware-CheatSheet.md) |
| **04-02. JSON Parsing & Input Validation** | [04-02-00-JSON-Parsing-And-Strict-Input-Validation.md](04-02-00-JSON-Parsing-And-Strict-Input-Validation.md) | [04-02-01-JSON-Parsing-And-Strict-Input-Validation-CheatSheet.md](04-02-01-JSON-Parsing-And-Strict-Input-Validation-CheatSheet.md) |
| **04-03. REST Status Codes, Cursors & RFC 9457** | [04-03-00-REST-Status-Codes-Pagination-And-Problem-Details.md](04-03-00-REST-Status-Codes-Pagination-And-Problem-Details.md) | [04-03-01-REST-Status-Codes-Pagination-And-Problem-Details-CheatSheet.md](04-03-01-REST-Status-Codes-Pagination-And-Problem-Details-CheatSheet.md) |
| **04-04. HMAC Verification & Rate Limiting** | [04-04-00-Authentication-HMAC-And-Rate-Limiting.md](04-04-00-Authentication-HMAC-And-Rate-Limiting.md) | [04-04-01-Authentication-HMAC-And-Rate-Limiting-CheatSheet.md](04-04-01-Authentication-HMAC-And-Rate-Limiting-CheatSheet.md) |
| **04-05. Outbound HTTP, Retries & Idempotency** | [04-05-00-Outbound-HTTP-Clients-Timeouts-And-Idempotency.md](04-05-00-Outbound-HTTP-Clients-Timeouts-And-Idempotency.md) | [04-05-01-Outbound-HTTP-Clients-Timeouts-And-Idempotency-CheatSheet.md](04-05-01-Outbound-HTTP-Clients-Timeouts-And-Idempotency-CheatSheet.md) |



| **04-96** | [PHP HTTP, REST APIs & Validation Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)](04-96-Performance-And-Optimizations.md) | HTTP пулове, PSR-7 стриймване, `ETag` / `304` и ранно отхвърляне на входа |
| **04-97** | [PHP HTTP, REST APIs & Validation Category Cheat Sheet: Пълно обобщение по категории & Библиотеки](04-97-Category-Cheat-Sheet.md) | HTTP методи и кодове, PSR-15 middleware, RFC 9457, HMAC и входни DTO класове |
| **04-98** | [PHP HTTP, REST APIs & Validation Common Errors, Edge Cases & Fixes (Каталог на грешките)](04-98-Common-Errors-And-Fixes.md) | PSR-7 неизменяемост, сурово тяло за HMAC, SSRF, `POST` retry и PSR-18 грешки |
| **04-99** | [PHP HTTP, REST APIs & Validation Interview Q&A, Скрити Капани & Debugging Techniques](04-99-Interview-QA-Traps-And-Debugging.md) | Top 6 Senior въпроса, `rewind()`, DNS rebinding, jitter и `curl` timing |

---

## Бърза проверка на примерите

```bash
vendor/bin/phpunit tests/PhpHttp
```

Всички тестове в модула работят изолирано без реална мрежа чрез `nyholm/psr7` и инжектирани часовници/sleeper функции.

---

[⬅️ Предишна](../03-Databases-And-PDO/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../05-Async-Workers-And-Queues/05-00-Intro-To-Async-Workers-And-Queues.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
