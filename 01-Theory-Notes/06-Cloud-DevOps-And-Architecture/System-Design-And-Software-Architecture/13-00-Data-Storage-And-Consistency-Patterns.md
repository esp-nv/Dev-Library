[⬅️ Предишна](12-04-Event-Driven-Architecture-And-Messaging-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-01-Data-Storage-And-Consistency-Patterns-Python.md)

---

# 🗄️ 13-00. Data Storage & Consistency Patterns — Теория и Архитектурни Шаблони

**Резюме:** Пълно архитектурно ръководство за проектиране на слоя за съхранение и управление на консистентността в мащабируеми разпределени системи. Покрива **CAP и PACELC теоремите**, **ACID срещу BASE**, **Транзакционните нива на изолация (Isolation Levels)** и аномалиите при паралелен достъп, **Optimistic срещу Pessimistic Locking**, **Хоризонтално шардиране (Sharding) и Consistent Hashing**, **Read Replicas и справяне с Replication Lag** (**Read-Your-Writes**), както и разпределени транзакции чрез **Saga Pattern** (Choreography срещу Orchestration).

---

## 1. CAP и PACELC Теореми

В разпределените системи мрежовите прекъсвания (**Network Partitions — P**) са неизбежни. Следователно изборът при срив в мрежата е винаги между **Consistency (C)** и **Availability (A)**:

* **CP (Consistency + Partition Tolerance):** При разделяне на мрежата системата отказва записи/четения на изолираните възли, за да не върне остарели данни (напр. PostgreSQL с синхронна репликация, etcd, ZooKeeper, HBase).
* **AP (Availability + Partition Tolerance):** Системата продължава да приема четения и записи на всички възли, като синхронизира промените по-късно чрез **Eventual Consistency** (напр. Apache Cassandra, Amazon DynamoDB в default режим, Riak).
* **PACELC Разширението (Daniel Abadi):** Описва компромиса и когато **няма** мрежов срив (**Else — E**): избираме между **Latency (L)** и **Consistency (C)**.
  * *Пример:* **DynamoDB / Cassandra** са **PA/EL** (предпочитат ниска латентност при нормална работа), докато **PostgreSQL / Google Spanner** са **PC/EC** (гарантират строга консистентност дори с цената на по-висока латентност).

---

## 2. Транзакционни Нива на Изолация и Заключвания (Locking)

### 2.1. Нива на Изолация (SQL Standard & MVCC)

| Ниво на изолация | Dirty Read | Non-Repeatable Read | Phantom Read | Типична употреба |
| :--- | :---: | :---: | :---: | :--- |
| **Read Uncommitted** | Възможен | Възможен | Възможен | Почти никога в продукция. |
| **Read Committed** | Невъзможен | Възможен | Възможен | По подразбиране в PostgreSQL, Oracle, SQL Server. |
| **Repeatable Read** | Невъзможен | Невъзможен | Възможен (в PostgreSQL е предотвратен чрез Snapshot Isolation) | По подразбиране в MySQL (InnoDB); финансови отчети. |
| **Serializable** | Невъзможен | Невъзможен | Невъзможен | Критични финансови транзакции, резервации на последни бройки. |

### 2.2. Optimistic Locking срещу Pessimistic Locking

* **Optimistic Concurrency Control (OCC):** Не заключва редовете при четене. Използва колона `version` (или `etag`):
  ```sql
  UPDATE accounts
  SET balance = balance - 100, version = version + 1
  WHERE id = 'acc-1' AND version = 4;
  ```
  Ако `affected_rows == 0`, друг процес е променил записа и транзакцията се повтаря. Идеално при **ниска конкурентност (low contention)**.
* **Pessimistic Locking:** Заключва реда директно в базата чрез `SELECT ... FOR UPDATE`. Предотвратява конфликти предварително, но намалява паралелизма и крие риск от **Deadlocks** (изисква фиксиран ред на заключване по ID). Идеално при **висока конкурентност (high contention)** като разпродажби на билети.

---

## 3. Мащабиране на Данни: Read Replicas & Sharding

### 3.1. Read Replicas и Read-Your-Writes Consistency
При асинхронна репликация възниква **Replication Lag** (потребителят променя профила си в Primary БД, презарежда страницата от Replica и вижда старите данни). Решения:
1. **Session Stickiness / Pinning:** След запис пренасочвайте заявките на същия потребител към Primary за следващите `N` секунди (напр. 5 сек).
2. **LSN / Version Tracking:** Клиентът пази номера на последния запис (`write_lsn`) и рутерът избира реплика, чийто `replay_lsn >= write_lsn`.

### 3.2. Хоризонтално Шардиране (Sharding) и Consistent Hashing
* **Naive Modulo (`hash(key) % N`):** При добавяне на нов шард (`N -> N + 1`) почти **100% от ключовете** сменят шарда си, което води до масивна миграция на данни и срив на кеша.
* **Consistent Hashing (Hash Ring с Virtual Nodes):** Подрежда шардовете и ключовете върху кръг \([0, 2^{32}-1]\). При добавяне или премахване на шард се преместват средно само **K / N** от ключовете (K = брой ключове, N = брой шардове). **Виртуалните възли (vnodes)** гарантират равномерно разпределение на натоварването.

---

## 4. Разпределени Транзакции: Saga Pattern

В микросървисната архитектура класическият **Two-Phase Commit (2PC / XA)** не се мащабира добре, защото държи заключени ресурси през мрежата и създава Single Point of Failure. Вместо него се използва **Saga Pattern** — поредица от локални ACID транзакции, всяка от които има **компенсираща транзакция (Compensating Action)** при отказ:

```text
Успешен поток (Forward Transactions):
[T1: Create Order] ---> [T2: Reserve Inventory] ---> [T3: Charge Payment] ---> [Order Completed]

При провал в T3 (Плащането е отхвърлено) -> Изпълняват се компенсиращи действия в обратен ред:
[C2: Release Inventory] <--- [C1: Cancel Order] <--- [T3 Failed]
```

| Подход | Механизъм | Предимства | Недостатъци |
| :--- | :--- | :--- | :--- |
| **Choreography Saga** | Услугите публикуват и слушат събития без централен координатор. | Няма централна точка на отказ, ниска свързаност при 2–3 стъпки. | Трудно проследяване на целия поток при 5+ услуги, риск от циклични зависимости. |
| **Orchestration Saga** | Централен **Saga Orchestrator** (State Machine) изпраща команди и следи състоянието. | Ясна видимост, лесно управление на timeouts и сложни разклонения. | Допълнителен компонент за поддръжка (оркестраторът трябва да е stateless/persisted). |

---

[⬅️ Предишна](12-04-Event-Driven-Architecture-And-Messaging-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-01-Data-Storage-And-Consistency-Patterns-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
