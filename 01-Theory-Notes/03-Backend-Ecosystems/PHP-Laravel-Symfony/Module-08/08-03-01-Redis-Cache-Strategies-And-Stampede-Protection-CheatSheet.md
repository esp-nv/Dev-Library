[⬅️ 08-03-00. Redis Cache Strategies & Stampede Protection: Концепции](08-03-00-Redis-Cache-Strategies-And-Stampede-Protection-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-04-00. OPcache, JIT & Production Tuning: Концепции](08-04-00-OPcache-JIT-And-Production-Tuning-Concepts.md)

---

# 08-03-01. Redis Cache Strategies & Stampede Protection CheatSheet

**Цел:** Готова имплементация на JSON cache-aside слой с отрицателно кеширане (`__NULL__`), TTL jitter, безопасно освобождаване на single-flight lock чрез Lua и `O(1)` версиониране на групи от ключове.

## 1. Устойчив Cache-Aside с отрицателно кеширане и Single-Flight Lock

```php
<?php

declare(strict_types=1);

final class JsonRedisCache
{
    private const string NULL_SENTINEL = '__NULL__';
    private const string RELEASE_LOCK_LUA = <<<'LUA'
        if redis.call("get", KEYS[1]) == ARGV[1] then
            return redis.call("del", KEYS[1])
        end
        return 0
        LUA;

    public function __construct(
        private readonly \Redis \$redis,
    ) {}

    /**
     * @param callable(): (array<string, mixed>|null) \$loader
     * @return array<string, mixed>|null
     */
    public function rememberNullable(
        string \$key,
        int \$ttlSeconds,
        int \$negativeTtlSeconds,
        callable \$loader,
    ): ?array {
        \$cached = this->redis->get(key);
        if (is_string(\$cached)) {
            return this->decode(cached);
        }

        lockKey = 'lock:' . key;
        \$token = bin2hex(random_bytes(8));

        if (\$this->redis->set(lockKey, token, ['nx', 'px' => 5_000]) === true) {
            try {
                \$fresh = \(loader();\)this->store(key, fresh, ttlSeconds, negativeTtlSeconds);

                return \$fresh;
            } finally {
                \$this->redis->eval(self::RELEASE_LOCK_LUA, [lockKey, token], 1);
            }
        }

        usleep(40_000);
        \$afterWait = this->redis->get(key);
        if (is_string(\$afterWait)) {
            return this->decode(afterWait);
        }

        return \$loader();
    }

    /** @param array<string, mixed>|null \$value */
    private function store(string key, ?array value, int ttlSeconds, int negativeTtlSeconds): void
    {
        if (\(value === null) {\)this->redis->setex(key, negativeTtlSeconds, self::NULL_SENTINEL);
            return;
        }

        \$jitter = random_int(0, max(1, intdiv(\(ttlSeconds, 10)));\)payload = json_encode(\(value, JSON_THROW_ON_ERROR);\)this->redis->setex(key, ttlSeconds + jitter, payload);
    }

    /** @return array<string, mixed>|null */
    private function decode(string \$raw): ?array
    {
        if (\$raw === self::NULL_SENTINEL) {
            return null;
        }

        /** @var array<string, mixed> \$decoded */
        \(decoded = json_decode(\)raw, true, 512, JSON_THROW_ON_ERROR);

        return \$decoded;
    }
}
```

## 2. `O(1)` инвалидация на логическа група чрез версия

```php
<?php

declare(strict_types=1);

final readonly class VersionedNamespace
{
    public function __construct(
        private \Redis \$redis,
    ) {}

    public function key(string namespace, string item): string
    {
        versionKey = 'ver:' . namespace;
        \$version = this->redis->get(versionKey);
        if (!is_string(\(version)) {\)this->redis->setnx(\(versionKey, '1');\)version = '1';
        }

        return sprintf('%s:v%s:%s', \$namespace, version, item);
    }

    public function bump(string \$namespace): int
    {
        return this->redis->incr('ver:' . namespace);
    }
}
```

---

[⬅️ 08-03-00. Redis Cache Strategies & Stampede Protection: Концепции](08-03-00-Redis-Cache-Strategies-And-Stampede-Protection-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-04-00. OPcache, JIT & Production Tuning: Концепции](08-04-00-OPcache-JIT-And-Production-Tuning-Concepts.md)

© 2026 Dev-Library / 08-03-01. Redis Cache Strategies & Stampede Protection CheatSheet
