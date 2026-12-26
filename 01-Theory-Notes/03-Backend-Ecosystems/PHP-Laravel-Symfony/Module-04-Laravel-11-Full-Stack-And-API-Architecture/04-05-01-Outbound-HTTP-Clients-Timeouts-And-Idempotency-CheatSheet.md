[⬅️ Предишна](04-05-00-Outbound-HTTP-Clients-Timeouts-And-Idempotency.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# 🐘 04-05-01. Outbound HTTP Clients, Timeouts, Retries & Idempotency Keys — Syntax & Cheat Sheet

**Резюме:** Продукционен декоратор `RetryingPsr18Client` в **PHP 8.3+** върху **PSR-18** (`ClientInterface`), който повтаря само идемпотентни методи или заявки с `Idempotency-Key`, уважава `Retry-After`, инжектира `sleep` функция за моментални **PHPUnit** тестове и пази позицията на тялото (`rewind()`).

---

## 1. `RetryingPsr18Client` с поддръжка на `Idempotency-Key` и `Retry-After`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp;

use Closure;
use InvalidArgumentException;
use Psr\Http\Client\ClientInterface;
use Psr\Http\Client\NetworkExceptionInterface;
use Psr\Http\Message\RequestInterface;
use Psr\Http\Message\ResponseInterface;

final readonly class RetryingPsr18Client implements ClientInterface
{
    /** @var list<string> */
    private const array IDEMPOTENT_METHODS = ['GET', 'HEAD', 'PUT', 'DELETE', 'OPTIONS'];

    /** @var list<int> */
    private const array RETRYABLE_STATUS_CODES =;

    /** @var Closure(int): void */
    private Closure \$sleeper;

    /**
     * @param (callable(int): void)|null \$sleeper Получава паузата в милисекунди
     */
    public function __construct(
        private ClientInterface \$inner,
        private int \$maxAttempts = 3,
        private int \$baseDelayMs = 100,
        private int \$maxDelayMs = 5_000,
        ?callable \$sleeper = null,
    ) {
        if (\$this->maxAttempts < 1) {
            throw new InvalidArgumentException('Броят опити трябва да е поне 1.');
        }

        this->sleeper = sleeper !== null
            ? \$sleeper(...)
            : static function (int \$delayMs): void {
                usleep(max(0, \$delayMs) * 1_000);
            };
    }

    public function sendRequest(RequestInterface \$request): ResponseInterface
    {
        canRetry = this->isSafeToRetry(\(request);\)attempts = canRetry ? this->maxAttempts : 1;

        for (attempt = 1; attempt <= attempts; attempt++) {
            body = request->getBody();
            if (\(body->isSeekable()) {\)body->rewind();
            }

            try {
                \$response = this->inner->sendRequest(request);
            } catch (NetworkExceptionInterface \$e) {
                if (attempt === attempts) {
                    throw \$e;
                }

                (\$this->sleeper)(this->computeBackoffMs(attempt));
                continue;
            }

            if (
                attempt < attempts
                && in_array(\$response->getStatusCode(), self::RETRYABLE_STATUS_CODES, true)
            ) {
                \$retryAfterMs = this->parseRetryAfterMs(response->getHeaderLine('Retry-After'));
                (this->sleeper)(retryAfterMs ?? this->computeBackoffMs(attempt));
                continue;
            }

            return \$response;
        }

        throw new InvalidArgumentException('Невалидно състояние на retry цикъла.');
    }

    private function isSafeToRetry(RequestInterface \$request): bool
    {
        method = strtoupper(request->getMethod());
        if (in_array(\$method, self::IDEMPOTENT_METHODS, true)) {
            return true;
        }

        return trim(\$request->getHeaderLine('Idempotency-Key')) !== '';
    }

    private function computeBackoffMs(int \$attempt): int
    {
        return min(\$this->maxDelayMs, \(this->baseDelayMs * (2 ** (\)attempt - 1)));
    }

    private function parseRetryAfterMs(string \$header): ?int
    {
        trimmed = trim(header);
        if (preg_match('/^\d{1,5}/', trimmed) !== 1) {
            return null;
        }

        return min(this->maxDelayMs, ((int) trimmed) * 1_000);
    }
}
```

---

## 2. Unit тестове (`PHPUnit` + `nyholm/psr7`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp\Tests;

use DevLibrary\PhpHttp\RetryingPsr18Client;
use Nyholm\Psr7\Request;
use Nyholm\Psr7\Response;
use PHPUnit\Framework\TestCase;
use Psr\Http\Client\ClientInterface;
use Psr\Http\Message\RequestInterface;
use Psr\Http\Message\ResponseInterface;

final class OutboundHttpAndIdempotencyTest extends TestCase
{
    public function testDoesNotRetryPostWithoutIdempotencyKey(): void
    {
        \$calls = 0;
        inner = new class (calls) implements ClientInterface {
            public function __construct(public int &\$calls) {}

            public function sendRequest(RequestInterface \$request): ResponseInterface
            {
                \$this->calls++;

                return new Response(503);
            }
        };

        \$client = new RetryingPsr18Client(inner, maxAttempts: 3, sleeper: static function (int ms): void {});
        response = client->sendRequest(new Request('POST', 'https://example.com', body: '{"amount":100}'));

        self::assertSame(503, \$response->getStatusCode());
        self::assertSame(1, \$calls);
    }

    public function testRetriesPostWithIdempotencyKeyRewindsBodyAndRespectsRetryAfter(): void
    {
        \(seenBodies = [];\)delays = [];

        inner = new class (seenBodies) implements ClientInterface {
            /** @param list<string> \$seenBodies */
            public function __construct(public array &\$seenBodies) {}

            public function sendRequest(RequestInterface \$request): ResponseInterface
            {
                \(this->seenBodies[] =\)request->getBody()->getContents();

                if (count(\$this->seenBodies) === 1) {
                    return new Response(429, ['Retry-After' => '2']);
                }

                return new Response(201, body: '{"id":"chg_1"}');
            }
        };

        \$client = new RetryingPsr18Client(
            inner: \$inner,
            maxAttempts: 3,
            sleeper: static function (int \(ms) use (&\)delays): void {
                \(delays[] =\)ms;
            },
        );

        \$request = new Request(
            'POST',
            'https://example.com',
            ['Idempotency-Key' => 'order_create:9d8e7f'],
            '{"amount":100}',
        );

        \$response = client->sendRequest(request);

        self::assertSame(201, \$response->getStatusCode());
        self::assertSame(['{"amount":100}', '{"amount":100}'], \$seenBodies);
        self::assertSame([2_000], \$delays);
    }
}
```

---

[⬅️ Предишна](04-05-00-Outbound-HTTP-Clients-Timeouts-And-Idempotency.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
