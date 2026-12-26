[⬅️ Module 10: High-Concurrency Runtimes, API Gateways & Resilience](../Module-10/README.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-01-00. Idempotency-Key Протокол и Дедупликация на Заявки: Концепции](11-01-00-Idempotency-Key-Protocol-Concepts.md)

---

# 11-00. Module 11 Overview: Distributed Systems, Event-Driven Architecture & Multi-Tenancy

**Цел:** Проектиране на коректни бизнес процеси през няколко услуги и наематели (*tenants*) в **PHP 8.3+** — без двойни плащания, загубени събития, кръстосано изтичане на данни между клиенти или блокиращи разпределени транзакции.

## 🧭 Карта на модула

| Код | Тема | Какъв клас проблеми решава |
| :--- | :--- | :--- |
| **11-01** | **`Idempotency-Key` Протокол** | Двойно създаване на поръчки или таксуване при мрежови повторения |
| **11-02** | **Saga / Process Manager** | Многостъпкови процеси през отделни услуги с ясни компенсации при отказ |
| **11-03** | **Еволюция на Event Схеми** | Съвместимост между стари събития в опашките и нови версии на consumer-ите |
| **11-04** | **Multi-Tenancy Изолация (RLS)** | Защита срещу кръстосан достъп до чужди данни в споделена PostgreSQL база |
| **11-05** | **Eventual Consistency & Проекции** | Повторно изграждане (*replay*), out-of-order събития и дедупликация |
| **11-96..99** | **Справочен блок** | Оптимизации, cheat sheet, каталог на грешките, интервю въпроси и debugging |

## Поток на многонаемателна, идемпотентна бизнес операция

```text
POST /api/v1/orders (Idempotency-Key: k-91f2, Tenant: t-42)
   │
   ▼
1. Резервация на Idempotency-Key (tenant_id + key + SHA-256 на тялото)
   │
   ▼
2. Транзакция в PostgreSQL (SET LOCAL app.tenant_id = 't-42' ──► RLS защита)
   ├── запис на поръчката и състоянието на Saga-та
   └── запис на версионирано събитие в outbox таблицата
   │
   ▼
3. Асинхронни стъпки (резервация на наличност ──► плащане ──► проекция)
   └── при бизнес отказ: обратни идемпотентни компенсиращи команди
```

## Базови правила при разпределени процеси
1. **Предполагай доставка „поне веднъж“ (*at-least-once*):** И HTTP заявките с retry, и съобщенията от опашка могат да пристигнат два пъти или извън ред.
2. **Избягвай разпределен 2PC между независими бази:** Замени го с локална ACID транзакция + Outbox + Saga с компенсиращи действия.
3. **Изолацията на наемателя е на ниво база, не само по спомен в кода:** Всяка транзакция задава текущия `tenant_id` чрез `SET LOCAL`, а PostgreSQL Row-Level Security проверява достъпа автоматично.

---

[⬅️ Module 10: High-Concurrency Runtimes, API Gateways & Resilience](../Module-10/README.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-01-00. Idempotency-Key Протокол и Дедупликация на Заявки: Концепции](11-01-00-Idempotency-Key-Protocol-Concepts.md)

© 2026 Dev-Library / 11-00. Module 11 Overview: Distributed Systems, Event-Driven Architecture & Multi-Tenancy
