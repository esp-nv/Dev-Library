[⬅️ Предишна](95-Authentication-And-Credential-Chains-Reference.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](97-Performance-And-Connection-Lifecycle.md)

---

# 🔄 96: Error Handling, Retries & Resilience

Справочник за обработка на облачни грешки, *Throttling* (ограничаване на заявките) и конфигуриране на **Exponential Backoff with Jitter**.

---

## 1. Класификация на грешките в облака

| Тип грешка | HTTP Статус / Код | Трябва ли да се повтори (Retry)? | Примери в AWS и Azure |
| :--- | :--- | :--- | :--- |
| **Throttling / Rate Limit** | `429 Too Many Requests`<br>`503 Slow Down` | **ДА** (задължително с Backoff) | `ProvisionedThroughputExceededException` (DynamoDB), `ThrottlingException`, `RequestRateTooLarge` (Cosmos DB — 429) |
| **Transient Network / Server** | `500`, `502`, `503`, `504` | **ДА** (с ограничение на опитите) | `InternalFailure`, `ServiceUnavailable`, Socket Timeout |
| **Not Found** | `404 Not Found` | **НЕ** (обработва се в бизнес логиката) | `NoSuchKey` (S3), `ResourceNotFoundException`, `BlobNotFound` |
| **Auth / Permissions** | `401 Unauthorized`<br>`403 Forbidden` | **НЕ** (освен при изтекъл токен) | `AccessDeniedException`, `AuthorizationPermissionMismatch` |
| **Validation / Conflict** | `400 Bad Request`<br>`409 Conflict` | **НЕ** (освен Optimistic Concurrency) | `ConditionalCheckFailedException` (DynamoDB), `PreconditionFailed` (412 ETag) |

---

## 2. Конфигурация на вградените Retry политики в SDK

Всички модерни облачни SDK имат вграден *Exponential Backoff + Jitter*. Не пишете собствени `while` цикли със `sleep()`, освен ако не обработвате специфичен бизнес конфликт.

### 🐍 Python (`boto3` Adaptive Mode & `azure.core`)
```python
from botocore.config import Config
from azure.core.pipeline.policies import RetryPolicy

# AWS: 'adaptive' режимът динамично намалява скоростта при 429/503 отговори
aws_config = Config(
    retries={"max_attempts": 5, "mode": "adaptive"},
    connect_timeout=3,
    read_timeout=10
)

# Azure: персонализиран RetryPolicy при инициализация на клиент
azure_retry = RetryPolicy(
    retry_total=5,
    retry_backoff_factor=0.8,
    retry_backoff_max=30
)
```

### 🟣 C# (`.NET`)
```csharp
using Amazon.S3;
using Azure.Core;

// AWS SDK
var awsConfig = new AmazonS3Config
{
    MaxErrorRetries = 5,
    RetryMode = Amazon.Runtime.RequestRetryMode.Adaptive
};

// Azure SDK
var azureOptions = new Azure.Storage.Blobs.BlobClientOptions();
azureOptions.Retry.MaxRetries = 5;
azureOptions.Retry.Mode = RetryMode.Exponential;
azureOptions.Retry.Delay = TimeSpan.FromSeconds(0.8);
```

---

## 3. Идемпотентност при повторение (Idempotency)

При повторно изпращане на заявка след таймаут сървърът може вече да е изпълнил първата:
* **S3 / Blob Storage:** `PutObject` / `Upload` презаписват обекта с едно и също съдържание (естествено идемпотентни).
* **DynamoDB / Cosmos DB:** Използвайте условни записи (`ConditionExpression="attribute_not_exists(PK)"` или `_etag`), за да не дублирате транзакции.
* **SQS / Service Bus:** Използвайте `MessageDeduplicationId` (SQS FIFO) или `MessageId` (Service Bus с активиран *Duplicate Detection*).

---

[⬅️ Предишна](95-Authentication-And-Credential-Chains-Reference.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](97-Performance-And-Connection-Lifecycle.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
