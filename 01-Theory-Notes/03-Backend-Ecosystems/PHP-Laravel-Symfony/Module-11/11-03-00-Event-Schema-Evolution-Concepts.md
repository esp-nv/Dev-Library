[⬅️ 11-02-01. Saga и Process Manager CheatSheet](11-02-01-Saga-And-Process-Manager-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-03-01. Еволюция на Event Схеми и Tolerant Reader CheatSheet](11-03-01-Event-Schema-Evolution-CheatSheet.md)

---

# 11-03-00. Еволюция на Event Схеми и Tolerant Reader: Концепции

**Цел:** Промяна на домейновите събития във времето без чупене на стари съобщения, които още стоят в опашките или в историческия event log, чрез **версионирани пликове (*envelopes*)**, **upcasting** и шаблона **Tolerant Reader**.

## 1. Поток на четене през верига от upcaster-и

```text
Съобщение в опашката (schema_version = 1)
   │
   ▼
Upcaster v1 ──► v2 (разделя amount_cents на total: { amount_minor, currency })
   │
   ▼
Upcaster v2 ──► v3 (добавя незадължително поле discount_minor = 0)
   │
   ▼
Consumer обработва винаги единствено текущия v3 DTO!
```

## 2. Безопасни срещу несъвместими промени в event payload

| Промяна в събитието | Обратно съвместима ли е | Как се прилага безопасно |
| :--- | :--- | :--- |
| **Добавяне на ново незадължително поле** | Да | Consumer чете с default стойност при липсващ ключ (*Tolerant Reader*) |
| **Преименуване на поле** | Не | Вдигни `schema_version` и напиши upcaster, който пренася старото име към новото |
| **Промяна на тип или единица (лв. -> стотинки)** | Не | Нова `schema_version` + явна математическа трансформация в upcaster |
| **Изтриване на поле, ползвано от друг екип** | Не | Първо публикувай и двете полета, изчакай миграция на consumer-ите, после спри старото |

## 3. Защо събитията в опашката никога не се презаписват на място
* Веднъж публикувано събитие описва исторически факт и може да се чете едновременно от стара и нова версия на услугата по време на rollout.
* **Upcasting при четене** оставя историческия запис непокътнат, докато приложението поддържа чист код само за най-новата версия на DTO-то.

---

[⬅️ 11-02-01. Saga и Process Manager CheatSheet](11-02-01-Saga-And-Process-Manager-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-03-01. Еволюция на Event Схеми и Tolerant Reader CheatSheet](11-03-01-Event-Schema-Evolution-CheatSheet.md)

© 2026 Dev-Library / 11-03-00. Еволюция на Event Схеми и Tolerant Reader: Концепции
