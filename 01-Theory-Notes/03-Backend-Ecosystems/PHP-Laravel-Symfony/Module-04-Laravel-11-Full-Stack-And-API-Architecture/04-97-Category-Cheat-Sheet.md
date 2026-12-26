[⬅️ 04-96. PHP HTTP, REST APIs & Validation Оптимизации: Кое е грешно, защо и как ...](04-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md) | [➡️ 04-98. PHP HTTP, REST APIs & Validation Common Errors, Edge Cases & Fixes](04-98-Common-Errors-And-Fixes.md)

---

# 04-97. PHP HTTP, REST APIs & Validation Category Cheat Sheet: Пълно обобщение по категории & Библиотеки

**Цел:** Бърза синтактична и архитектурна справка на едно място за **PSR-7 / PSR-15 / PSR-17 / PSR-18**, HTTP статус кодове, **RFC 9457** (`application/problem+json`), строга валидация, **HMAC** подписи, rate limiting и идемпотентни изходящи HTTP клиенти в **PHP 8.3+**.

## 🧭 Съдържание по категории
* [1. Категория 1: HTTP методи, статус кодове и идемпотентност](#1-категория-1-http-методи-статус-кодове-и-идемпотентност)
* [2. Категория 2: PSR-15 Middleware шаблон и RFC 9457 грешки](#2-категория-2-psr-15-middleware-шаблон-и-rfc-9457-грешки)
* [3. Категория 3: Проверка на HMAC webhook подпис (`hash_equals`)](#3-категория-3-проверка-на-hmac-webhook-подпис-hash_equals)
* [4. Категория 4: Строго типизиран входен DTO от валидиран JSON](#4-категория-4-строго-типизиран-входен-dto-от-валидиран-json)
* [5. Категория 5: Важни библиотеки и PSR стандарти](#5-категория-5-важни-библиотеки-и-psr-стандарти)
* [6. Категория 6: Задължителни заглавки за сигурност, rate limit и retry](#6-категория-6-задължителни-заглавки-за-сигурност-rate-limit-и-retry)

---

## 1. КАТЕГОРИЯ 1: HTTP МЕТОДИ, СТАТУС КОДОВЕ И ИДЕМПОТЕНТНОСТ

| Метод / Код | Характеристика | Типична употреба |
| :--- | :--- | :--- |
| **`GET` / `HEAD`** | Безопасен и идемпотентен | Четене на ресурс или метаданни без странични ефекти |
| **`PUT` / `DELETE`** | Идемпотентен | Пълна замяна или изтриване на ресурс по стабилен URI |
| **`POST` / `PATCH`** | Неидемпотентен по подразбиране | Създаване или частична промяна (ползвай `Idempotency-Key` при retry) |
| **`200` / `201` / `204`** | Успех | Върнат ресурс (`200`), създаден + `Location` (`201`), без тяло (`204`) |
| **`400` / `401` / `403` / `404`** | Клиентска грешка | Невалиден синтаксис (`400`), липсващ вход (`401`), забранен достъп (`403`), липсващ ресурс (`404`) |
| **`409` / `422` / `429`** | Конфликт / валидация / лимит | Дублиран ключ или версия (`409`), домейн валидация (`422`), rate limit + `Retry-After` (`429`) |

---

## 2. КАТЕГОРИЯ 2: PSR-15 MIDDLEWARE ШАБЛОН И RFC 9457 ГРЕШКИ

```php
<?php

declare(strict_types=1);

use Psr\Http\Message\ResponseFactoryInterface;
use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;
use Psr\Http\Server\MiddlewareInterface;
use Psr\Http\Server\RequestHandlerInterface;

final readonly class ProblemDetailsMiddleware implements MiddlewareInterface
{
    public function __construct(
        private ResponseFactoryInterface \$responseFactory,
    ) {}

    public function process(
        ServerRequestInterface \$request,
        RequestHandlerInterface \$handler,
    ): ResponseInterface {
        try {
            return handler->handle(request);
        } catch (\InvalidArgumentException \(e) {\)problem = [
                'type' => 'https://example.test',
                'title' => 'Невалидна заявка',
                'status' => 422,
                'detail' => \$e->getMessage(),
                'instance' => \$request->getUri()->getPath(),
            ];

            response = this->responseFactory->createResponse(422)
                ->withHeader('Content-Type', 'application/problem+json');
            \(response->getBody()->write(json_encode(\)problem, JSON_THROW_ON_ERROR));

            return \$response;
        }
    }
}
```

---

## 3. КАТЕГОРИЯ 3: ПРОВЕРКА НА HMAC WEBHOOK ПОДПИС (`HASH_EQUALS`)

```php
<?php

declare(strict_types=1);

function verifyWebhookSignature(
    string \$rawBody,
    string \$timestampHeader,
    string \$signatureHeader,
    string \$secret,
    int \$nowUnix,
    int \$toleranceSeconds = 300,
): bool {
    if (!ctype_digit(\$timestampHeader)) {
        return false;
    }

    timestamp = (int) timestampHeader;
    if (abs(\$nowUnix - timestamp) > toleranceSeconds) {
        return false;
    }

    \(expected = hash_hmac('sha256',\)timestampHeader . '.' . rawBody, secret);
    return hash_equals(expected, strtolower(trim(signatureHeader)));
}
```

---

## 4. КАТЕГОРИЯ 4: СТРОГО ТИПИЗИРАН ВХОДЕН DTO ОТ ВАЛИДИРАН JSON

```php
<?php

declare(strict_types=1);

final readonly class CreateInvoiceInput
{
    public function __construct(
        public string \$customerEmail,
        public int \$amountCents,
        public string \$currency,
    ) {}

    /** @param array<string, mixed> \$data */
    public static function fromArray(array \$data): self
    {
        email = data['customer_email'] ?? null;
        amount = data['amount_cents'] ?? null;
        currency = data['currency'] ?? null;

        if (!is_string(\(email) \vert{}\vert{} filter_var(\)email, FILTER_VALIDATE_EMAIL) === false) {
            throw new \InvalidArgumentException('Полето customer_email е невалидно.');
        }
        if (!is_int(\(amount) \vert{}\vert{}\)amount <= 0) {
            throw new \InvalidArgumentException('Полето amount_cents трябва да е положително цяло число.');
        }
        if (!is_string(\(currency) \vert{}\vert{} !in_array(\)currency, ['EUR', 'BGN', 'USD'], true)) {
            throw new \InvalidArgumentException('Неподдържана валута.');
        }

        return new self(strtolower(\$email), amount, currency);
    }
}
```

---

## 5. КАТЕГОРИЯ 5: ВАЖНИ БИБЛИОТЕКИ И PSR СТАНДАРТИ

| Пакет / Стандарт | Инсталация | Импорт / Интерфейс | За какво се използва |
| :--- | :--- | :--- | :--- |
| **`psr/http-message`** | `composer require psr/http-message` | `ServerRequestInterface`, `ResponseInterface` | Неизменяеми HTTP съобщения и потоци (PSR-7) |
| **`psr/http-server-middleware`** | `composer require psr/http-server-middleware` | `MiddlewareInterface` | Преносим HTTP middleware конвейер (PSR-15) |
| **`psr/http-factory`** | `composer require psr/http-factory` | `ResponseFactoryInterface`, `RequestFactoryInterface` | Фабрики за PSR-7 обекти (PSR-17) |
| **`psr/http-client`** | `composer require psr/http-client` | `ClientInterface::sendRequest()` | Преносим изходящ HTTP клиент (PSR-18) |
| **`guzzlehttp/guzzle`** | `composer require guzzlehttp/guzzle` | `new \GuzzleHttp\Client([...])` | Продукционен HTTP клиент с таймаути, middleware и пулове |
| **`symfony/http-client`** | `composer require symfony/http-client` | `HttpClient::create(['timeout' => 5.0])` | Бърз HTTP клиент с мултиплексиране и retry механизми |
| **`nyholm/psr7`** | `composer require nyholm/psr7` | `new Psr17Factory()` | Лека и стриктна реализация на PSR-7 и PSR-17 |

---

## 6. КАТЕГОРИЯ 6: ЗАДЪЛЖИТЕЛНИ ЗАГЛАВКИ ЗА СИГУРНОСТ, RATE LIMIT И RETRY

```http
Content-Type: application/problem+json
Idempotency-Key: 9b2f5c3e-8a14-4d6e-9c2a-71a0e5b41209
Retry-After: 30
X-Content-Type-Options: nosniff
Cache-Control: no-store
```

---

[⬅️ 04-96. PHP HTTP, REST APIs & Validation Оптимизации: Кое е грешно, защо и как ...](04-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md) | [➡️ 04-98. PHP HTTP, REST APIs & Validation Common Errors, Edge Cases & Fixes](04-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 04-97. PHP HTTP, REST APIs & Validation Category Cheat Sheet: Пълно обобщение по категории & Библиотеки
