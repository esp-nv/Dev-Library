[⬅️ Module 09: Security Hardening, Auth & Deployment](../Module-09/README.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-01-00. Long-Running PHP Runtimes (FrankenPHP, RoadRunner, Swoole): Концепции](10-01-00-Long-Running-PHP-Runtimes-Concepts.md)

---

# 10-00. Module 10 Overview: High-Concurrency Runtimes, API Gateways & Resilience

**Цел:** Изграждане на устойчиви на пиково натоварване **PHP 8.3+** услуги чрез дългоживеещи worker runtime-и, контрол на трафика на входа, предвидими механизми за възстановяване при отказ на зависимости, версиониране на публичните договори и проверено възстановяване след авария.

## 🧭 Карта на модула

| Код | Тема | Какъв оперативен проблем решава |
| :--- | :--- | :--- |
| **10-01** | **Long-Running PHP Runtimes (FrankenPHP, RoadRunner, Swoole)** | Премахва повторното зареждане на фреймуърка и DI контейнера на всяка заявка |
| **10-02** | **Rate Limiting, Quotas & Backpressure** | Предпазва API-то и базата данни от трафикови пикове и шумни клиенти |
| **10-03** | **Timeouts, Retries with Jitter & Circuit Breaker** | Спира каскадните сривове и retry бурите при бавна външна зависимост |
| **10-04** | **API Versioning & Backward Compatibility** | Позволява еволюция на договорите без чупене на активни клиенти |
| **10-05** | **Disaster Recovery, PITR & Game-Day Testing** | Гарантира измеримо възстановяване на данните в рамките на RPO и RTO |
| **10-96..99** | **Справочен блок** | Оптимизации, cheat sheet, каталог на грешките, интервю въпроси и debugging |

## Защитна верига при пиково натоварване и частичен отказ

```text
Входящ трафик
   │
   ▼
1. Edge / Rate Limiter (Token Bucket / Sliding Window в Redis ──► 429 + Retry-After)
   │
   ▼
2. Long-Running PHP Worker (зареден DI контейнер, стриктно нулиране на per-request state)
   │
   ▼
3. Изходящ клиент (Timeout budget + Circuit Breaker + Retry само за идемпотентни операции)
   │
   ▼
4. Данни и възстановяване (WAL архив + PostgreSQL PITR + редовни restore проверки)
```

## Основни правила за устойчивост
1. **Всяка заявка има краен бюджет от време:** Нито едно мрежово извикване не остава без connect timeout и общ timeout.
2. **Отказвай бързо и предвидимо при претоварване:** Връщането на `429 Too Many Requests` или `503 Service Unavailable` с `Retry-After` пази опашките от лавинообразно запълване.
3. **Несъхранявай заявково състояние в глобален или статичен обхват:** При дългоживеещ worker паметта живее между хиляди заявки и всяко забравено поле води до теч на RAM или смесване на данни между потребители.

---

[⬅️ Module 09: Security Hardening, Auth & Deployment](../Module-09/README.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-01-00. Long-Running PHP Runtimes (FrankenPHP, RoadRunner, Swoole): Концепции](10-01-00-Long-Running-PHP-Runtimes-Concepts.md)

© 2026 Dev-Library / 10-00. Module 10 Overview: High-Concurrency Runtimes, API Gateways & Resilience
