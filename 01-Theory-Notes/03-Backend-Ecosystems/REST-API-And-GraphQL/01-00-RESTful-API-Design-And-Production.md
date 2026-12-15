[⬅️ Предишна](00-00-REST-And-GraphQL-Intro.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-01-RESTful-API-Design-And-Production-Python.md)

---

# 🌐 01-00. RESTful API Design, Validation, RFC 9457 & Rate Limiting (Теория и Архитектура)

**Резюме:** Архитектурно ръководство за проектиране на надеждни и предвидими **RESTful API** интерфейси в продукционна среда. Разглежда семантиката и идемпотентността на HTTP методите, гарантирането на еднократна обработка при `POST` чрез **Idempotency Keys**, стандартизирания формат за грешки **RFC 9457 (Problem Details)**, сравнение между **Offset** и **Cursor (Keyset) пагинация**, както и алгоритми за **Rate Limiting (Token Bucket)**.

---

## 1. Ресурсно Моделиране и HTTP Семантика

В REST архитектурата URL адресите идентифицират **ресурси (съществителни в множествено число)**, а действието се определя единствено от **HTTP метода**:

* ✅ **Правилно:** `POST /api/v1/orders`, `GET /api/v1/orders/{orderId}/items`, `PATCH /api/v1/orders/{orderId}`
* ❌ **Грешно (RPC стил в URL):** `POST /api/v1/createOrder`, `GET /api/v1/deleteOrder?id=42`

### Безопасност (Safety) и Идемпотентност (Idempotency)

* **Safe метод:** Не променя състоянието на сървъра (`GET`, `HEAD`, `OPTIONS`).
* **Idempotent метод:** Многократното изпълнение на заявката води до същия краен ефект, както еднократното ѝ изпълнение (`GET`, `PUT`, `DELETE`).

| Метод | Действие | Safe | Idempotent | Успешен Статус | Грешки при Валидация / Състояние |
| :--- | :--- | :---: | :---: | :--- | :--- |
| **`GET`** | Четене на ресурс или колекция | Да | Да | `200 OK` | `400 Bad Request`, `404 Not Found` |
| **`POST`** | Създаване на нов ресурс | Не | **Не** | `201 Created` + `Location` | `400`, `409 Conflict`, `422 Unprocessable Entity` |
| **`PUT`** | Пълна замяна на ресурс | Не | Да | `200 OK` или `204 No Content` | `404 Not Found`, `422 Unprocessable Entity` |
| **`PATCH`** | Частична модификация | Не | Зависи* | `200 OK` | `404 Not Found`, `409 Conflict`, `422` |
| **`DELETE`** | Изтриване на ресурс | Не | Да | `204 No Content` | `404 Not Found` |

*\*Бележка:* `PATCH` с директно задаване на стойност (`{"status": "shipped"}`) е идемпотентен, но `PATCH` с относителна операция (`{"incrementBalanceBy": 50}`) не е.

---

## 2. Идемпотентност при `POST` чрез `Idempotency-Key`

Мрежовите връзки прекъсват. Когато клиент изпрати `POST /api/v1/payments` и не получи отговор заради timeout, повторното изпращане може да таксува потребителя два пъти. Решението е хедърът **`Idempotency-Key`** (UUID v4):

```text
  Клиент                                API Сървър                      Idempotency Store (Redis/DB)
    │                                        │                                      │
    ├── POST /payments ─────────────────────►│                                      │
    │   Idempotency-Key: "req-991a"          ├── 1. Търси "req-991a" ──────────────►│
    │                                        │◄── 2. Не съществува (Lock) ──────────┤
    │                                        ├── 3. Изпълнява бизнес логиката       │
    │                                        ├── 4. Записва отговор (201 + JSON) ──►│
    │◄── 201 Created { "id": "pay_01" } ─────┤                                      │
    │                                        │                                      │
    │   [Мрежов Timeout -> Повторен опит]    │                                      │
    ├── POST /payments ─────────────────────►│                                      │
    │   Idempotency-Key: "req-991a"          ├── 1. Търси "req-991a" ──────────────►│
    │                                        │◄── 2. Намерен (201 + JSON) ──────────┤
    │◄── 201 Created { "id": "pay_01" } ─────┤ (Без повторно таксуване!)            │
```

### Задължителни правила при `Idempotency-Key`:
1. **Fingerprint на тялото (Payload Hash):** Ако клиентът изпрати същия `Idempotency-Key`, но с различно JSON тяло, сървърът връща **`422 Unprocessable Entity`** или **`409 Conflict`**.
2. **Конкурентни заявки (In-Flight Lock):** Ако втора заявка със същия ключ пристигне, докато първата още се обработва, сървърът връща **`409 Conflict`** с хедър `Retry-After`.
3. **TTL (Време на живот):** Записите се пазят с ограничен срок (напр. 24 часа).

