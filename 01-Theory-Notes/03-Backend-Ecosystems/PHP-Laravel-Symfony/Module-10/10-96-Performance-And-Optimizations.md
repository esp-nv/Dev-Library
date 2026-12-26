[⬅️ 10-05-01. Disaster Recovery, PITR & Game-Day Testing CheatSheet](10-05-01-Disaster-Recovery-PITR-And-Game-Day-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-97. High-Concurrency Runtimes & Resilience Category Cheat Sheet](10-97-Category-Cheat-Sheet.md)

---

# 10-96. High-Concurrency Runtimes, API Gateways & Resilience Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на ключовите производителностни компромиси при **PHP 8.3+** worker runtime-и, контрол на трафика в **Redis**, бюджети за таймаути и предотвратяване на *retry amplification* при верижни извиквания.

## 🧭 Съдържание на темата
* [1. Оптимизация 1: Пълен bootstrap на всяка заявка срещу worker mode с `reset()`](#1-оптимизация-1-пълен-bootstrap-на-всяка-заявка-срещу-worker-mode-с-reset)
* [2. Оптимизация 2: Повторения на всеки слой (retry amplification) срещу retry само на границата](#2-оптимизация-2-повторения-на-всеки-слой-retry-amplification-срещу-retry-само-на-границата)
* [3. Оптимизация 3: `GET` + `SET` rate limiter в Redis срещу атомарен Lua Token Bucket](#3-оптимизация-3-get--set-rate-limiter-в-redis-срещу-атомарен-lua-token-bucket)
* [4. Оптимизация 4: Еднакви дълги таймаути навсякъде срещу низходящ timeout budget](#4-оптимизация-4-еднакви-дълги-таймаути-навсякъде-срещу-низходящ-timeout-budget)

---

## 1. ОПТИМИЗАЦИЯ 1: ПЪЛЕН BOOTSTRAP НА ВСЯКА ЗАЯВКА СРЕЩУ WORKER MODE С `RESET()`

### Блок-схема на цената на заявка:
```text
❌ PHP-FPM ПРИ ТЕЖЪК DI КОНТЕЙНЕР:
   Заявка ──► 12–25 ms зареждане на конфигурация, маршрути и услуги ──► 4 ms бизнес логика

✅ WORKER MODE (FrankenPHP / RoadRunner) С РЕЦИКЛИРАНЕ НА ВСЕКИ 1 000 ЗАЯВКИ:
   Старт  ──► 18 ms веднъж при вдигане на worker-а
   Заявка ──► 4 ms бизнес логика + < 0.2 ms reset() на per-request услугите!
```
*   **Защо е по-добре:** Премахва фиксирания CPU разход за инициализация на леки, чести API заявки и намалява p95 латентността без промяна в домейновия код.

---

## 2. ОПТИМИЗАЦИЯ 2: ПОВТОРЕНИЯ НА ВСЕКИ СЛОЙ (RETRY AMPLIFICATION) СРЕЩУ RETRY САМО НА ГРАНИЦАТА

### Блок-схема на умножаването на трафика при отказ:
```text
❌ 3 СЛОЯ × 3 ОПИТА ВСЕКИ:
   Gateway (3x) ──► Orders API (3x) ──► Billing API (3x) = 27 заявки към вече паднала услуга!

✅ RETRY САМО В ЕДИН СЛОЙ (ДО 2 ПОВТОРЕНИЯ) + CIRCUIT BREAKER:
   Gateway (1x, timeout 3.0 s) ──► Orders API (до 2 retry с full jitter, бюджет 2.2 s)
   При поредни грешки Circuit Breaker отваря веригата и връща бърз fallback / 503!
```
*   **Защо е по-добре:** Предотвратява самопричинен DDoS върху деградирана зависимост и ускорява възстановяването ѝ.

---

## 3. ОПТИМИЗАЦИЯ 3: `GET` + `SET` RATE LIMITER В REDIS СРЕЩУ АТОМАРЕН LUA TOKEN BUCKET

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

final readonly class AtomicRateCheck
{
    public function __construct(
        private \Redis \$redis,
    ) {}

    /** @return array{allowed: bool, remaining: int} */
    public function allowFixedWindow(string \$key, int limit, int windowSeconds): array
    {
        \$script = <<<'LUA'
            local current = redis.call("INCR", KEYS[1])
            if current == 1 then
                redis.call("EXPIRE", KEYS[1], tonumber(ARGV[1]))
            end
            return current
            LUA;

        \$count = (int) this->redis->eval(script, [key, windowSeconds], 1);

        return [
            'allowed' => count <= limit,
            'remaining' => max(0, limit - count),
        ];
    }
}
```
*   **Защо е по-добре:** Елиминира едновременно race condition между паралелни worker-и и риска ключът да остане без `TTL`, ако процесът спре между `INCR` и `EXPIRE`.

---

## 4. ОПТИМИЗАЦИЯ 4: ЕДНАКВИ ДЪЛГИ ТАЙМАУТИ НАВСЯКЪДЕ СРЕЩУ НИЗХОДЯЩ TIMEOUT BUDGET

| Слой | Таймаут бюджет | Причина |
| :--- | :--- | :--- |
| **Reverse Proxy / API Gateway** | `5.0 s` | Най-външната граница към клиента |
| **PHP HTTP Handler (оставащ бюджет)** | `4.0 s` | Оставя време за сериализация и запис на лог |
| **Изходящо HTTP извикване (connect + total)** | `0.5 s` / `2.0 s` | Не позволява една бавна зависимост да изяде целия бюджет |
| **PostgreSQL `statement_timeout`** | `1.5 s` (OLTP) | Освобождава връзката от пула преди клиентът да се откаже |

---

[⬅️ 10-05-01. Disaster Recovery, PITR & Game-Day Testing CheatSheet](10-05-01-Disaster-Recovery-PITR-And-Game-Day-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-97. High-Concurrency Runtimes & Resilience Category Cheat Sheet](10-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 10-96. High-Concurrency Runtimes, API Gateways & Resilience Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
