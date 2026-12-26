[⬅️ 10-96. High-Concurrency Runtimes & Resilience Оптимизации](10-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-98. High-Concurrency Runtimes & Resilience Common Errors & Fixes](10-98-Common-Errors-And-Fixes.md)

---

# 10-97. High-Concurrency Runtimes, API Gateways & Resilience Category Cheat Sheet: Пълно обобщение по категории

**Цел:** Бърза продукционна справка за стандартните HTTP заглавки при ограничаване и deprecation, стартови стойности за resilience параметри и изчисляване на оставащ времеви бюджет (*deadline propagation*).

## 🧭 Съдържание по категории
* [1. Категория 1: HTTP заглавки за Rate Limiting и API Lifecycle](#1-категория-1-http-заглавки-за-rate-limiting-и-api-lifecycle)
* [2. Категория 2: Стартови стойности за устойчивост (OLTP API)](#2-категория-2-стартови-стойности-за-устойчивост-oltp-api)
* [3. Категория 3: Обект `DeadlineBudget` за предаване на оставащ таймаут](#3-категория-3-обект-deadlinebudget-за-предаване-на-оставащ-таймаут)

---

## 1. КАТЕГОРИЯ 1: HTTP ЗАГЛАВКИ ЗА RATE LIMITING И API LIFECYCLE

| Заглавка | Примерен формат | Значение |
| :--- | :--- | :--- |
| **`Retry-After`** | `12` (секунди) или HTTP дата | Колко време да изчака клиентът при `429` или `503` |
| **`RateLimit-Limit`** | `60` | Максимален капацитет за текущия прозорец / bucket |
| **`RateLimit-Remaining`** | `14` | Оставащи налични единици |
| **`Deprecation`** | `@1798243200` | Моментът, от който версията е обявена за остаряла |
| **`Sunset`** | `Wed, 30 Jun 2027 23:59:59 GMT` | Датата, след която маршрутът спира работа (`410 Gone`) |

---

## 2. КАТЕГОРИЯ 2: СТАРТОВИ СТОЙНОСТИ ЗА УСТОЙЧИВОСТ (OLTP API)

| Параметър | Препоръчителна начална стойност | Бележка |
| :--- | :--- | :--- |
| **Worker `max_requests`** | `500` – `1 500` | Рециклира worker-а преди натрупване на фрагментирана RAM |
| **Connect timeout** | `300 ms` – `800 ms` | Бързо откриване на недостъпен хост |
| **Retry опити** | `2` (общо `3` опита) с full jitter | Само за идемпотентни операции и транзиентни грешки |
| **Circuit Breaker праг** | `5` поредни грешки, `20 s` cooldown | Една пробна заявка в `HALF_OPEN` |
| **PostgreSQL `archive_timeout`** | `60 s` | Горна граница за RPO при нисък трафик |

---

## 3. КАТЕГОРИЯ 3: ОБЕКТ `DEADLINEBUDGET` ЗА ПРЕДАВАНЕ НА ОСТАВАЩ ТАЙМАУТ

```php
<?php

declare(strict_types=1);

final readonly class DeadlineBudget
{
    private function __construct(
        private int \$deadlineNs,
    ) {}

    public static function fromMilliseconds(int \$budgetMs): self
    {
        return new self(hrtime(true) + (\$budgetMs * 1_000_000));
    }

    public function remainingSeconds(float \$capSeconds): float
    {
        remainingSec = (this->deadlineNs - hrtime(true)) / 1_000_000_000;
        if (\$remainingSec <= 0.0) {
            throw new \RuntimeException('Времевият бюджет на заявката е изчерпан.');
        }

        return min(capSeconds, remainingSec);
    }
}
```

---

[⬅️ 10-96. High-Concurrency Runtimes & Resilience Оптимизации](10-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-98. High-Concurrency Runtimes & Resilience Common Errors & Fixes](10-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 10-97. High-Concurrency Runtimes, API Gateways & Resilience Category Cheat Sheet: Пълно обобщение по категории

