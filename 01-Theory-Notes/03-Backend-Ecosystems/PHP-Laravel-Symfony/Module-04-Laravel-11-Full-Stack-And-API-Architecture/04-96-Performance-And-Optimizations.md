[⬅️ 04-05-01. Outbound HTTP Clients, Timeouts & Idempotency CheatSheet](04-05-01-Outbound-HTTP-Clients-Timeouts-And-Idempotency-CheatSheet.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md) | [➡️ 04-97. PHP HTTP, REST APIs & Validation Category Cheat Sheet: Пълно обобщение ...](04-97-Category-Cheat-Sheet.md)

---

# 04-96. PHP HTTP, REST APIs & Validation Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на най-честите грешки в производителността на **PHP 8.3+ HTTP / REST API** услуги (последователни изходящи HTTP заявки срещу конкурентни пулове, зареждане на цели файлове в RAM срещу поточно стриймване чрез PSR-7 `StreamInterface`, повторно JSON/DTO парсване и липсващи HTTP кеш заглавки `ETag` / `304 Not Modified`), придружен с визуални блок-схеми.

## 🧭 Съдържание на темата
* [1. Оптимизация 1: Последователни изходящи HTTP заявки срещу конкурентни заявки (`pool`)](#1-оптимизация-1-последователни-изходящи-http-заявки-срещу-конкурентни-заявки-pool)
* [2. Оптимизация 2: Буфериране на целия HTTP отговор в RAM срещу PSR-7 стриймване](#2-оптимизация-2-буфериране-на-целия-http-отговор-в-ram-срещу-psr-7-стриймване)
* [3. Оптимизация 3: Препращане на пълни JSON отговори срещу условен кеш (`ETag` + `304 Not Modified`)](#3-оптимизация-3-препращане-на-пълни-json-отговори-срещу-условен-кеш-etag--304-not-modified)
* [4. Оптимизация 4: Излишно декодиране и повторна валидация срещу ранно отхвърляне на входа](#4-оптимизация-4-излишно-декодиране-и-повторна-валидация-срещу-ранно-отхвърляне-на-входа)

---

## 1. ОПТИМИЗАЦИЯ 1: ПОСЛЕДОВАТЕЛНИ ИЗХОДЯЩИ HTTP ЗАЯВКИ СРЕЩУ КОНКУРЕНТНИ ЗАЯВКИ (`POOL`)

### Блок-схема на проблема и решението:
```text
❌ БАВЕН ПОДХОД (3 независими API извиквания едно след друго):
   [Профил: 180 ms] ──► [Наличности: 220 ms] ──► [Валутен курс: 150 ms] = 550 ms общо!

✅ БЪРЗ ПОДХОД (Паралелен HTTP pool с общ timeout):
   ├── [Профил: 180 ms]       ┐
   ├── [Наличности: 220 ms]   ├──► Най-бавната определя времето: ~220 ms!
   └── [Валутен курс: 150 ms] ┘
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

use Illuminate\Http\Client\Pool;
use Illuminate\Support\Facades\Http;

// ❌ ГРЕШНО И БАВНО: Всяка заявка блокира PHP-FPM worker-а преди да тръгне следващата
$profile = Http::timeout(3)->get('https://example.test')->json();
$stock = Http::timeout(3)->get('https://example.test')->json();
$rates = Http::timeout(3)->get('https://example.test')->json();

// ✅ ПРАВИЛНО И ОПТИМИЗИРАНО: Едновременно изпълнение чрез curl_multi pool
$responses = Http::pool(static fn (Pool $pool): array => [
    $pool->as('profile')->connectTimeout(1.5)->timeout(3.0)->get('https://example.test'),
    $pool->as('stock')->connectTimeout(1.5)->timeout(3.0)->get('https://example.test'),
    $pool->as('rates')->connectTimeout(1.5)->timeout(3.0)->get('https://example.test'),
]);
```
*   **Защо е по-добре:** Когато трите външни услуги не зависят една от друга, конкурентното им извикване намалява общата латентност от сумата на времената до максимума им и освобождава PHP-FPM worker-а над два пъти по-бързо.

---

## 2. ОПТИМИЗАЦИЯ 2: БУФЕРИРАНЕ НА ЦЕЛИЯ HTTP ОТГОВОР В RAM СРЕЩУ PSR-7 СТРИЙМВАНЕ

### Блок-схема на паметта:
```text
❌ БАВЕН ЗА ПАМЕТТА (file_get_contents / (string) $body за 500 MB архив):
   Цялото тяло се копира в PHP string в RAM ──► memory_limit exhausted!

✅ ОПТИМИЗИРАН ЗА ПАМЕТТА (Четене на парчета от 8 KB–64 KB през StreamInterface):
   $body->read(65536) ──► Запис на диск / директно към клиента ──► ~64 KB RAM!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

use Psr\Http\Message\StreamInterface;

// ❌ ГРЕШНО ПРИ ГОЛЕМИ ФАЙЛОВЕ: Превръща целия поток в низ в паметта
function copyAllInMemory(StreamInterface $body, string $targetPath): void
{
    file_put_contents($targetPath, (string) $body);
}

// ✅ ПРАВИЛНО: Копиране на фиксирани блокове от 64 KB
function copyStreamed(StreamInterface $body, string $targetPath): void
{
    $handle = fopen($targetPath, 'wb');
    if ($handle === false) {
        throw new \RuntimeException('Неуспешно отваряне на целевия файл.');
    }

    try {
        while (!$body->eof()) {
            $chunk = $body->read(65536);
            if ($chunk !== '') {
                fwrite($handle, $chunk);
            }
        }
    } finally {
        fclose($handle);
    }
}
```
*   **Защо е по-добре:** При качване и сваляне на отчети, PDF документи или архиви стриймването пази RAM паметта плоска независимо от размера на файла.

---

## 3. ОПТИМИЗАЦИЯ 3: ПРЕПРАЩАНЕ НА ПЪЛНИ JSON ОТГОВОРИ СРЕЩУ УСЛОВЕН КЕШ (`ETAG` + `304 NOT MODIFIED`)

### Блок-схема на проблема и решението:
```text
❌ БЕЗ УСЛОВЕН КЕШ:
   GET /api/catalog ──► 200 OK + 450 KB JSON на всяко презареждане

✅ С ETag И If-None-Match:
   GET /api/catalog (If-None-Match: "v18-9f2c")
   └── Съвпада ──► 304 Not Modified (0 байта тяло, спестен трафик и сериализация!)
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

use Psr\Http\Message\ResponseFactoryInterface;
use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;

function respondWithEtag(
    ServerRequestInterface $request,
    ResponseFactoryInterface $responseFactory,
    string $etag,
    array $payload,
): ResponseInterface {
    if ($request->getHeaderLine('If-None-Match') === $etag) {
        return $responseFactory->createResponse(304)
            ->withHeader('ETag', $etag)
            ->withHeader('Cache-Control', 'private, max-age=60');
    }

    $json = json_encode($payload, JSON_THROW_ON_ERROR);
    $response = $responseFactory->createResponse(200)
        ->withHeader('Content-Type', 'application/json')
        ->withHeader('ETag', $etag)
        ->withHeader('Cache-Control', 'private, max-age=60');
    $response->getBody()->write($json);

    return $response;
}
```
*   **Защо е по-добре:** Когато `ETag` се изчислява от евтин маркер (напр. `version` или `updated_at`), сървърът пропуска тежкото сглобяване и прехвърляне на JSON тялото.

---

## 4. ОПТИМИЗАЦИЯ 4: ИЗЛИШНО ДЕКОДИРАНЕ И ПОВТОРНА ВАЛИДАЦИЯ СРЕЩУ РАННО ОТХВЪРЛЯНЕ НА ВХОДА

### Блок-схема на входния middleware:
```text
❌ БЕЗ РАННИ ОГРАНИЧЕНИЯ:
   50 MB невалиден JSON ──► json_decode() гълта CPU и RAM ──► чак после проверка на Content-Type и размер!

✅ С РАННО ОТХВЪРЛЯНЕ (Fail-fast преди json_decode):
   1. Content-Type започва с application/json (иначе 415)
   2. Размер на тялото <= 1 MB (иначе 413)
   3. json_decode(\$raw, true, 32, JSON_THROW_ON_ERROR) (иначе 400 RFC 9457)
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

/** @return array<string, mixed> */
function decodeJsonBodyStrict(string rawBody, int maxBytes = 1_048_576): array
{
    if (strlen(rawBody) > maxBytes) {
        throw new \LengthException('Тялото на заявката надвишава допустимия лимит.');
    }

    \(decoded = json_decode(\)rawBody, true, 32, JSON_THROW_ON_ERROR);
    if (!is_array(\(decoded) \vert{}\vert{} array_is_list(\)decoded)) {
        throw new \InvalidArgumentException('Очаква се JSON обект на горно ниво.');
    }

    return \$decoded;
}
```
*   **Защо е по-добре:** Ограничаването на байтовете и дълбочината на влагане (`depth = 32`) предпазва процеса от изчерпване на памет и стек при злонамерени или повредени заявки.

---

## 5. БЪРЗ ОДИТ НА ОПТИМИЗАЦИИТЕ В HTTP, REST APIS & VALIDATION

| Сценарий | Бавен подход | Оптимизиран подход | Печалба |
| :--- | :--- | :--- | :--- |
| **Независими изходящи HTTP заявки** | Последователни `get()` извиквания | `Http::pool()` / async promises | Латентност = $\max(t_i)$ вместо $\sum t_i$ |
| **Големи файлове в HTTP слой** | `(string) $response->getBody()` | Четене на блокове от 64 KB | Константна RAM памет |
| **Повторно четене на непроменен ресурс** | Пълен `200 OK` JSON всеки път | `ETag` + `If-None-Match` -> `304` | Нулево тяло и по-малко CPU |
| **Входящ JSON payload** | Директен `json_decode()` без лимити | Проверка на размер + `depth: 32` + `JSON_THROW_ON_ERROR` | Защита от DoS и ясни `400`/`413` грешки |
| **Повторно използване на TCP/TLS** | Нов `curl_init()` за всяка заявка | Споделен HTTP client instance (keep-alive) | Спестява TCP и TLS handshake |
| **Сериализация на API грешки** | Различен JSON формат във всеки контролер | Единен RFC 9457 middleware | По-малко код и предвидим договор |

---

[⬅️ 04-05-01. Outbound HTTP Clients, Timeouts & Idempotency CheatSheet](04-05-01-Outbound-HTTP-Clients-Timeouts-And-Idempotency-CheatSheet.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md) | [➡️ 04-97. PHP HTTP, REST APIs & Validation Category Cheat Sheet: Пълно обобщение ...](04-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 04-96. PHP HTTP, REST APIs & Validation Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
