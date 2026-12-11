[⬅️ Предишна: 01-04. Java Имплементация](01-04-Object-Storage-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-01. Python Имплементация](02-01-Message-Queues-Python.md)

---

# 📄 02-00. Message Queues — Теория, Visibility Timeout & Dead-Letter Queues

> **Резюме:** Опашките за съобщения (**Amazon SQS** и **Azure Service Bus**) разделят услугите във времето и пространството (асинхронна комуникация). Producer изпраща задача и веднага освобождава ресурсите си, а един или повече Consumer Worker-и я обработват със свое темпо.

---

## 1. Жизнен Цикъл на Съобщение в Опашката (Peek-Lock / Visibility Timeout)

```text
  Producer (API)                 Cloud Queue (SQS / Service Bus)              Consumer (Worker)
┌─────────────────┐            ┌─────────────────────────────────┐          ┌───────────────────┐
│ 1. SendMessage  │ ─────────► │ Съобщението чака в опашката     │          │                   │
└─────────────────┘            ├─────────────────────────────────┤          │                   │
                               │ 2. Скрива/заключва съобщението  │ ◄─────── │ 2. ReceiveMessage │
                               │    за VisibilityTimeout / Lock  │          │    (Long Polling) │
                               │    Duration (напр. 30-60 сек.)  │          │                   │
                               ├─────────────────────────────────┤          │ 3. Обработва JSON │
                               │ 4а. Успех: Delete / Complete ◄──┼──────────┤    и записва в БД │
                               │     (изтрива се завинаги)       │          └───────────────────┘
                               │                                 │
                               │ 4б. Срив на Worker-а:           │
                               │     След изтичане на таймера    │
                               │     отново става видимо!        │
                               └─────────────────────────────────┘
```

---

## 2. Терминологичен Мост (AWS SQS срещу Azure Service Bus)

| Концепция | 🟠 Amazon SQS | 🔵 Azure Service Bus |
| :--- | :--- | :--- |
| **Модел 1-към-1** | **SQS Queue** (Standard или FIFO) | **Service Bus Queue** |
| **Модел 1-към-много (Pub/Sub)** | **SNS Topic** \(\rightarrow\) SQS Queues | **Service Bus Topic** \(\rightarrow\) **Subscriptions** |
| **Време за скриване при четене** | **Visibility Timeout** (по подразбиране 30 сек.) | **Lock Duration** (по подразбиране 30–60 сек.) |
| **Ефективно четене без празни заявки** | **Long Polling** (`WaitTimeSeconds = 20`) | **AMQP Push / Long Polling** (вградено) |
| **Потвърждаване на успешна обработка** | `DeleteMessage` (чрез `ReceiptHandle`) | `CompleteMessage` (чрез `LockToken`) |
| **Карантина за повредени съобщения** | **Dead-Letter Queue (DLQ)** (`maxReceiveCount`) | **Dead-Letter Sub-queue (`$DeadLetterQueue`)** |

---

## 3. Златни Правила за Надеждни Worker-и

1. **Идемпотентност на Consumer-а (At-Least-Once Delivery):** И SQS Standard, и Service Bus гарантират доставка *поне веднъж* — при мрежов проблем едно съобщение може да пристигне два пъти. Винаги проверявайте в базата данни дали `MessageId` / `OrderId` вече не е обработен!
2. **Long Polling вместо Short Polling:** Винаги задавайте `WaitTimeSeconds = 20` в SQS — така клиентът чака до 20 секунди за ново съобщение вместо да прави стотици празни API заявки в минута (спестява пари и CPU).
3. **Задължителна Dead-Letter Queue (DLQ):** Без DLQ повредено съобщение (напр. невалиден JSON) ще се върти в безкраен цикъл, натрупвайки разходи и блокирайки Worker-ите.

---

[⬅️ Предишна: 01-04. Java Имплементация](01-04-Object-Storage-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-01. Python Имплементация](02-01-Message-Queues-Python.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
