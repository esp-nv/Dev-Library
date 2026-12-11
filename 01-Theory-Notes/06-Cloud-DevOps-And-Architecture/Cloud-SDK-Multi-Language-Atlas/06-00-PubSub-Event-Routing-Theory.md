[⬅️ Предишна](05-04-Serverless-Compute-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-01-PubSub-Event-Routing-Python.md)

---

# 📡 Тема 06: Pub/Sub & Event Routing (Теория и Архитектура)

Моделът **Publish / Subscribe (Pub/Sub)** и **Event-Driven Routing** позволяват на една система (*Publisher*) да излъчва събития за промени в състоянието (напр. `OrderCreated`, `PaymentSucceeded`), без да знае кои и колко услуги (*Subscribers*) ще ги получат и обработят. За разлика от опашките (*Point-to-Point*), тук едно събитие може да бъде доставено едновременно до десетки независими потребители (*Fan-out* шаблон).

---

## 1. Фундаментални концепции

* **Fan-Out Pattern:** Публикуване на едно съобщение към Topic / Event Bus, което автоматично се репликира към множество абонати (напр. опашки SQS, Lambda/Azure Functions, HTTP webhooks, имейли).
* **Content-Based Filtering (Филтриране по съдържание):** Абонатите получават само събитията, които отговарят на определени атрибути или JSON полета (напр. `eventType == "OrderCreated"` и `amount > 100`), без да пишат излишен код за филтриране.
* **CloudEvents Standard:** Отворен стандарт (CNCF) за описване на метаданните на събитията (`id`, `source`, `type`, `time`, `data`), който улеснява оперативната съвместимост между различни облачни доставчици.
* **Push vs. Pull Delivery:** За разлика от опашките, където потребителят изтегля (*Pull*) съобщенията, Pub/Sub и Event Routers ги изпращат активно (*Push*) към крайната точка с вградени *Retry* политики и *Dead-Letter* дестинации.

---

## 2. Архитектурно сравнение: AWS (SNS / EventBridge) vs. Azure Event Grid

| Характеристика | Amazon SNS & EventBridge | Azure Event Grid |
| :--- | :--- | :--- |
| **Основно предназначение** | **SNS:** Високоскоростен Pub/Sub Fan-out.<br>**EventBridge:** Интелигентен Event Bus за SaaS и микроуслуги | Унифициран сървърлес рутер за реактивни събития (System & Custom Topics) |
| **Схема на събитията** | Свободен текст / JSON + Message Attributes (SNS); строго структуриран JSON + Schema Registry (EventBridge) | Нативна поддръжка на **CloudEvents v1.0** и собствена Event Grid схема |
| **Филтриране** | Filter Policies върху атрибути или тяло на съобщението (SNS); дълбоко JSON съвпадение (EventBridge) | Филтриране по `EventType`, `Subject` (prefix/suffix) и произволни полета в `Data` |
| **Задържане (Replay)** | SNS не пази история; EventBridge поддържа **Archive & Replay** на събития | Няма дългосрочно съхранение (за стрийминг и replay се използва **Azure Event Hubs**) |
| **Типични дестинации** | SQS, Lambda, HTTP/S, Kinesis Firehose, SMS/Email | Azure Functions, Service Bus, Storage Queues, Event Hubs, Webhooks |

---

## 3. Добри практики (Best Practices) в продукционна среда

1. **Комбинирайте Pub/Sub с опашки (Fan-out + Queue):** При критични бизнес процеси не абонирайте директно HTTP сървър към SNS/Event Grid. Абонирайте опашка (**SNS -> SQS** или **Event Grid -> Service Bus Queue**), за да буферирате пиковете в трафика и да гарантирате обработка без загуба на данни.
2. **Публикуване на партиди (Batch Publishing):** Когато генерирате множество събития едновременно, използвайте `PublishBatch` (SNS), `PutEvents` (EventBridge) или масив от събития в `send_events` (Event Grid), за да намалите мрежовите заявки и разходите.
3. **Идемпотентност чрез Event ID:** Всеки абонат трябва да проверява уникалното `EventId` / `MessageId`, тъй като при мрежов таймаут рутерът ще повтори доставката (*At-Least-Once*).
4. **Версиониране на схемата на събитията:** Включвайте версия в типа или полето на събитието (напр. `com.shop.order.created.v1`), за да не счупите съществуващите абонати при добавяне на нови полета.

---

[⬅️ Предишна](05-04-Serverless-Compute-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-01-PubSub-Event-Routing-Python.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas

