[⬅️ Предишна](11-04-API-Design-And-Communication-Protocols-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-01-Event-Driven-Architecture-And-Messaging-Python.md)

---

# 📨 12-00. Event-Driven Architecture & Messaging — Теория и Архитектурни Шаблони

**Резюме:** Пълно архитектурно ръководство за проектиране на събитийно-ориентирани разпределени системи (**Event-Driven Architecture — EDA**) и асинхронна комуникация чрез брокери на съобщения (**Apache Kafka**, **RabbitMQ**, **Amazon SQS/SNS**, **Azure Service Bus**). Разглежда разликите между **Event Notification**, **Event-Carried State Transfer (ECST)** и **Event Sourcing**, гаранциите за доставка (**At-Most-Once**, **At-Least-Once**, **Effectively-Once**), **Transactional Outbox Pattern** и **Change Data Capture (CDC)**, **Idempotent Consumer (Inbox Pattern)**, **Dead Letter Queues (DLQ) & Poison Pill Handling** и подредбата на събития чрез **Partition Keys**.

---

## 1. Четирите Вида Събитийни Модели (Martin Fowler Taxonomy)

Не всяко „събитие“ в разпределената система има еднаква роля и съдържание. Смесването им води до скрито свързване (implicit coupling):

| Модел | Съдържание на съобщението | Предимства | Недостатъци / Рискове | Кога да се използва |
| :--- | :--- | :--- | :--- | :--- |
| **Event Notification** | Само идентификатор и тип (`{"type":"OrderPlaced","orderId":"ord-99"}`). | Минимален размер, пълна декуплираност на производителя. | Получателят трябва да направи обратна заявка (callback) към източника за детайли. | Леки нотификации, индексиране, инвалидиране на кеш. |
| **Event-Carried State Transfer (ECST)** | Пълното състояние или променените полета на обекта (`orderId`, `items`, `total`, `customerAddress`). | Получателят пази локално копие и не прави синхронни заявки към други услуги (висока автономност). | По-големи съобщения, евентуална консистентност (Eventual Consistency) и нужда от schema versioning. | Микросървиси, които трябва да работят автономно дори при отказ на съседни услуги. |
| **Event Sourcing** | Всяка промяна на състоянието се записва като неизменим факт (Append-Only Event Log). Текущото състояние е проекция (fold) на събитията. | Пълен одит лог, Time-Travel дебъгване, лесно добавяне на нови read модели (CQRS). | Висока сложност при миграция на стари събития и нужда от Snapshots при дълги потоци. | Финансови регистри (ledgers), банкиране, складови наличности, одитируеми домейни. |
| **CQRS (Command Query Responsibility Segregation)** | Разделяне на модела за запис (Commands) от модела за четене (Queries / Materialized Views). | Независимо мащабиране на четене и писане; оптимизирани схеми за всяка заявка. | Латентност при репликация между Write и Read моделите. | Високонатоварени системи с много четения и сложни бизнес правила при запис. |

---

## 2. Гаранции за Доставка и Проблемът с Двойния Запис (Dual-Write)

### 2.1. Гаранции за Доставка (Delivery Semantics)
* **At-Most-Once (Най-много веднъж):** Съобщението се изпраща без повторение. При мрежов проблем се губи. Подходящо само за некритични метрики/логове.
* **At-Least-Once (Поне веднъж):** Брокерът/изпращачът повтаря доставката, докато не получи потвърждение (`ACK`). Гарантира липса на загуба, но **неизбежно води до дублирани съобщения**.
* **Exactly-Once / Effectively-Once:** В разпределените системи истинско „точно веднъж“ на мрежово ниво не съществува (теорема на двамата генерали). Постига се чрез **At-Least-Once доставка + Idempotent Consumer**.

