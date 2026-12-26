[⬅️ 10-02-01. Rate Limiting, Quotas & Backpressure CheatSheet](10-02-01-Rate-Limiting-Quotas-And-Backpressure-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-03-01. Timeouts, Retries with Jitter & Circuit Breaker CheatSheet](10-03-01-Timeouts-Retries-And-Circuit-Breaker-CheatSheet.md)

---

# 10-03-00. Timeouts, Retries with Jitter & Circuit Breaker: Концепции

**Цел:** Предпазване на **PHP 8.3+** услугите от каскадни сривове и *retry бури*, когато външна зависимост стане бавна или временно недостъпна.

## 1. Трите състояния на Circuit Breaker

```text
   ┌──────────┐   N поредни грешки / висок error rate   ┌──────────┐
   │  CLOSED  │ ──────────────────────────────────────► │   OPEN   │
   └──────────┘                                         └──────────┘
        ▲                                                    │
        │  Успешна пробна заявка                             │ След cooldown (напр. 20 s)
        │                                                    ▼
        │                                              ┌───────────┐
        └───────────────────────────────────────────── │ HALF_OPEN │
                   Провал ──► обратно в OPEN           └───────────┘
```

## 2. Кога да повтаряш (retry) и кога да спреш веднага

| Ситуация | Повторение (Retry) | Причина |
| :--- | :--- | :--- |
| **`GET` / `PUT` / `POST` с `Idempotency-Key` + `502`/`503`/`504` или timeout** | Да (до `2–3` опита с full jitter) | Временна мрежова или транзиентна грешка, операцията е безопасна при повторно изпълнение |
| **`POST` без `Idempotency-Key` след read timeout** | Не | Сървърът може вече да е извършил плащането или записа |
| **`400`, `401`, `403`, `404`, `422`** | Не | Детерминирана клиентска грешка; повторният опит ще върне същия резултат |
| **`429 Too Many Requests`** | Само след пауза >= `Retry-After` | Незабавното повторение влошава претоварването |

## 3. Защо Full Jitter е задължителен при Exponential Backoff
* При чист exponential backoff (`200 ms`, `400 ms`, `800 ms`) хиляди клиенти, получили грешка в една и съща секунда, удрят зависимостта отново в синхронни вълни.
* **Full Jitter** избира случайното изчакване в диапазона `[0, min(capMs, baseMs * 2^(attempt - 1))]`, разпределяйки трафика равномерно във времето.

---

[⬅️ 10-02-01. Rate Limiting, Quotas & Backpressure CheatSheet](10-02-01-Rate-Limiting-Quotas-And-Backpressure-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-03-01. Timeouts, Retries with Jitter & Circuit Breaker CheatSheet](10-03-01-Timeouts-Retries-And-Circuit-Breaker-CheatSheet.md)

© 2026 Dev-Library / 10-03-00. Timeouts, Retries with Jitter & Circuit Breaker: Концепции
