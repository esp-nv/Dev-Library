[⬅️ Предишна](06-01-01-Job-Envelopes-Idempotency-And-Deduplication-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-01-Transactional-Outbox-And-Relay-Polling-CheatSheet.md)

---

# 🐘 06-02-00. Transactional Outbox & Relay Polling — Теория & Капани

**Резюме:** Как да елиминирате проблема с **двойния запис** (*dual write*) между релационната база данни и брокера на съобщения чрез таблицата `outbox_messages`, как работят паралелните **relay** процеси с `FOR UPDATE SKIP LOCKED` и защо доставката винаги остава *at-least-once*.

---

## 1. Защо директният запис „DB + брокер“ губи събития

Когато приложението записва бизнес промяната в базата данни и след това публикува съобщение в RabbitMQ / Redis / Kafka, двете системи не споделят обща транзакция:

```text
Вариант А (publish преди COMMIT):  Брокерът получава събитието ─► DB ROLLBACK ─► фантомно събитие
Вариант Б (publish след COMMIT):   DB COMMIT ─► срив/timeout преди publish ─► изгубено събитие
```

**Transactional Outbox** превръща публикуването в обикновен локален `INSERT` в същата PDO транзакция:

```text
1. BEGIN TRANSACTION
2. UPDATE / INSERT върху бизнес таблицата (напр. orders)
3. INSERT INTO outbox_messages (message_id, job_type, payload_json, available_at)
4. COMMIT  ◄── Двете промени успяват или се връщат назад атомарно

Отделен CLI Relay процес (на цикъл):
5. Чете партида непубликувани редове (published_at IS NULL)
6. Публикува всеки JobEnvelope към брокера
7. Маркира published_at = :now (или увеличава attempts + отлага available_at при грешка)
```

---

## 2. Паралелни Relay инстанции без застъпване

| СУБД | Стратегия за четене на партида от множество relay процеси | Забележка |
| :--- | :--- | :--- |
| **PostgreSQL / MySQL 8+** | `SELECT ... FROM outbox_messages WHERE published_at IS NULL AND available_at <= :now ORDER BY available_at ASC, id ASC LIMIT :batch FOR UPDATE SKIP LOCKED` | Всеки relay прескача заключените от съседен процес редове без изчакване |
| **SQLite (тестове / единичен възел)** | `SELECT ... FROM outbox_messages WHERE published_at IS NULL AND available_at <= :now ORDER BY available_at ASC, id ASC LIMIT :batch` | Няма `SKIP LOCKED`; стартирайте един relay процес |

Добавете частичен индекс (в PostgreSQL: `CREATE INDEX idx_outbox_pending ON outbox_messages (available_at, id) WHERE published_at IS NULL;`), за да остане заявката бърза независимо колко милиона исторически реда са били изпратени.

---

## 3. Чести капани при Transactional Outbox

* **Очакване за *exactly-once* доставка от relay-а:** Ако relay-ът публикува съобщението в брокера и процесът падне точно преди `UPDATE outbox_messages SET published_at = ...`, при следващия цикъл същият `message_id` ще бъде изпратен повторно. Потребителят винаги разчита на дедупликацията от `06-01` (`IdempotentJobDispatcher`).
* **Публикуване към брокера в ред, различен от `occurred_at` при паралелни транзакции:** По-късно стартирала транзакция може да направи `COMMIT` преди по-рано стартирала. Не разчитайте на глобална строга подредба между различни агрегати; пазете версия или `occurred_at` вътре в самия `JobEnvelope`.
* **Безкрайно задържане на публикуваните редове:** След потвърдено публикуване (`published_at IS NOT NULL`) изтривайте старите редове на партиди след кратък период за диагностика (напр. `3–7` дни), за да не расте таблицата неограничено.

---

[⬅️ Предишна](06-01-01-Job-Envelopes-Idempotency-And-Deduplication-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-01-Transactional-Outbox-And-Relay-Polling-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
