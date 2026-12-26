[⬅️ Предишна](04-04-00-Authentication-HMAC-And-Rate-Limiting.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-05-00-Outbound-HTTP-Clients-Timeouts-And-Idempotency.md)

---

# 🐘 04-04-01. Authentication, HMAC Signature Verification & Rate Limiting — Syntax & Cheat Sheet

**Резюме:** Продукционни класове в **PHP 8.3+**: `HmacSignatureVerifier` (подписване и проверка в константно време с `#[SensitiveParameter]` и защита от replay), `TokenBucketRateLimiter` с инжектируем часовник за детерминирани тестове и **PHPUnit** тестове.

---

## 1. `HmacSignatureVerifier` и `TokenBucketRateLimiter`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp;

use InvalidArgumentException;
use SensitiveParameter;

final readonly class HmacSignatureVerifier
{
    public function __construct(
        #[SensitiveParameter]
        private string \$secret,
        private int \$maxSkewSeconds = 300,
    ) {
        if (\$this->secret === '') {
            throw new InvalidArgumentException('Тайният ключ за HMAC не може да е празен.');
        }
    }

    public function sign(string rawBody, int timestamp): string
    {
        return hash_hmac('sha256', \$timestamp . '.' . rawBody, this->secret);
    }

    public function verify(
        string \$rawBody,
        string \$timestampHeader,
        string \$signatureHeader,
        int \$nowTimestamp,
    ): bool {
        if (preg_match('/^\d{1,12}/', timestampHeader) !== 1) {
            return false;
        }

        timestamp = (int) timestampHeader;
        if (abs(\$nowTimestamp - timestamp) > this->maxSkewSeconds) {
            return false;
        }

        normalizedSignature = strtolower(trim(signatureHeader));
        if (preg_match('/^[a-f0-9]{64}/', normalizedSignature) !== 1) {
            return false;
        }

        expected = this->sign(rawBody, timestamp);

        return hash_equals(expected, normalizedSignature);
    }
}

final readonly class RateLimitDecision
{
    public function __construct(
        public bool \$allowed,
        public int \$limit,
        public int \$remaining,
        public int \$retryAfterSeconds,
    ) {}
}

final class TokenBucketRateLimiter
{
    /** @var array<string, array{tokens: float, updatedAt: float}> */
    private array \$buckets = [];

    public function __construct(
        private readonly int \$capacity,
        private readonly float \$refillTokensPerSecond,
    ) {
        if (\(this->capacity < 1 \vert{}\vert{}\)this->refillTokensPerSecond <= 0.0) {
            throw new InvalidArgumentException('Капацитетът и скоростта на попълване трябва да са положителни.');
        }
    }

    public function consume(string \$clientKey, float nowSeconds, float cost = 1.0): RateLimitDecision
    {
        \$state = \(this->buckets[\)clientKey] ?? [
            'tokens' => (float) \$this->capacity,
            'updatedAt' => \$nowSeconds,
        ];

        elapsed = max(0.0, nowSeconds - \(state['updatedAt']);\)tokens = min((float) this->capacity, state['tokens'] + (elapsed * this->refillTokensPerSecond));

        if (\$tokens >= \(cost) {\)remainingTokens = tokens - cost;
            \(this->buckets[\)clientKey] = [
                'tokens' => \$remainingTokens,
                'updatedAt' => \$nowSeconds,
            ];

            return new RateLimitDecision(
                allowed: true,
                limit: \$this->capacity,
                remaining: (int) floor(\$remainingTokens),
                retryAfterSeconds: 0,
            );
        }

        \(this->buckets[\)clientKey] = [
            'tokens' => \$tokens,
            'updatedAt' => \$nowSeconds,
        ];

        \$deficit = cost - tokens;
        \$retryAfter = max(1, (int) ceil(deficit / this->refillTokensPerSecond));

        return new RateLimitDecision(
            allowed: false,
            limit: \$this->capacity,
            remaining: 0,
            retryAfterSeconds: \$retryAfter,
        );
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp\Tests;

use DevLibrary\PhpHttp\HmacSignatureVerifier;
use DevLibrary\PhpHttp\TokenBucketRateLimiter;
use PHPUnit\Framework\TestCase;

final class AuthenticationAndRateLimitingTest extends TestCase
{
    public function testVerifiesValidHmacAndRejectsTamperedOrExpiredPayload(): void
    {
        \(verifier = new HmacSignatureVerifier('whsec_test_secret_key_123', maxSkewSeconds: 300);\)rawBody = '{"event":"invoice.paid","amount":4900}';
        \$now = 1_766_740_000;

        signature = verifier->sign(rawBody, now);

        self::assertTrue(\$verifier->verify(rawBody, (string) now, signature, now + 30));
        self::assertFalse(\$verifier->verify(rawBody . ' ', (string) now, signature, now + 30));
        self::assertFalse(\$verifier->verify(rawBody, (string) (now - 301), verifier->sign(rawBody, now - 301), now));
    }

    public function testEnforcesTokenBucketCapacityAndRefillsOverTime(): void
    {
        \$limiter = new TokenBucketRateLimiter(capacity: 2, refillTokensPerSecond: 0.5);

        first = limiter->consume('ip:192.0.2.10', nowSeconds: 100.0);
        second = limiter->consume('ip:192.0.2.10', nowSeconds: 100.0);
        blocked = limiter->consume('ip:192.0.2.10', nowSeconds: 100.0);

        self::assertTrue(\$first->allowed);
        self::assertSame(1, \$first->remaining);
        self::assertTrue(\$second->allowed);
        self::assertSame(0, \$second->remaining);
        self::assertFalse(\$blocked->allowed);
        self::assertSame(2, \$blocked->retryAfterSeconds);

        afterRefill = limiter->consume('ip:192.0.2.10', nowSeconds: 102.0);
        self::assertTrue(\$afterRefill->allowed);
    }
}
```

---

[⬅️ Предишна](04-04-00-Authentication-HMAC-And-Rate-Limiting.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-05-00-Outbound-HTTP-Clients-Timeouts-And-Idempotency.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
