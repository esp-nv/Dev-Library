[⬅️ Предишна](06-00-Intro-To-Async-Workers-And-Queues.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-01-01-Job-Envelopes-Idempotency-And-Deduplication-CheatSheet.md)

---

# 🐘 06-01-00. Job Envelopes, Idempotency & Deduplication — Теория & Капани

**Резюме:** Как да проектирате версиониран JSON плик (`JobEnvelope`) за фонови задачи в **PHP 8.3+** и как да гарантирате еднократен бизнес ефект при *at-least-once* доставка чрез атомарна таблица за дедупликация (`processed_messages`).

---

## 1. Структура на версионирания плик (`JobEnvelope`)

Разделяйте **метаданните за маршрутизация и надеждност** от **бизнес данните (`payload`)**, за да могат middleware-ите на worker-а да логират, дедупликират и повтарят задачи, без да познават вътрешната схема на всяка команда:

| Поле | Тип | Предназначение |
| :--- | :--- | :--- |
| **`message_id`** | `string` (UUID / ULID) | Стабилен ключ за дедупликация през всички retry опити |
| **`type`** | `string` | Логическо име на задачата (напр. `invoice.send_email`), не PHP FQCN |
| **`schema_version`** | `int` (`>= 1`) | Позволява едновременно четене на v1 и v2 съобщения при deploy |
| **`attempt`** | `int` (`>= 1`) | Пореден опит за обработка |
| **`occurred_at`** | ISO-8601 UTC string | Кога е породено събитието |
| **`payload`** | `array<string, mixed>` | Минимален контекст (идентификатори, не цели обекти) |

---

## 2. Атомарна дедупликация при *at-least-once* доставка

```text
1. BEGIN TRANSACTION
2. INSERT INTO processed_messages (message_id, job_type) VALUES (:id, :type)
       ├── Дублиран PRIMARY KEY (UniqueConstraintViolation) ──► ROLLBACK + ACK (вече е изпълнено)
       └── Успешно вмъкване ──► Изпълни handler-а ──► COMMIT ──► ACK
```

Критичното условие е записът в `processed_messages` и локалната промяна в базата данни да са в **една и съща PDO транзакция**. Ако handler-ът хвърли изключение, транзакцията се връща назад (`ROLLBACK`), редът в `processed_messages` изчезва и следващият retry опит ще се изпълни нормално.

---

## 3. Чести капани

* **Проверка „SELECT в `processed_messages`, после работа, после INSERT“:** Два паралелни worker-а при дублирано съобщение минават едновременно през `SELECT` и изпълняват задачата два пъти. Разчитайте на `PRIMARY KEY` / `UNIQUE` ограничението при `INSERT`.
* **Запис на PHP `serialize()` вместо JSON в опашката:** При преименуване на клас или промяна на свойство старите съобщения в опашката стават нечетими и отварят риск от object injection.
* **Безкраен растеж на `processed_messages`:** Добавете колона `processed_at` с индекс и периодично изтривайте записи, по-стари от максималния прозорец на повторна доставка (напр. `7–30` дни).

---

[⬅️ Предишна](06-00-Intro-To-Async-Workers-And-Queues.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-01-01-Job-Envelopes-Idempotency-And-Deduplication-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
