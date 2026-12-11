[⬅️ Предишна](07-04-Identity-Access-Management-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-01-Observability-Telemetry-Python.md)

---

# 📊 Тема 08: Observability & Telemetry (Теория и Архитектура)

**Observability (Наблюдаемост)** е способността да разбираме вътрешното състояние на разпределена система единствено въз основа на данните, които тя генерира отвън. В облачните архитектури това се постига чрез събиране, корелиране и анализ на трите стълба на телеметрията: **Logs (Логове)**, **Metrics (Метрики)** и **Traces (Трейсове)**.

---

## 1. Фундаментални концепции (Трите стълба на телеметрията)

* **Logs (Структурирани логове):** Непроменяеми записи с времеви печат (*Timestamp*) за дискретни събития. В продукция се използва **JSON формат**, за да може търсачката да индексира полета като `traceId`, `userId`, `latencyMs` и `errorCode`.
* **Metrics (Числови метрики):** Агрегирани числови измервания във времеви серии (*Time-Series*), като брой заявки в секунда (*RPS*), процент грешки (*HTTP 5xx Rate*) или бизнес показатели (напр. `OrdersProcessed`). Характеризират се с **Dimensions / Tags** (етикети като `Environment=Prod`, `Region=eu-central-1`).
* **Distributed Traces (Разпределено проследяване):** Проследяват пътя на една потребителска заявка през множество микроуслуги, опашки и бази данни чрез споделен `TraceId` и вложени `Spans`.
* **OpenTelemetry (OTel):** Отворен индустриален стандарт (CNCF) за генериране и експортиране на телеметрия, който позволява кодът да остане независим от конкретния облачен доставчик (*Vendor-Neutral*).

---

## 2. Архитектурно сравнение: AWS CloudWatch / X-Ray vs. Azure Monitor

| Характеристика | Amazon Web Services (CloudWatch & X-Ray) | Microsoft Azure (Azure Monitor & App Insights) |
| :--- | :--- | :--- |
| **Централно хранилище за логове** | **Amazon CloudWatch Logs** (Log Groups & Log Streams) | **Azure Monitor Logs** (Log Analytics Workspaces) |
| **Език за заявки върху логове** | CloudWatch Logs Insights | **KQL** (*Kusto Query Language*) |
| **Персонализирани метрики** | `PutMetricData` API или **EMF** (*Embedded Metric Format*) през JSON логове | Custom Metrics API или OpenTelemetry Azure Monitor Exporter |
| **Distributed Tracing / APM** | **AWS X-Ray** (и AWS Distro for OpenTelemetry — ADOT) | **Azure Application Insights** (с W3C Trace Context) |
| **Аларми и известяване** | CloudWatch Alarms -> Amazon SNS / EventBridge | Azure Monitor Alerts -> Action Groups (Email, Webhook, Logic Apps) |

---

## 3. Добри практики (Best Practices) в продукционна среда

1. **Използвайте Embedded Metric Format (EMF) / Stdout в Serverless:** В AWS Lambda и контейнери директното извикване на `PutMetricData` по мрежата добавя латентност. Записвайте структуриран JSON в `stdout` — агентът на CloudWatch или Azure Monitor го събира асинхронно на заден план.
2. **Контролирайте кардиналността на Dimensions:** Никога не слагайте уникални стойности като `userId`, `orderId` или `requestId` като *Dimension / Tag* на метрика. Всяка уникална комбинация от тагове създава отделна времева серия и драстично увеличава разходите.
3. **Корелация чрез W3C Trace Context:** Винаги предавайте `traceparent` HTTP хедъра при комуникация между услуги, за да свържете логовете и трейсовете в обща карта на зависимостите (*Service Map*).
4. **Политики за задържане (Retention Policies):** Задавайте срок на съхранение на логовете (напр. 14 или 30 дни за Debug/Info логове) и архивирайте старите логове в евтино обектно хранилище (S3 / Azure Blob Storage).

---

[⬅️ Предишна](07-04-Identity-Access-Management-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-01-Observability-Telemetry-Python.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
