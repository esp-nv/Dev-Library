[⬅️ Предишна](04-03-01-REST-Status-Codes-Pagination-And-Problem-Details-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-01-Authentication-HMAC-And-Rate-Limiting-CheatSheet.md)

---

# 🐘 04-04-00. Authentication, HMAC Signature Verification & Rate Limiting — Теория & Капани

**Резюме:** Как да проверявате **HMAC-SHA256** подписи на webhook и service-to-service заявки в **PHP 8.3+** чрез `hash_equals()` с прозорец срещу replay атаки, как да съхранявате API ключове безопасно и как да прилагате **token-bucket** rate limiting с коректни `429 Too Many Requests` и `Retry-After` хедъри.

---

## 1. Проверка на HMAC подпис и защита от replay атаки

При webhook-и и вътрешни API извиквания клиентът подписва времевия печат и суровото тяло на заявката с общ таен ключ:

```text
Подписан низ:  "{unix_timestamp}.{raw_request_body}"
Подпис:        hash_hmac('sha256', signedPayload, secret)

Сървърна проверка:
1. |now - unix_timestamp| <= 300 сек.  ──► Отхвърля стари прехванати заявки (replay)
2. hash_hmac('sha256', ...)            ──► Изчислява очаквания hex дайджест
3. hash_equals(expected, provided)     ──► Сравнение в константно време (без timing leak)
```

Винаги подписвайте и проверявайте **суровия низ на тялото** (`(string) $request->getBody()`), а не повторно сериализиран JSON масив — различните интервали, ред на ключове или Unicode escaping променят хеша.

---

## 2. Token-bucket срещу фиксиран времеви прозорец

| Алгоритъм | Поведение на границата на минутата | Подходящ за |
| :--- | :--- | :--- |
| **Fixed Window (`count` по минута)** | Позволява двоен пик (напр. 100 заявки в `00:59` и 100 в `01:00`) | Груби защити с ниска цена |
| **Token Bucket (`capacity` + `refillRate`)** | Позволява кратък контролиран burst до `capacity` и плавно попълване | Публични REST API-та, login и webhook ендпойнти |

При изчерпани токени връщайте **`429 Too Many Requests`**, хедър **`Retry-After: <seconds>`** (закръглено нагоре до цяло число секунди, минимум `1`) и информативни хедъри `X-RateLimit-Limit` и `X-RateLimit-Remaining`. В мулти-инстанционна среда състоянието на кофата се пази централизирано (напр. **Redis** Lua скрипт за атомарно четене и обновяване).

---

## 3. Чести капани при автентикация и лимитиране

* **Сравнение на подписи или токени с `===` / `==`:** Обикновеното сравнение прекъсва при първия различен байт и при `==` може да задейства PHP type juggling за хешове от вида `0e1234...`. Използвайте единствено `hash_equals($known, $userProvided)`.
* **Запис на API ключове в plain text в базата данни:** Пазете само публичен префикс за търсене (напр. `pk_live_9f2a`) и `hash('sha256', $fullSecretKey)`, като при проверка сравнявате хешовете с `hash_equals()`. За потребителски пароли използвайте `password_hash()` (`PASSWORD_ARGON2ID`) и `password_verify()`.
* **Доверяване на `X-Forwarded-For` без списък с доверени проксита:** Ако приложението чете директно първия IP адрес от `X-Forwarded-For`, всеки клиент може да заобиколи rate limiter-а, като сменя хедъра при всяка заявка. Четете `X-Forwarded-For` само когато директният peer (`REMOTE_ADDR`) е вашият reverse proxy / load balancer.

---

[⬅️ Предишна](04-03-01-REST-Status-Codes-Pagination-And-Problem-Details-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-01-Authentication-HMAC-And-Rate-Limiting-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
