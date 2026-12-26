[⬅️ Module 10: High-Concurrency Runtimes, API Gateways & Resilience](../Module-10/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ Module 12: Capstone Production Reference Architecture](../Module-12/README.md)

---

# 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy

**Цел:** Проектиране на коректни бизнес процеси през няколко услуги и наематели (*tenants*) в **PHP 8.3+** — без двойни плащания, загубени събития, кръстосано изтичане на данни между клиенти или блокиращи разпределени транзакции.

## 🧭 Карта на файловете

| Код | Файл | Фокус |
| :--- | :--- | :--- |
| **11-00** | `11-00-Distributed-Systems-EDA-And-Multi-Tenancy-Overview.md` | Обзор на модула и граници на консистентност между услуги |
| **11-01** | `11-01-00` / `11-01-01` | `Idempotency-Key` протокол, хеш на заявката и съхранение на отговора |
| **11-02** | `11-02-00` / `11-02-01` | Saga / Process Manager (оркестрация срещу хореография) и компенсиращи действия |
| **11-03** | `11-03-00` / `11-03-01` | Еволюция на event схеми (upcasting, versioned payloads, tolerant reader) |
| **11-04** | `11-04-00` / `11-04-01` | Multi-tenancy изолация (PostgreSQL Row-Level Security, schema-per-tenant и DB-per-tenant) |
| **11-05** | `11-05-00` / `11-05-01` | Eventual consistency, read projections, replay и защита от out-of-order събития |
| **11-96** | `11-96-Performance-And-Optimizations.md` | Компромиси при RLS индекси, партидно обновяване на проекции и дедупликация |
| **11-97** | `11-97-Category-Cheat-Sheet.md` | Обобщена справка за модели на изолация, Saga стъпки и event метаданни |
| **11-98** | `11-98-Common-Errors-And-Fixes.md` | Липсващ `SET LOCAL app.tenant_id` при connection pooling, неидемпотентни компенсации и poison events |
| **11-99** | `11-99-Interview-QA-Traps-And-Debugging.md` | Senior въпроси, скрити капани и проследяване на разпределени процеси |

## Препоръчителен ред на четене
1. Започни с **`11-00`** за избора между локална транзакция и асинхронна координация.
2. Покрий идемпотентността и процесите (`11-01` до `11-03`), след това tenant изолацията и проекциите (`11-04`, `11-05`).
3. Ползвай **`11-96`–`11-99`** при проектиране на B2B SaaS и междусервизни потоци.

---

[⬅️ Module 10: High-Concurrency Runtimes, API Gateways & Resilience](../Module-10/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ Module 12: Capstone Production Reference Architecture](../Module-12/README.md)

© 2026 Dev-Library / Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy
