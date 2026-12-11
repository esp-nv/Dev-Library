[⬅️ Предишна](03-04-Secrets-Management-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-01-NoSQL-Databases-Python.md)

---

# 🗄️ Тема 04: NoSQL Databases (Теория и Архитектура)

Облачните **NoSQL (Document / Key-Value)** бази данни предоставят хоризонтално мащабиране, ниска латентност (едноцифрени милисекунди) и гъвкава схема (*schema-less*), което ги прави стандарт за модерни микроуслуги и високо натоварени системи.

---

## 1. Фундаментални концепции

* **Partition Key (Ключ за партициониране):** Най-важното архитектурно решение. Определя физическия дял (shard), в който се записват данните. Трябва да има висока кардиналност (много уникални стойности), за да се избегнат *Hot Partitions*.
* **Sort Key / Hierarchical Keys:** Вторичен ключ в рамките на един и същ Partition Key, който позволява подреждане на данните и ефективни диапазонни заявки (*Range Queries*).
* **Throughput Provisioning (Капацитет):** Моделът на таксуване и производителност се измерва в капацитет за четене и запис (**RCU/WCU** в DynamoDB или **RU/s** — Request Units в Cosmos DB), като и двете услуги поддържат *Serverless / On-Demand* режим.
* **Consistency Models (Модели на консистентност):**
  * **DynamoDB:** *Eventually Consistent* (по подразбиране, по-евтино) и *Strongly Consistent* (гарантира най-новия запис).
  * **Cosmos DB:** 5 нива на консистентност (*Strong*, *Bounded Staleness*, *Session* — по подразбиране, *Consistent Prefix*, *Eventual*).
* **TTL (Time-to-Live):** Автоматично изтриване на изтекли записи (напр. сесии, логове) без допълнителен разход за запис.

---

## 2. Архитектурно сравнение: Amazon DynamoDB vs. Azure Cosmos DB

| Характеристика | Amazon DynamoDB | Azure Cosmos DB (NoSQL API) |
| :--- | :--- | :--- |
| **Модел на данните** | Key-Value и Document (до 400 KB на запис) | Multi-model, основно JSON Document (до 2 MB на запис) |
| **Първичен ключ** | Partition Key (PK) + опционален Sort Key (SK) | Partition Key + уникално системно поле `id` |
| **Език за заявки** | PartiQL (SQL-подобен) и Key-Condition изрази | Богат SQL API за JSON документи |
| **Вторични индекси** | LSI (Local) и GSI (Global Secondary Indexes) | Автоматично индексиране на всички полета по подразбиране |
| **Глобална репликация** | DynamoDB Global Tables (Multi-Region Active-Active) | Вградена мулти-регионална репликация с един клик |
| **Change Streams** | DynamoDB Streams (интеграция с AWS Lambda) | Cosmos DB Change Feed (интеграция с Azure Functions) |

---

## 3. Добри практики (Best Practices) в продукционна среда

1. **Избягвайте `Scan` операции:** Пълното сканиране на таблицата чете всеки запис, изчерпва капацитета и води до високи сметки. Винаги използвайте `GetItem` (по ключ) или `Query` (по Partition Key).
2. **Избор на добър Partition Key:** Използвайте идентификатори като `userId`, `orderId` или `tenantId`. Избягвайте полета с малко стойности като `status` или `country`.
3. **Оптимистично заключване (Optimistic Concurrency):** Използвайте *Conditional Writes* (`ConditionExpression` в DynamoDB) или `_etag` (в Cosmos DB), за да предотвратите презаписване на данни при паралелни заявки.
4. **Преизползване на клиента:** Инициализирайте SDK клиента веднъж при стартиране на приложението, за да се запазят TCP/TLS връзките.

---

[⬅️ Предишна](03-04-Secrets-Management-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-01-NoSQL-Databases-Python.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
