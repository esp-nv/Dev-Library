[⬅️ Предишна](10-04-Observability-And-Distributed-Tracing-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-01-API-Design-And-Communication-Protocols-Python.md)

---

# 🌐 11-00. API Design & Communication Protocols — Теория и Архитектурни Шаблони

**Резюме:** Пълно архитектурно ръководство за проектиране на приложни програмни интерфейси (API) и избор на комуникационни протоколи в разпределени системи. Покрива сравнение между **REST (HTTP/1.1, HTTP/2, HTTP/3)**, **gRPC (Protobuf + HTTP/2 Streaming)**, **GraphQL** и **WebSockets / SSE**, продукционни шаблони за **Idempotency Keys** (безопасни повторения на мутиращи заявки), **Cursor vs. Offset Pagination**, **API Versioning**, **Backward/Forward Schema Evolution**, **API Gateway & BFF (Backend for Frontend)** и **Webhook HMAC-SHA256 Security**.

---

## 1. Комуникационни Парадигми и Протоколи

В съвременните разпределени системи няма един универсален протокол. Изборът зависи от това дали комуникацията е **външна (North-South — браузър/мобилно приложение към сървър)** или **вътрешна (East-West — микросървис към микросървис)**:

| Протокол / Стил | Транспорт и Формат | Силни страни | Слаби страни / Ограничения | Типична употреба |
| :--- | :--- | :--- | :--- | :--- |
| **REST** | HTTP/1.1, HTTP/2, HTTP/3 + JSON | Универсална поддръжка, вградено HTTP кеширане (`ETag`, `Cache-Control`), четимост. | Over-fetching / Under-fetching на данни, по-бавна текстова сериализация. | Публични API, CRUD ресурси, B2B интеграции. |
| **gRPC** | HTTP/2 + Protocol Buffers (Binary) | Изключително ниска латентност, строги договори (`.proto`), двупоточен Streaming, кодогенерация. | Не се поддържа нативно в браузъри без gRPC-Web proxy; бинарният формат не е четим с просто око. | Вътрешна микросървисна комуникация (East-West). |
| **GraphQL** | HTTP POST + JSON (Typed Schema) | Клиентът взима точно полетата, които са му нужни, с една заявка; силна типизация. | Сложно кеширане на HTTP ниво, риск от **N+1 заявки** и скъпи дълбоки query атаки. | Мобилни клиенти, сложни UI екрани, BFF слой. |
| **SSE (Server-Sent Events)** | HTTP/1.1+ (еднопосочен поток) | Автоматичен reconnect в браузъра, стандартни HTTP headers и firewalls. | Само еднопосочно (Сървър → Клиент); ограничение на паралелните връзки при HTTP/1.1. | Live известия, AI token streaming, тикери. |
| **WebSockets** | TCP Upgrade (Full-Duplex) | Двупосочна комуникация в реално време с минимален header overhead (2–14 байта). | Stateful връзки (изискват Sticky Sessions или Redis Pub/Sub при хоризонтално мащабиране). | Чатове, мултиплейър игри, колаборативни редактори. |

---

## 2. RESTful API Проектиране в Продукция

### 2.1. Идемпотентност и Idempotency Keys
Операцията е **идемпотентна**, ако многократното ѝ изпълнение със същите параметри води до същия краен резултат като еднократното:
* `GET`, `HEAD`, `PUT`, `DELETE` са идемпотентни по HTTP спецификация.
* `POST` и `PATCH` **не са идемпотентни по подразбиране**. При мрежов timeout клиентът не знае дали плащането е минало и прави retry.
* **Решение (`Idempotency-Key`):** Клиентът изпраща уникален UUID в заглавието `Idempotency-Key`. Сървърът заключва ключа атомарно, изпълнява операцията веднъж, кешира отговора (Status + Body) и при всяко повторение връща кеширания отговор без повторно таксуване.

### 2.2. Pagination: Offset срещу Cursor (Keyset)

| Критерий | Offset-Based (`?limit=20&offset=10000`) | Cursor / Keyset-Based (`?limit=20&cursor=eyJpZCI6OTl9`) |
| :--- | :--- | :--- |
| **SQL Производителност** | Бавна при дълбоки страници (`OFFSET 100000` кара БД да прочете и изхвърли 100 000 реда). | Постоянна \(O(\log N)\) чрез индекс (`WHERE (created_at, id) < (:ts, :id)`). |
| **Консистентност при нови записи** | Появяват се дубликати или пропуснати елементи при вмъкване в реално време. | Напълно стабилна — няма изместване на прозореца. |
| **Недостатък** | Позволява директен скок към страница № 42. | Не позволява директен скок към произволен номер на страница. |

### 2.3. Стандартизирани Грешки (RFC 9457 — Problem Details for HTTP APIs)
Вместо произволни JSON формати за грешки, продукционните API използват стандартния формат `application/problem+json`:

```json
{
  "type": "https://devlibrary.io",
  "title": "Недостатъчна наличност",
  "status": 422,
  "detail": "Балансът по сметка ACC-99 (120.00 EUR) е по-малък от сумата 150.00 EUR.",
  "instance": "/api/v1/payments/tx-88412",
  "trace_id": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

---

## 3. Schema Evolution & API Versioning

### 3.1. Стратегии за Версиониране
1. **URI Path Versioning (`/api/v1/orders`, `/api/v2/orders`):** Най-ясно, лесно за рутиране в API Gateway и кеширане.
2. **Header / Media Type Versioning (`Accept: application/vnd.devlibrary.v2+json`):** Пази URI чист, но е по-трудно за тестване и рутиране.

### 3.2. Правила за Еволюция без Прекъсване (Backward & Forward Compatibility)
* **Безопасни (Non-Breaking) промени:** Добавяне на ново незадължително поле в отговора, добавяне на нов optional query параметър, добавяне на нов endpoint.
* **Чупещи (Breaking) промени (изискват нова версия или Expand-and-Contract миграция):** Премахване/преименуване на поле, промяна на тип данни (напр. `int` $\rightarrow$ `string`), добавяне на ново **задължително** поле в заявката.
* **Protobuf / gRPC правило:** Никога не преизползвайте номер на изтрито поле (`reserved 4, 5;`) и не променяйте типа на съществуващо поле.

---

## 4. API Gateway, BFF и Webhook Сигурност

### 4.1. API Gateway & BFF (Backend for Frontend)
* **API Gateway:** Единна входна точка за TLS терминиране, автентикация (JWT/OAuth2), Rate Limiting, WAF, рутиране и агрегиране на метрики.
* **BFF (Backend for Frontend):** Отделен тънък слой за всеки тип клиент (Web BFF, Mobile iOS/Android BFF), който комбинира данни от множество вътрешни gRPC микросървиси във формат, оптимизиран за конкретния екран.

### 4.2. Сигурност на Webhooks (HMAC-SHA256 + Replay Protection)
Когато външна система (напр. Stripe) изпраща събитие към нашия Webhook endpoint:
1. Изчислява `HMAC-SHA256(secret, timestamp + "." + raw_body)` и го изпраща в заглавието `X-Signature` заедно с `X-Timestamp`.
2. Получателят проверява дали `|now - timestamp| <= 300s` (защита срещу **Replay Attack**).
3. Сравнява подписите чрез **Constant-Time Comparison** (защита срещу **Timing Attack**).

---

[⬅️ Предишна](10-04-Observability-And-Distributed-Tracing-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-01-API-Design-And-Communication-Protocols-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
