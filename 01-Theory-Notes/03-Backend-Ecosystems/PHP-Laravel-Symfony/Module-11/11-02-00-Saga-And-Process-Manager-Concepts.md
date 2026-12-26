[⬅️ 11-01-01. Idempotency-Key Протокол CheatSheet](11-01-01-Idempotency-Key-Protocol-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-02-01. Saga и Process Manager CheatSheet](11-02-01-Saga-And-Process-Manager-CheatSheet.md)

---

# 11-02-00. Saga и Process Manager с Компенсации: Концепции

**Цел:** Координиране на дълги бизнес процеси през отделни услуги (напр. *Поръчка → Резервация на склад → Плащане → Доставка*), така че при отказ в късна стъпка системата да отмени предходните ефекти чрез ясни, идемпотентни компенсиращи действия.

## 1. Изпълнение напред и компенсация в обратен ред

```text
Успешен път:
   [1. Резервирай склад] ──► [2. Таксувай карта] ──► [3. Създай товарителница] ──► COMPLETED

Отказ на стъпка 3 (невалиден адрес за доставка):
   [3. Товарителница: FAILED]
        │
        ▼
   [Компенсация 2: Refund плащане (idempotent)]
        │
        ▼
   [Компенсация 1: Освободи резервация в склада (idempotent)] ──► COMPENSATED
```

## 2. Хореография срещу Оркестрация (Process Manager)

| Критерий | Хореография (само събития) | Оркестрация (Process Manager) |
| :--- | :--- | :--- |
| **Къде живее потокът** | Разпръснат из listener-ите на отделните услуги | На едно място в ясен state machine клас и таблица |
| **Подходяща за** | 2–3 прости реакции без сложни разклонения | 3+ стъпки, таймаути, частични откази и одит |
| **Риск** | Скрити цикли и трудно проследяване на състоянието | Оркестраторът не бива да съдържа чужда домейн логика |

## 3. Задължително правило: Pivot Transaction и идемпотентни компенсации
* Всяка компенсираща команда може да се изпълни повече от веднъж при retry — затова носи детерминиран ключ (напр. `saga:{saga_id}:compensate:reserve_stock`).
* След *pivot* стъпката (напр. необратимо издаване на физическа пратка) не компенсираш назад, а повтаряш напред (*retry forward*) до успех или ръчна намеса от опашка за изключения.

---

[⬅️ 11-01-01. Idempotency-Key Протокол CheatSheet](11-01-01-Idempotency-Key-Protocol-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-02-01. Saga и Process Manager CheatSheet](11-02-01-Saga-And-Process-Manager-CheatSheet.md)

© 2026 Dev-Library / 11-02-00. Saga и Process Manager с Компенсации: Концепции
