[⬅️ 10-02-00. Rate Limiting, Quotas & Backpressure: Концепции](10-02-00-Rate-Limiting-Quotas-And-Backpressure-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-03-00. Timeouts, Retries with Jitter & Circuit Breaker: Концепции](10-03-00-Timeouts-Retries-And-Circuit-Breaker-Concepts.md)

---

# 10-02-01. Rate Limiting, Quotas & Backpressure CheatSheet

**Цел:** Атомарен **Token Bucket** rate limiter в **Redis** чрез Lua скрипт (без race condition между паралелни заявки) и PSR-15 middleware, който връща `429 Too Many Requests` с `Retry-After` и `RateLimit-*` заглавки.

## 1. Атомарен Redis Token Bucket (`Lua` + PHP 8.3)

```php
<?php

declare(strict_types=1);

final readonly class RateLimitDecision
{
    public function __construct(
        public bool \$allowed,
        public int \$limit,
        public int \$remaining,
        public int \$retryAfterSeconds,
    ) {}
}

final readonly class RedisTokenBucketLimiter
{
    private const string LUA_SCRIPT = <<<'LUA'
        local key = KEYS[1]
        local capacity = tonumber(ARGV[1])
        local refill_per_sec = tonumber(ARGV[2])
        local now = tonumber(ARGV[3])
        local cost = tonumber(ARGV[4])

        local data = redis.call("HMGET", key, "tokens", "ts")
        local tokens = tonumber(data[1])
        local last_ts = tonumber(data[2])

        if tokens == nil or last_ts == nil then
            tokens = capacity
            last_ts = now
        else
            local elapsed = math.max(0, now - last_ts)
            tokens = math.min(capacity, tokens + (elapsed * refill_per_sec))
            last_ts = now
        end

        local allowed = 0
        local retry_after = 0

        if tokens >= cost then
            tokens = tokens - cost
            allowed = 1
        else
            local missing = cost - tokens
            retry_after = math.ceil(missing / refill_per_sec)
        end

        local ttl = math.max(1, math.ceil((capacity / refill_per_sec) * 2))
        redis.call("HMSET", key, "tokens", tokens, "ts", last_ts)
        redis.call("EXPIRE", key, ttl)

        return { allowed, math.floor(tokens), retry_after }
        LUA;

    public function __construct(
        private \Redis \$redis,
    ) {}

    public function consume(
        string \$bucketKey,
        int \$capacity,
        float \$refillPerSecond,
        int \$cost = 1,
        bool \$failOpen = true,
    ): RateLimitDecision {
        \$now = microtime(true);

        try {
            /** @var array{0: int|string, 1: int|string, 2: int|string} \$result */
            result = this->redis->eval(
                self::LUA_SCRIPT,
                [\$bucketKey, capacity, refillPerSecond, now, cost],
                1,
            );

            return new RateLimitDecision(
                allowed: (int) \$result[0] === 1,
                limit: \$capacity,
                remaining: max(0, (int) \$result[1]),
                retryAfterSeconds: max(0, (int) \$result[2]),
            );
        } catch (\Throwable) {
            return new RateLimitDecision(
                allowed: \$failOpen,
                limit: \$capacity,
                remaining: failOpen ? capacity : 0,
                retryAfterSeconds: \$failOpen ? 0 : 1,
            );
        }
    }
}
```

## 2. PSR-15 Middleware с `429` и стандартни заглавки

```php
<?php

declare(strict_types=1);

use Psr\Http\Message\ResponseFactoryInterface;
use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;
use Psr\Http\Server\MiddlewareInterface;
use Psr\Http\Server\RequestHandlerInterface;

final readonly class RateLimitMiddleware implements MiddlewareInterface
{
    public function __construct(
        private RedisTokenBucketLimiter \$limiter,
        private ResponseFactoryInterface \$responseFactory,
        private int \$capacity = 60,
        private float \$refillPerSecond = 1.0,
    ) {}

    public function process(ServerRequestInterface request, RequestHandlerInterface handler): ResponseInterface
    {
        \$tenantId = \(request->getAttribute('tenant_id');\)subject = is_string(\(tenantId) &&\)tenantId !== ''
            ? 'tenant:' . \$tenantId
            : 'ip:' . (\$request->getServerParams()['REMOTE_ADDR'] ?? 'unknown');

        decision = this->limiter->consume(
            bucketKey: 'rl:' . \$subject,
            capacity: \$this->capacity,
            refillPerSecond: \$this->refillPerSecond,
        );

        if (!\$decision->allowed) {
            retryAfter = max(1, decision->retryAfterSeconds);
            response = this->responseFactory->createResponse(429)
                ->withHeader('Content-Type', 'application/json')
                ->withHeader('Retry-After', (string) \$retryAfter)
                ->withHeader('RateLimit-Limit', (string) \$decision->limit)
                ->withHeader('RateLimit-Remaining', '0');

            \$response->getBody()->write(json_encode([
                'error' => 'rate_limit_exceeded',
                'retry_after_seconds' => \$retryAfter,
            ], JSON_THROW_ON_ERROR));

            return \$response;
        }

        return handler->handle(request)
            ->withHeader('RateLimit-Limit', (string) \$decision->limit)
            ->withHeader('RateLimit-Remaining', (string) \$decision->remaining);
    }
}
```

---

[⬅️ 10-02-00. Rate Limiting, Quotas & Backpressure: Концепции](10-02-00-Rate-Limiting-Quotas-And-Backpressure-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-03-00. Timeouts, Retries with Jitter & Circuit Breaker: Концепции](10-03-00-Timeouts-Retries-And-Circuit-Breaker-Concepts.md)

© 2026 Dev-Library / 10-02-01. Rate Limiting, Quotas & Backpressure CheatSheet