### 2.2. Проблемът с Двойния Запис (Dual-Write Problem)
Ако един микросървис запише поръчка в PostgreSQL и веднага след това изпрати събитие към Kafka/RabbitMQ, са възможни два критични срива:
1. Записът в БД успява, но процесът пада преди изпращането към брокера $\rightarrow$ **изгубено събитие (фантомна поръчка)**.
2. Изпращането към брокера успява, но транзакцията в БД прави rollback $\rightarrow$ **фалшиво събитие за несъществуваща поръчка**.

### 2.3. Решение: Transactional Outbox Pattern + Inbox Pattern

```text
[1] Write Service (Една локална ACID транзакция):
    BEGIN;
      INSERT INTO orders (id, status, total) VALUES (...);
      INSERT INTO outbox_messages (id, aggregate_id, topic, payload, created_at) VALUES (...);
    COMMIT;

[2] Message Relay (Polling Worker или CDC - Debezium):
    Чете незавършените редове от `outbox_messages` -> Публикува в Broker -> Маркира като изпратени.

[3] Consumer Service (Idempotent Inbox Pattern):
    BEGIN;
      INSERT INTO inbox_processed (message_id, processed_at) VALUES (:msg_id, NOW())
      ON CONFLICT DO NOTHING; -- Ако вече съществува -> пропускаме дубликата!
      -- Изпълнява бизнес логиката и записва резултата в същата транзакция
    COMMIT;
```

---

## 3. Подредба (Ordering), Мащабиране и Poison Pill Съобщения

### 3.1. Partition Keys и Гарантирана Подредба
* В **Apache Kafka** (и Kinesis / Azure Event Hubs) подредбата е гарантирана **само в рамките на един Partition**, не в целия Topic.
* Използвайте бизнес идентификатора на агрегата (`order_id`, `account_id`, `user_id`) като **Partition Key**. Така всички събития за една и съща поръчка (`OrderCreated` $\rightarrow$ `OrderPaid` $\rightarrow$ `OrderShipped`) попадат в един и същ дял и се обработват строго последователно.
* Максималният брой паралелни консюмъри в една Consumer Group е равен на броя дялове (Partitions).

### 3.2. Retry с Exponential Backoff и Dead Letter Queue (DLQ)
Когато дадено съобщение е повредено (невалиден JSON, липсващо задължително поле или бъг при десериализация), то се нарича **Poison Pill**. Безконечното му повтаряне блокира целия опашен поток:
1. **Transient грешки** (временен timeout на външен сървис): Изпращат се в **Retry Topic / Delayed Queue** с експоненциално нарастващо забавяне (`1s`, `5s`, `30s`) и Jitter.
2. **Non-Retryable грешки или изчерпани опити:** Прехвърлят се в **Dead Letter Queue (DLQ)** заедно с метаданни за грешката (`x-exception-message`, `x-original-topic`, `x-retry-count`), където операторите могат да ги инспектират и пуснат повторно (Replay) след фикс.

---

## 4. Сравнение на Популярни Брокери на Съобщения

| Критерий | Apache Kafka | RabbitMQ / Azure Service Bus | Amazon SQS + SNS |
| :--- | :--- | :--- | :--- |
| **Архитектурен модел** | Разпределен Append-Only Log (Pull модел). | Традиционен Message Broker / Smart Broker (Push/Pull). | Напълно управлявани облачни опашки и Pub/Sub. |
| **Съхранение на съобщения** | Запазват се на диск по retention време (дни/месеци); поддържа Replay. | Изтриват се веднага след успешно потвърждение (`ACK`). | Изтриват се след `DeleteMessage`; SNS прави fan-out към SQS. |
| **Сложно рутиране** | Базирано на Topics и Partitions. | Богато рутиране чрез Exchanges (Direct, Topic, Headers). | Филтриране по атрибути в SNS абонаменти. |
| **Пропускателна способност** | Изключително висока (милиони събития/сек). | Висока (десетки хиляди съобщения/сек). | Практически неограничено хоризонтално мащабиране. |

---

[⬅️ Предишна](11-04-API-Design-And-Communication-Protocols-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-01-Event-Driven-Architecture-And-Messaging-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
