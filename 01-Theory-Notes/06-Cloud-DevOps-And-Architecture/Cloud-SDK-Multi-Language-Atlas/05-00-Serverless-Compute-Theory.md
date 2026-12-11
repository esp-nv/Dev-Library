[⬅️ Предишна](04-04-NoSQL-Databases-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-01-Serverless-Compute-Python.md)

---

# ⚡ Тема 05: Serverless Compute (Теория и Архитектура)

**Serverless Compute (FaaS — Function-as-a-Service)** позволява изпълнение на код при настъпване на събитие (*Event-Driven*), без да се управляват сървъри, операционни системи или клъстери. Облачният доставчик автоматично скалира броя на инстанциите от нула до хиляди паралелни изпълнения и таксува единствено реалното време на изпълнение.

---

## 1. Фундаментални концепции

* **Event-Driven Execution (Изпълнение при събитие):** Функциите се задействат от тригери (*Triggers*) — HTTP заявка, ново съобщение в опашка (SQS / Service Bus), качване на файл (S3 / Blob Storage) или планиран таймер (*CRON*).
* **Cold Start vs. Warm Start:**
  * **Cold Start:** Когато функцията не е викана скоро, доставчикът стартира нова изолирана среда (контейнер/MicroVM), зарежда runtime-а и инициализира кода извън handler-а.
  * **Warm Start:** При последващи заявки в рамките на няколко минути същата среда се преизползва, което елиминира латентността при инициализация.
* **Stateless Execution (Без състояние):** Всяко изпълнение трябва да се третира като напълно независимо. Локалната файлова система (`/tmp`) е временна и не се споделя между различни инстанции.
* **Concurrency & Throttling:** Максималният брой едновременни изпълнения се контролира чрез квоти и лимити (*Reserved Concurrency* в AWS / *Instance Limits* в Azure), за да се предпазят downstream системите (напр. релационни бази данни) от претоварване.

---

## 2. Архитектурно сравнение: AWS Lambda vs. Azure Functions

| Характеристика | Amazon Web Services (AWS Lambda) | Microsoft Azure (Azure Functions) |
| :--- | :--- | :--- |
| **Изолация и Runtime** | Firecracker MicroVMs | App Service Sandbox / Linux Containers |
| **Максимално време (Timeout)** | До **15 минути** (900 секунди) | До **10 минути** (Consumption Plan) или неограничено (Premium/Dedicated) |
| **Памет и CPU** | От 128 MB до **10 240 MB** (CPU се скалира пропорционално с паметта) | От 1.5 GB (Consumption) до 14+ GB (Premium Plan) |
| **Интеграция със събития** | Event Source Mappings (SQS, DynamoDB, Kinesis) + API Gateway | **Triggers** (входни) и **Bindings** (декларативни входни/изходни връзки) |
| **Инструменти за извикване (SDK)** | `InvokeCommand` (синхронно `RequestResponse` или асинхронно `Event`) | Извикване през HTTP/Webhook или чрез опашка (Service Bus / Storage Queue) |
| **Намаляване на Cold Start** | Provisioned Concurrency, AWS Lambda SnapStart (Java/Python/.NET) | Always Ready instances (Premium Plan) |

---

## 3. Добри практики (Best Practices) в продукционна среда

1. **Инициализация извън Handler-а:** Създавайте SDK клиенти (S3, DynamoDB, Cosmos DB) и database connection pools в глобалния обхват (*outside the handler*), за да се преизползват при *Warm Starts*.
2. **Минимален размер на пакета (Deployment Package):** Включвайте само необходимите библиотеки. По-малкият код се зарежда по-бързо при *Cold Start*.
3. **Идемпотентност:** Облачните тригери гарантират *At-Least-Once* доставка, което означава, че една и съща функция може да бъде извикана два пъти за едно и също събитие.
4. **Структурирано логване и Tracing:** Използвайте JSON логове и распределено проследяване (**AWS X-Ray** / **Azure Application Insights**), за да намирате бързо тесни места.

---

[⬅️ Предишна](04-04-NoSQL-Databases-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-01-Serverless-Compute-Python.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
