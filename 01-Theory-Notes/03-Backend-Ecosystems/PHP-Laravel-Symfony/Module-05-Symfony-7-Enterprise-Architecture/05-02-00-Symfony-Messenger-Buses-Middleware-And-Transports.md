[⬅️ Предишна](05-01-01-DI-Container-Autowiring-And-Compiler-Passes-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-01-Symfony-Messenger-Buses-Middleware-And-Transports-CheatSheet.md)

---

# 🐘 05-02-00. Symfony Messenger: Buses, Middleware & Transports — Теория & Капани

**Резюме:** Как да разделяте **command**, **query** и **event** шините в **Symfony 7 Messenger**, как работят `Envelope`, `StampInterface` и веригата от middleware-и, кога да маршрутизирате съобщения към `async` и `failed` транспорт и как да избегнете race condition между запис в базата данни и стартирането на worker-а.

---

## 1. Разделяне на `command.bus`, `query.bus` и `event.bus`

| Шина | Очакван брой handler-и | Връща ли резултат | Типични middleware-и |
| :--- | :--- | :--- | :--- |
| **`command.bus`** | Точно **1** (променя състояние) | Не (или ID на създаден ресурс) | `validation`, `doctrine_transaction` |
| **`query.bus`** | Точно **1** (само четене) | Да (чрез `HandledStamp`) | `validation` (без транзакция за запис) |
| **`event.bus`** | **0..N** (`allow_no_handlers: true`) | Не | `dispatch_after_current_bus` |

```text
Controller ─► command.bus ─► doctrine_transaction ─► Handler (записва в DB)
                                                         │
                                              event.bus (DispatchAfterCurrentBusStamp)
                                                         │
                                              COMMIT ────┴─► Изпраща към async транспорт
```

Ако изпратите домейн събитие директно към `async` транспорт (напр. RabbitMQ или Redis) **преди** `COMMIT`, бърз worker може да прочете съобщението и да не намери новия запис в базата данни. `DispatchAfterCurrentBusStamp` (или middleware `dispatch_after_current_bus`) отлага изпращането на събитието, докато текущата команда завърши успешно.

---

## 2. Постоянни (непоправими) срещу временни грешки

* **Временни грешки** (timeout към външно API, deadlock, `503 Service Unavailable`): Messenger повтаря съобщението според `retry_strategy` (`max_retries`, `delay`, `multiplier`, `max_delay`).
* **Постоянни грешки** (невалидни данни, липсващ запис, нарушено бизнес правило): хвърлете `UnrecoverableMessageHandlingException`, за да прескочите безсмислените повторения и да пратите съобщението директно в `failed` транспорта за преглед (`messenger:failed:show` / `messenger:failed:retry`).

---

## 3. Чести капани при Symfony Messenger

* **Хващане на суровото домейн изключение вместо `HandlerFailedException`:** Когато handler хвърли изключение при синхронно изпълнение, Messenger го обвива в `HandlerFailedException`. Използвайте `$e->getPrevious()` или `$e->getWrappedExceptions()`, за да мапнете грешката към `409` / `422` в HTTP слоя.
* **Предаване на Doctrine entity вътре в асинхронно съобщение:** Сериализираното entity съдържа остаряло състояние и чупи десериализацията при промяна на полетата. Предавайте само скаларен идентификатор (`int` или UUID string) и зареждайте актуалния запис в handler-а.
* **Забравено ограничение на worker процеса в продукция:** Стартирайте `bin/console messenger:consume async --time-limit=3600 --memory-limit=256M`, за да се рестартира процесът чисто преди да натрупа памет или да държи стари DB връзки.

---

[⬅️ Предишна](05-01-01-DI-Container-Autowiring-And-Compiler-Passes-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-01-Symfony-Messenger-Buses-Middleware-And-Transports-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
