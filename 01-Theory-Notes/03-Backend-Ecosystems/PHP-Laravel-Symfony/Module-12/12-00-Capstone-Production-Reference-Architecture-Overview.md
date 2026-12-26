[⬅️ Назад към 🐘 Module 12 Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-01-00. Структура на хранилището, модулен монолит и DI контейнер](12-01-00-Repository-Structure-Modular-Monolith-And-DI.md)

---

# 12-00. Capstone Production Reference Architecture: Пълна архитектурна схема, граници на модулите и ключови ADR решения

**Цел:** Обединяване на правилата от `Module 01`–`Module 11` в една референтна **PHP 8.3+** продукционна платформа (`OrderFlow`) с ясни граници, предсказуема латентност и проследим жизнен цикъл на всяка заявка.

## 🧭 Съдържание на темата
* [1. Пълна архитектурна схема](#1-пълна-архитектурна-схема)
* [2. Граници на модулите и собственост върху данните](#2-граници-на-модулите-и-собственост-върху-данните)
* [3. Ключови ADR решения](#3-ключови-adr-решения)

---

## 1. ПЪЛНА АРХИТЕКТУРНА СХЕМА

```text
[Клиент]
   │  HTTPS + JWT + Idempotency-Key + traceparent
   ▼
[Reverse Proxy / Edge: TLS, timeouts, request size limit]
   │
   ▼
[PHP 8.3+ HTTP Runtime]
   ├──► Redis (rate limiting, краткотраен кеш)
   └──► PostgreSQL 16+ (FORCE RLS, idempotency_keys, домейнови таблици, outbox_events)
                                                               │
                                                               ▼
                                          [Outbox Relay Worker (SKIP LOCKED)]
                                                               │
                                                               ▼
                                          [Broker] ──► [Billing Worker]
                                                   └──► [Projections Worker]
```

## 2. ГРАНИЦИ НА МОДУЛИТЕ И СОБСТВЕНОСТ ВЪРХУ ДАННИТЕ

| Модул | Собствени таблици | Публичен договор към други модули |
| :--- | :--- | :--- |
| **`Ordering`** | `orders`, `order_lines`, `outbox_events` | Команди и събития `order.placed` (`v1`), `order.cancelled` (`v1`) |
| **`Billing`** | `invoices`, `payments`, `processed_events` | Реагира асинхронно на събития от `Ordering` |
| **`Catalog`** | `products`, `price_snapshots` | Read-only интерфейс за проверка на SKU и единична цена |
| **`SharedKernel`** | Няма бизнес таблици | `TenantId`, `EventEnvelope`, `TenantTransactionRunner`, `Clock` |

*   **Правило за изолация:** Никой модул не изпълнява `JOIN`, `INSERT` или `UPDATE` директно върху таблици на друг модул.

## 3. КЛЮЧОВИ ADR РЕШЕНИЯ

| ADR | Решение | Основен компромис |
| :--- | :--- | :--- |
| **ADR-001** | Модулен монолит в едно хранилище вместо ранни микроуслуги | Едно внедряване и локални транзакции, но изисква автоматични тестове за границите |
| **ADR-002** | PostgreSQL `FORCE ROW LEVEL SECURITY` с `set_config('app.tenant_id', ..., true)` | Силна защита на ниво БД; задължителен водещ `tenant_id` в индексите |
| **ADR-003** | Transactional Outbox вместо директно публикуване в брокера по време на HTTP заявка | Атомарност между запис и събитие срещу малко асинхронно забавяне (relay lag) |
| **ADR-004** | OpenTelemetry `traceparent` от HTTP входа до Outbox и worker-ите | Пълна проследимост при инцидент срещу минимален overhead за сериализация на контекста |

---

[⬅️ Назад към 🐘 Module 12 Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-01-00. Структура на хранилището, модулен монолит и DI контейнер](12-01-00-Repository-Structure-Modular-Monolith-And-DI.md)

© 2026 Dev-Library / 12-00. Capstone Production Reference Architecture: Пълна архитектурна схема, граници на модулите и ключови ADR решения

