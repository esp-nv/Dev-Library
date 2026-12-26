[⬅️ 10-01-01. Long-Running PHP Runtimes CheatSheet](10-01-01-Long-Running-PHP-Runtimes-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-02-01. Rate Limiting, Quotas & Backpressure CheatSheet](10-02-01-Rate-Limiting-Quotas-And-Backpressure-CheatSheet.md)

---

# 10-02-00. Rate Limiting, Quotas & Backpressure: Концепции

**Цел:** Предпазване на API-то и вътрешните ресурси от претоварване чрез атомарен **Token Bucket** в **Redis**, разделяне на краткосрочните лимити от тарифните квоти и прилагане на backpressure към производителите.

## 1. Сравнение на алгоритмите за ограничаване на трафика

| Алгоритъм | Поведение на границата на прозореца | Памет в Redis на ключ | Кога да го избереш |
| :--- | :--- | :--- | :--- |
| **Fixed Window** | Позволява двоен пик на границата между два прозореца | 1 цяло число (`O(1)`) | Груба защита с ниска цена |
| **Token Bucket** | Позволява контролиран кратък burst до `capacity`, после плавен `refill_rate` | 2 числа: `tokens`, `ts` (`O(1)`) | Стандартен избор за публични REST API-та |
| **Sliding Window Log** | Точно броене без граничен пик | Sorted Set по заявки (`O(N)`) | Строги лимити за чувствителни действия (вход, OTP) |

## 2. Разделение по ключ и поведение при отказ на Redis

```text
Ключ за ограничаване:
   Неавтентикирани маршрути (login, signup) ──► rl:ip:{client_ip}:{route}
   Автентикирани API клиенти               ──► rl:tenant:{tenant_id}:{tier}

Отговор при изчерпан лимит:
   HTTP/1.1 429 Too Many Requests
   Retry-After: 12
   RateLimit-Limit: 60
   RateLimit-Remaining: 0
```

* **Rate limit срещу Quota:** Rate limit пази инфраструктурата в рамките на секунди или минути (напр. `60 req/min`); quota управлява бизнес плана за ден или месец (напр. `100 000 заявки/месец`).
* **Fail-open срещу Fail-closed при недостъпен Redis:** За общ каталог е по-добре да пропуснеш трафика (*fail-open*) с логнат `Warning` и метрика, докато за `/auth/login` и изпращане на SMS е по-сигурно да ограничиш строго (*fail-closed* или локален in-process резервен лимит).

---

[⬅️ 10-01-01. Long-Running PHP Runtimes CheatSheet](10-01-01-Long-Running-PHP-Runtimes-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-02-01. Rate Limiting, Quotas & Backpressure CheatSheet](10-02-01-Rate-Limiting-Quotas-And-Backpressure-CheatSheet.md)

© 2026 Dev-Library / 10-02-00. Rate Limiting, Quotas & Backpressure: Концепции
