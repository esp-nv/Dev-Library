[⬅️ Предишна](97-Performance-And-Connection-Lifecycle.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](99-Multi-Cloud-SDK-Architecture-Checklist.md)

---

# 🧪 98: Local Emulators & Testing Guide

Справочник за локално тестване и интеграционни тестове (CI/CD) без разходи и без нужда от интернет връзка чрез **LocalStack**, **Azurite** и **Testcontainers**.

---

## 1. Матрица на локалните емулатори

| Облак / Услуга | Локален емулатор | Порт по подразбиране | Забележка |
| :--- | :--- | :--- | :--- |
| **AWS (S3, SQS, SNS, DynamoDB, Lambda, Secrets, IAM)** | **LocalStack** (Docker) | `4566` (Unified Gateway) | Един порт обслужва всички емулирани AWS услуги |
| **Azure Storage (Blobs, Queues, Tables)** | **Azurite** (Docker / npm) | `10000` (Blob), `10001` (Queue), `10002` (Table) | Официален Microsoft емулатор с отворен код |
| **Azure Cosmos DB (NoSQL)** | **Azure Cosmos DB Linux Emulator** | `8081` | Изисква самоподписан TLS сертификат локално |
| **Azure Service Bus** | **Azure Service Bus Emulator** | `5672` (AMQP) | Работи съвместно с SQL Edge контейнер за метаданни |
| **Redis / ElastiCache** | **Redis / Valkey Docker Image** | `6379` | 100% съвместим протокол с продукционната среда |

---

## 2. Пренасочване на SDK клиентите към локален Endpoint

Всички облачни SDK позволяват подаване на `endpoint_url` / `ServiceURL` за пренасочване на заявките към `localhost`:

### 🐍 Python (`boto3` -> LocalStack)
```python
import boto3

s3_local = boto3.client(
    "s3",
    endpoint_url="http://localhost:4566",
    aws_access_key_id="test",
    aws_secret_access_key="test",
    region_name="eu-central-1"
)
```

### 🟣 C# (`.NET` -> LocalStack)
```csharp
using Amazon.S3;

var s3Config = new AmazonS3Config
{
    ServiceURL = "http://localhost:4566",
    ForcePathStyle = true // Задължително за S3 с LocalStack
};
var s3Client = new AmazonS3Client("test", "test", s3Config);
```

### 🟨 JavaScript (`AWS SDK v3` -> LocalStack)
```javascript
import { S3Client } from "@aws-sdk/client-s3";

const s3Client = new S3Client({
    endpoint: "http://localhost:4566",
    region: "eu-central-1",
    forcePathStyle: true,
    credentials: { accessKeyId: "test", secretAccessKey: "test" }
});
```

### ☕ Java (`AWS SDK v2` -> LocalStack)
```java
import software.amazon.awssdk.auth.credentials.AwsBasicCredentials;
import software.amazon.awssdk.auth.credentials.StaticCredentialsProvider;
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.s3.S3Client;
import java.net.URI;

S3Client s3Client = S3Client.builder()
        .endpointOverride(URI.create("http://localhost:4566"))
        .region(Region.EU_CENTRAL_1)
        .forcePathStyle(true)
        .credentialsProvider(StaticCredentialsProvider.create(
                AwsBasicCredentials.create("test", "test")))
        .build();
```

---

[⬅️ Предишна](97-Performance-And-Connection-Lifecycle.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](99-Multi-Cloud-SDK-Architecture-Checklist.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