---

## 3. Стандартизирани Грешки: RFC 9457 (Problem Details)

**RFC 9457** (заменящ RFC 7807) дефинира единен машинно-четим JSON формат за HTTP грешки с `Content-Type: application/problem+json`:

```json
{
  "type": "https://example.com",
  "title": "Input Validation Failed",
  "status": 422,
  "detail": "Едно или повече полета не отговарят на бизнес изискванията.",
  "instance": "/api/v1/orders",
  "traceId": "00-8f3c1a9b2e4d5f60-1122334455667788-01",
  "errors": {
    "items": ["Списъкът с артикули не може да бъде празен."],
    "currency": ["Очаква се 3-буквен ISO-4217 код (напр. EUR, USD)."]
  }
}
```

* **`type`:** URI идентификатор на категорията грешка (документира проблема).
* **`title`:** Кратко, непроменящо се заглавие за този тип грешка.
* **`status`:** Точният HTTP статус код (`400`, `404`, `409`, `422`, `429`).
* **`detail`:** Конкретно обяснение за текущия случай.
* **`instance`:** Пътят на заявката, предизвикала грешката.

---

## 4. Пагинация: Offset срещу Cursor (Keyset)

| Критерий | Offset Pagination (`?offset=40&limit=20`) | Cursor Pagination (`?cursor=eyJpZCI6MTAwfQ&limit=20`) |
| :--- | :--- | :--- |
| **Механизъм в БД** | `ORDER BY id LIMIT 20 OFFSET 40` | `WHERE id > 100 ORDER BY id ASC LIMIT 20` |
| **Сложност при дълбоки страници** | **O(N)** — БД прочита и изхвърля всички предходни редове. | **O(log N) / O(1)** — директно търсене по индекс. |
| **Поведение при нови записи** | **Изместване (Drift)** — появяват се дублирани елементи на следващата страница. | **Стабилност** — курсорът сочи към последната видяна граница. |
| **Подходящ за** | Малки таблици с номера на страници (1, 2, 3...). | Големи колекции, логове, мобилни feeds и API синхронизация. |

---

## 5. Rate Limiting: Token Bucket Алгоритъм

За предпазване на API-то от претоварване и злоупотреба се прилага **Token Bucket**:
* Всеки клиент (по API ключ, IP или User ID) разполага с „кофа“ с максимален капацитет **$C$** токена.
* Кофата се пълни плавно с темп **$R$** токена в секунда.
* Всяка заявка консумира 1 токен. Ако наличността е `< 1`, сървърът отхвърля заявката със статус **`429 Too Many Requests`** и задължителните хедъри:
  * `X-RateLimit-Limit`: максимален капацитет
  * `X-RateLimit-Remaining`: оставащи токени
  * `Retry-After`: секунди до следващия наличен токен

---

## 6. Навигация към Езиковите Имплементации

* 🐍 **Python 3.11+:** [01-01-RESTful-API-Design-And-Production-Python.md](01-01-RESTful-API-Design-And-Production-Python.md) — Валидация, RFC 9457 ProblemDetails, Idempotency Store, Cursor Pagination, Token Bucket, FastAPI адаптер & `pytest` тестове.
* 🔷 **C# / .NET 8+:** [01-02-RESTful-API-Design-And-Production-CSharp.md](01-02-RESTful-API-Design-And-Production-CSharp.md) — `record` модели, `ProblemDetails`, Idempotency Filter, Token Bucket, ASP.NET Core Minimal APIs & `xUnit` тестове.
* 🟨 **JavaScript / Node.js 20+:** [01-03-RESTful-API-Design-And-Production-JavaScript.md](01-03-RESTful-API-Design-And-Production-JavaScript.md) — Чист ESM модул, Zod схема, Fastify hooks & `node:test` тестове.
* ☕ **Java 21+:** [01-04-RESTful-API-Design-And-Production-Java.md](01-04-RESTful-API-Design-And-Production-Java.md) — Java `record`, `ProblemDetail`, Concurrent Idempotency Store, Spring Boot 3+ & `JUnit 5` тестове.
* 🐘 **PHP 8.3+ / Laravel 11+:** [01-05-RESTful-API-Design-And-Production-PHP-Laravel.md](01-05-RESTful-API-Design-And-Production-PHP-Laravel.md) — `readonly` DTOs, RFC 9457 JSON Response, FormRequest, API Resources & `Pest/PHPUnit` тестове.

---

[⬅️ Предишна](00-00-REST-And-GraphQL-Intro.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-01-RESTful-API-Design-And-Production-Python.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
