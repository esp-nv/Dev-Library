[⬅️ 11-04-01. Multi-Tenancy Изолация и PostgreSQL RLS CheatSheet](11-04-01-Multi-Tenancy-Isolation-And-RLS-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-05-01. Eventual Consistency, Проекции и Replay CheatSheet](11-05-01-Eventual-Consistency-And-Projections-CheatSheet.md)

---

# 11-05-00. Eventual Consistency, Проекции и Replay: Концепции

**Цел:** Изграждане на бързи денормализирани таблици за четене (*read projections*), устойчиви на дублирани и пристигнали извън ред (*out-of-order*) събития, с възможност за чисто повторно изграждане (*replay*).

## 1. Защита от дублиране и връщане назад по версия на агрегата

```text
Входящо събитие: event_id = e-77, aggregate_id = ord-9, aggregate_version = 3
   │
   ▼
В една локална транзакция:
   1. INSERT INTO processed_events (consumer_name, event_id) VALUES (...) ON CONFLICT DO NOTHING
      └── 0 реда ──► дубликат, приключваме веднага (ACK)
   2. UPDATE order_read_model
      SET status = :status, last_version = :ver
      WHERE order_id = :id AND last_version < :ver
      └── пристигнало старо събитие (ver = 2 при текуща 3) не презаписва по-новото!
```

## 2. Как да управляваш очакванията на потребителя при eventual consistency

| Сценарий в интерфейса | Практично решение |
| :--- | :--- |
| **Току-що създадена поръчка** | Върни пълния създаден ресурс директно в `201 Created` отговора, за да не чака UI проекцията |
| **Дълга фонова обработка** | Върни `202 Accepted` с `status_url` и ясен статус (`pending` -> `completed`) |
| **Счупена или нова проекция** | Създай паралелна таблица (`order_read_model_v2`), пусни replay от историческия лог и превключи четенето атомарно |

---

[⬅️ 11-04-01. Multi-Tenancy Изолация и PostgreSQL RLS CheatSheet](11-04-01-Multi-Tenancy-Isolation-And-RLS-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-05-01. Eventual Consistency, Проекции и Replay CheatSheet](11-05-01-Eventual-Consistency-And-Projections-CheatSheet.md)

© 2026 Dev-Library / 11-05-00. Eventual Consistency, Проекции и Replay: Концепции
