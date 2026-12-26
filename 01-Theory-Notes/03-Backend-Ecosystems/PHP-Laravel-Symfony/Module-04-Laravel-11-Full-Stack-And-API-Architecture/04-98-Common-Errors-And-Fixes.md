[⬅️ 04-97. PHP HTTP, REST APIs & Validation Category Cheat Sheet: Пълно обобщение ...](04-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md) | [➡️ 04-99. PHP HTTP, REST APIs & Validation Interview Q&A, Скрити Капани & Debugging](04-99-Interview-QA-Traps-And-Debugging.md)

---

# 04-98. PHP HTTP, REST APIs & Validation Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Практически наръчник за диагностициране и фиксиране на най-честите грешки при **PSR-7**, JSON валидация, **HMAC** подписи, **SSRF** защита и изходящи HTTP клиенти, заедно с гранични случаи (**Edge Cases**) и йерархията на изключенията.

## 🧭 Съдържание на темата
* [1. Грешки при неизменяемост на PSR-7 и повторно четене на тялото](#1-грешки-при-неизменяемост-на-psr-7-и-повторно-четене-на-тялото)
* [2. Грешки при JSON парсване и HMAC проверка (`json_encode` вместо сурово тяло)](#2-грешки-при-json-парсване-и-hmac-проверка-json_encode-вместо-сурово-тяло)
* [3. Гранични случаи (Edge Cases): SSRF, `POST` retry, `float` суми и празни заглавки](#3-гранични-случаи-edge-cases-ssrf-post-retry-float-суми-и-празни-заглавки)
* [4. Йерархия на изключенията (PSR-18 `ClientExceptionInterface`) и Exception Chaining](#4-йерархия-на-изключенията-psr-18-clientexceptioninterface-и-exception-chaining)
* [5. Подробна справка: Кога възниква всяка грешка и в коя фаза?](#5-подробна-справка-кога-възниква-всяка-грешка-и-в-коя-фаза)

---

## 1. ГРЕШКИ ПРИ НЕИЗМЕНЯЕМОСТ НА PSR-7 И ПОВТОРНО ЧЕТЕНЕ НА ТЯЛОТО

### Изгубена заглавка след `$response->withHeader(...)`
*   **Причина:** В PSR-7 съобщенията са **неизменяеми (immutable)** — всеки `with*()` метод връща **нова инстанция** и не променя оригинала.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО: Върнатият нов обект се изхвърля и заглавката липсва в отговора
response->withHeader('X-Request-Id', requestId);
return \$response;

// ✅ ПРАВИЛНО: Присвояване на върнатия обект
\$response = response->withHeader('X-Request-Id', requestId);
return \$response;
```

---

## 2. ГРЕШКИ ПРИ JSON ПАРСВАНЕ И HMAC ПРОВЕРКА (`JSON_ENCODE` ВМЕСТО СУРОВО ТЯЛО)

### Несъвпадащ HMAC подпис при валиден webhook
*   **Причина:** Повторното сериализиране на декодирания масив с `json_encode($data)` променя интервалите, реда на ключовете или екранирането на `/` и чупи подписа.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

// ❌ ГРЕШНО: Хеширане на повторно сериализиран масив
// \$mac = hash_hmac('sha256', json_encode(\(parsedBody, JSON_THROW_ON_ERROR),\)secret);

// ✅ ПРАВИЛНО: Хеширане директно върху оригиналните байтове на заявката
rawBody = (string) request->getBody();
if (\(request->getBody()->isSeekable()) {\)request->getBody()->rewind();
}
\$mac = hash_hmac('sha256', rawBody, secret);
```

---

## 3. ГРАНИЧНИ СЛУЧАИ (EDGE CASES): SSRF, `POST` RETRY, `FLOAT` СУМИ И ПРАЗНИ ЗАГЛАВКИ

| Граничен случай (Edge Case) | Какво се чупи в Runtime | Как се фиксира правилно |
| :--- | :--- | :--- |
| **Потребителски URL към `127.0.0.1` или `169.254.169.254`** | SSRF до вътрешни услуги или cloud metadata | Разрешавай само `https`, резолвирай DNS и блокирай частни/loopback/link-local IP диапазони |
| **Автоматичен retry на `POST` след timeout** | Партньорът вече е обработил заявката -> двоен запис | Изпращай стабилен `Idempotency-Key` и повтаряй само при поддържана идемпотентност |
| **Сравнение на HMAC подпис с `===`** | Податливост на timing side-channel анализ | Използвай само `hash_equals($expected, $actual)` |
| **`json_decode()` връща `null` при невалиден JSON** | Тихо преминаване с `null` вместо грешка | Винаги подавай `JSON_THROW_ON_ERROR` |
| **Празен JSON обект `{}` декодиран с `associative: true`** | Става празен масив `[]` и при повторно кодиране става JSON масив `[]` | Използвай `(object) []` или `JSON_FORCE_OBJECT` за празни map полета |

---

## 4. ЙЕРАРХИЯ НА ИЗКЛЮЧЕНИЯТА (PSR-18 `CLIENTEXCEPTIONINTERFACE`) И EXCEPTION CHAINING

*   В **PSR-18** грешките са разделени на **`NetworkExceptionInterface`** (DNS, timeout, отказана връзка) и **`RequestExceptionInterface`** (невалидна заявка), като и двете наследяват **`ClientExceptionInterface`**.
*   HTTP отговори с код `4xx` / `5xx` **не са** транспортно изключение в чистия PSR-18 — проверявай статус кода изрично и обвивай транспортните грешки с `$previous`.

```php
<?php

declare(strict_types=1);

use Psr\Http\Client\ClientExceptionInterface;
use Psr\Http\Client\NetworkExceptionInterface;

final class UpstreamUnavailableException extends \RuntimeException {}

try {
    \$response = httpClient->sendRequest(outboundRequest);
} catch (NetworkExceptionInterface \$e) {
    throw new UpstreamUnavailableException('Външната услуга не отговори навреме.', 0, \$e);
} catch (ClientExceptionInterface \$e) {
    throw new UpstreamUnavailableException('Грешка при изпращане на HTTP заявката.', 0, \$e);
}
```

---

## 5. ПОДРОБНА СПРАВКА: КОГА ВЪЗНИКВА ВСЯКА ГРЕШКА И В КОЯ ФАЗА?

| Клас / Код на грешка | Фаза на възникване | При какво възниква (Точна причина) | Пример и как се предотвратява |
| :--- | :--- | :--- | :--- |
| **`JsonException`** | **Runtime (`json_decode`)** | Синтактично невалиден JSON или надвишен `depth` | Хващай и връщай HTTP `400` (`application/problem+json`) |
| **`LengthException`** | **Runtime (входен guard)** | Прекалено голямо тяло на заявката | Връщай HTTP `413 Content Too Large` преди парсване |
| **`NetworkExceptionInterface`** | **Runtime (изходящ HTTP)** | Timeout, DNS грешка или прекъснат сокет | Задай `connect_timeout` и `timeout` + backoff само за идемпотентни заявки |
| **HTTP `429 Too Many Requests`** | **Runtime (rate limiter)** | Надвишена квота за клиент или ключ | Върни `Retry-After` в секунди и уважи заглавката като клиент |
| **HTTP `401` срещу `403`** | **Runtime (сигурност)** | Липсваща/невалидна автентикация (`401`) или липсващо право (`403`) | Не смесвай двата статуса в API отговорите |

---

[⬅️ 04-97. PHP HTTP, REST APIs & Validation Category Cheat Sheet: Пълно обобщение ...](04-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md) | [➡️ 04-99. PHP HTTP, REST APIs & Validation Interview Q&A, Скрити Капани & Debugging](04-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 04-98. PHP HTTP, REST APIs & Validation Common Errors, Edge Cases & Fixes (Каталог на грешките)
