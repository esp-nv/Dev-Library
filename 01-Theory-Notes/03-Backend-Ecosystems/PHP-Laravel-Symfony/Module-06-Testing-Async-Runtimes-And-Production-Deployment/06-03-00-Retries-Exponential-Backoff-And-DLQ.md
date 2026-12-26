[⬅️ Предишна](06-02-01-Transactional-Outbox-And-Relay-Polling-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-01-Retries-Exponential-Backoff-And-DLQ-CheatSheet.md)

---

# 🐘 06-03-00. Retries, Exponential Backoff & Dead-Letter Queues (DLQ) — Теория & Капани

**Резюме:** Как да разграничавате временните грешки от постоянните (*poison pill* съобщения) във фоновите опашки на **PHP 8.3+**, как да изчислявате отлагането с **exponential backoff + jitter** и таван (`maxDelaySeconds`) и как безопасно да изолирате и преигравате задачи от **Dead-Letter Queue (DLQ)**.

---

## 1. Класификация на грешките във worker процеса

```text
Изпълнение на JobEnvelope (attempt = N)
   │
   ├── Успех ──► ACK
   │
   └── Изключение:
         ├── Постоянно (NonRetryableJobException / невалиден JSON / липсващ запис)
         │       └──► Директно в DLQ (без нови опити)
         │
         └── Временно (timeout, deadlock, 429, 503):
                 ├── attempt < maxAttempts ──► RETRY след min(maxDelay, base * 2^(attempt - 1)) ± jitter
                 └── attempt >= maxAttempts ──► Премести в DLQ със запазена причина и метаданни
```

---

## 2. Параметри на retry политиката

| Параметър | Предназначение | Типична продукционна стойност |
| :--- | :--- | :--- |
| **`maxAttempts`** | Максимален общ брой изпълнения (включително първото) | `5` (за webhook / имейл / API синхронизация) |
| **`baseDelaySeconds`** | Пауза след първия неуспешен опит | `10` – `30` секунди |
| **`maxDelaySeconds`** | Горна граница, за да не отиде задачата след дни | `1800` – `3600` секунди (30–60 мин.) |
| **`jitterRatio`** | Случайно отклонение (`0.0` .. `0.5`) срещу синхронизирани пикове | `0.2` (`±20%`) |

---

## 3. Чести капани при Retry и DLQ

* **Безкрайно връщане (`NACK` с `requeue = true`) на счупено съобщение:** Една *poison pill* задача (напр. невалидна схема или изтрит референтен запис) заема 100% от CPU на worker-ите и спира нормалния трафик. Винаги ограничавайте `maxAttempts` и пращайте непоправимите грешки директно в DLQ.
* **Преиграване от DLQ без да нулирате `attempt`:** Ако върнете съобщението в основната опашка с `attempt = 5` при `maxAttempts = 5`, при първата дребна спънка то ще се върне обратно в DLQ. При ръчно преиграване задайте `attempt = 1`, но **запазете същия `message_id`**, за да остане в сила дедупликацията от `06-01`.
* **Тихо трупане на съобщения в DLQ без аларма:** DLQ не е кошче, а буфер за инциденти. Следете броя чакащи записи в DLQ и времето на най-стария запис.

---

[⬅️ Предишна](06-02-01-Transactional-Outbox-And-Relay-Polling-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-01-Retries-Exponential-Backoff-And-DLQ-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
