[⬅️ 08-05-01. Profiling With Xdebug And Blackfire CheatSheet](08-05-01-Profiling-With-Xdebug-And-Blackfire-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-97. PHP Observability, Caching & Profiling Category Cheat Sheet](08-97-Category-Cheat-Sheet.md)

---

# 08-96. PHP Observability, Caching & Profiling Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на най-честите проблеми при кеширане в **Redis**, телеметрия и продукционна настройка на **PHP 8.3+** (cache stampede при изтичане на горещ ключ, N мрежови извиквания вместо `mGet`, проверка на файловата система от OPcache при всяка заявка и 100% запис на trace данни при висок трафик).

## 🧭 Съдържание на темата
* [1. Оптимизация 1: Наивен cache-aside срещу single-flight lock + TTL jitter](#1-оптимизация-1-наивен-cache-aside-срещу-single-flight-lock--ttl-jitter)
* [2. Оптимизация 2: Цикъл от `$redis->get()` срещу партиден `mGet()`](#2-оптимизация-2-цикъл-от-redis-get-срещу-партиден-mget)
* [3. Оптимизация 3: `opcache.validate_timestamps=1` срещу `0` + preload в продукция](#3-оптимизация-3-opcachevalidate_timestamps1-срещу-0--preload-в-продукция)
* [4. Оптимизация 4: 100% distributed tracing срещу sampling + запис на всички грешки](#4-оптимизация-4-100-distributed-tracing-срещу-sampling--запис-на-всички-грешки)

---

## 1. ОПТИМИЗАЦИЯ 1: НАИВЕН CACHE-ASIDE СРЕЩУ SINGLE-FLIGHT LOCK + TTL JITTER

### Блок-схема на проблема и решението:
```text
❌ CACHE STAMPEDE (горещ ключ изтича едновременно за 500 паралелни заявки):
   500 заявки виждат miss ──► 500 тежки SQL заявки удрят БД в една и съща секунда!

✅ SINGLE-FLIGHT LOCK + TTL JITTER:
   Заявка 1 взема NX lock ──► преизчислява 1 път ──► записва с TTL + random(0..10%)
   Заявки 2..500 изчакват 40 ms ──► четат готовия ключ от Redis!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

final class ResilientCache
{
    public function __construct(
        private readonly \Redis $redis,
    ) {}

    /** @param callable(): string $loader */
    public function remember(string $key, int $baseTtlSeconds, callable $loader): string
    {
        $cached = $this->redis->get($key);
        if (is_string($cached)) {
            return $cached;
        }

        $lockKey = 'lock:' . $key;
        $ownerToken = bin2hex(random_bytes(8));

        if ($this->redis->set($lockKey, $ownerToken, ['nx', 'px' => 5_000]) === true) {
            try {
                $fresh = $loader();
                $jitter = random_int(0, max(1, intdiv($baseTtlSeconds, 10)));
                $this->redis->setex($key, $baseTtlSeconds + $jitter, $fresh);

                return $fresh;
            } finally {
                $releaseLua = 'if redis.call("get", KEYS[1]) == ARGV[1] then return redis.call("del", KEYS[1]) else return 0 end';
                $this->redis->eval($releaseLua, [$lockKey, $ownerToken], 1);
            }
        }

        usleep(40_000);
        $retry = $this->redis->get($key);

        return is_string($retry) ? $retry : $loader();
    }
}
```
*   **Защо е по-добре:** Само един процес преизчислява стойността при изтичане, `ownerToken` в Lua скрипта не позволява бавен процес да изтрие чужд lock, а случайният jitter разпределя бъдещите изтичания във времето.

---

## 2. ОПТИМИЗАЦИЯ 2: ЦИКЪЛ ОТ `$REDIS->GET()` СРЕЩУ ПАРТИДЕН `MGET()`

### Блок-схема на мрежовото време:
```text
❌ 60 ОТДЕЛНИ GET ЗАЯВКИ (при 0.4 ms RTT):
   60 × 0.4 ms = 24 ms само в чакане на мрежата

✅ 1 ПАРТИДЕН MGET ЗА 60 КЛЮЧА:
   1 × 0.5 ms = 0.5 ms общо!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

/**
 * @param list<string> $keys
 * @return array<string, string|null>
 */
function fetchMany(\Redis $redis, array $keys): array
{
    if ($keys === []) {
        return [];
    }

    $values = $redis->mGet($keys);
    $result = [];

    foreach ($keys as $index => $key) {
        $raw = $values[$index] ?? false;
        $result[$key] = is_string($raw) ? $raw : null;
    }

    return $result;
}
```
*   **Защо е по-добре:** Свива десетки последователни round-trip-ове до една команда и пази ниска латентност при списъци и каталози.

---

## 3. ОПТИМИЗАЦИЯ 3: `OPCACHE.VALIDATE_TIMESTAMPS=1` СРЕЩУ `0` + PRELOAD В ПРОДУКЦИЯ

### Блок-схема на изпълнението:
```text
❌ validate_timestamps=1 (всяка заявка проверява mtime на стотици PHP файлове):
   Стотици stat() системни извиквания на всеки HTTP request

✅ validate_timestamps=0 + неизменим deploy + reload на PHP-FPM:
   Байткодът се чете директно от споделената памет без дискови проверки!
```

### Конфигурация:
```ini
opcache.enable=1
opcache.memory_consumption=256
opcache.interned_strings_buffer=32
opcache.max_accelerated_files=20000
opcache.validate_timestamps=0
opcache.preload=/srv/app/config/preload.php
opcache.preload_user=www-data
```
*   **Защо е по-добре:** В контейнерна среда файловете не се редактират на живо; при нов release се вдига нов контейнер или се презарежда PHP-FPM.

---

## 4. ОПТИМИЗАЦИЯ 4: 100% DISTRIBUTED TRACING СРЕЩУ SAMPLING + ЗАПИС НА ВСИЧКИ ГРЕШКИ

### Блок-схема на потока от телеметрия:
```text
❌ 100% ЗАПИС ПРИ 2 000 req/s:
   Огромен мрежов трафик и сметка за съхранение на милиони еднакви 200 OK заявки

✅ HEAD SAMPLING (5% нормален трафик) + TAIL SAMPLING (100% грешки и бавни заявки > 500 ms):
   Ниска цена и пълна видимост при всеки реален инцидент!
```

---

## 5. БЪРЗ ОДИТ НА ОПТИМИЗАЦИИТЕ В OBSERVABILITY, CACHING & PROFILING

| Сценарий | Бавен подход | Оптимизиран подход | Печалба |
| :--- | :--- | :--- | :--- |
| **Горещ ключ в Redis** | Еднакъв TTL без lock | Single-flight NX lock + TTL jitter | Спира cache stampede |
| **Зареждане на списък от кеша** | Цикъл от `get()` | Еднократен `mGet()` | 1 мрежов round-trip |
| **OPcache в продукция** | `validate_timestamps=1` | `validate_timestamps=0` + preload | Без `stat()` при всяка заявка |
| **Distributed tracing** | 100% от всички заявки | 5% нормални + 100% грешки/бавни | Предвидим разход без слепи петна |
| **Отрицателни отговори (404)** | Всеки път удря БД | Кратко кеширане (`30–60 s`) на празен резултат | Пази БД при сканиране на невалидни ID-та |

---

[⬅️ 08-05-01. Profiling With Xdebug And Blackfire CheatSheet](08-05-01-Profiling-With-Xdebug-And-Blackfire-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-97. PHP Observability, Caching & Profiling Category Cheat Sheet](08-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 08-96. PHP Observability, Caching & Profiling Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
