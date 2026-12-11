[⬅️ Предишна](96-Error-Handling-Retries-And-Resilience.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](98-Local-Emulators-And-Testing-Guide.md)

---

# 🚀 97: Performance & Connection Lifecycle

Справочник за управление на жизнения цикъл на SDK клиентите, TCP/TLS пуловете и оптимизацията на латентността.

---

## 1. Златното правило: Singleton Clients

Всеки облачен SDK клиент управлява вътрешен **HTTP Connection Pool** и кеш за идентификационни токени. Създаването на нов клиент при всяка HTTP заявка или съобщение води до:
1. Изчерпване на локалните портове (*SNAT Port Exhaustion*).
2. Повторно извършване на TCP 3-way handshake + TLS handshake (добавя 30–100 ms към всяка заявка).
3. Липса на кеширане на IAM / Entra ID токени.

| Език | Препоръчителен жизнен цикъл | Как се освобождават ресурсите |
| :--- | :--- | :--- |
| **Python** | Модулна/глобална инстанция или FastAPI `lifespan` | При затваряне на процеса (`client.close()` в Azure async клиенти) |
| **C# (.NET)** | `builder.Services.AddSingleton<T>()` или `AddAzureClients()` | Автоматично от DI контейнера (`IDisposable` / `IAsyncDisposable`) |
| **JavaScript** | Модулен обхват (*Top-level scope*) извън handler-а | `client.destroy()` (AWS v3) / `client.close()` (Azure) при shutdown |
| **Java** | `@Bean` (Spring Singleton) или `static final` поле | `AutoCloseable` (`try-with-resources` или `@PreDestroy`) |

---

## 2. Таблица за оптимизация на производителността по услуги

| Услуга | Анти-шаблон (Бавно и скъпо) | Продукционна оптимизация |
| :--- | :--- | :--- |
| **S3 / Blob Storage** | Качване на 500 MB файл с един `PutObject` | **Multipart Upload** (паралелно качване на части по 8–16 MB) |
| **SQS / Service Bus** | Изпращане на 100 съобщения в цикъл с 100 заявки | **Batch Operations** (`SendMessageBatch` — до 10 съобщения в 1 заявка) |
| **SQS Polling** | Short Polling (`WaitTimeSeconds=0`) — празни отговори и висока сметка | **Long Polling** (`WaitTimeSeconds=20`) |
| **DynamoDB / Cosmos DB** | `Scan` или `SELECT * FROM c` без Partition Key | **Point Reads** (`GetItem` / `ReadItem` по PK + ID — най-ниска цена и латентност) |
| **Secrets Manager / Key Vault** | Четене на тайната при всяка HTTP заявка | **In-Memory Caching** с TTL (напр. 5–15 минути) и автоматично обновяване при 401/403 |
| **AWS Lambda** | Инициализация на SDK вътре в `lambda_handler` | Инициализация **извън** handler-а + настройка на `AWS_NODEJS_CONNECTION_REUSE_ENABLED=1` (за стари версии) |

---

[⬅️ Предишна](96-Error-Handling-Retries-And-Resilience.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](98-Local-Emulators-And-Testing-Guide.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
