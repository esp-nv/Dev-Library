[⬅️ Предишна](10-04-Relational-Databases-IAM-Auth-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](95-Authentication-And-Credential-Chains-Reference.md)

---

# 📦 94: Cloud SDK Packages & Dependencies Matrix

Бърз справочник с официалните модулни пакети за **AWS SDK (v2/v3)** и **Azure SDK** в Python, C# (.NET), JavaScript (Node.js) и Java.

---

## 1. Обща матрица по услуги и езици

| Облачна услуга | 🐍 Python (`pip`) | 🟣 C# (`.NET NuGet`) | 🟨 JavaScript (`npm`) | ☕ Java (`Maven`) |
| :--- | :--- | :--- | :--- | :--- |
| **Core / Identity** | `boto3`<br>`azure-identity` | `AWSSDK.Core`<br>`Azure.Identity` | `@aws-sdk/credential-providers`<br>`@azure/identity` | `software.amazon.awssdk:auth`<br>`com.azure:azure-identity` |
| **Object Storage**<br>*(S3 / Blob)* | `boto3`<br>`azure-storage-blob` | `AWSSDK.S3`<br>`Azure.Storage.Blobs` | `@aws-sdk/client-s3`<br>`@azure/storage-blob` | `software.amazon.awssdk:s3`<br>`com.azure:azure-storage-blob` |
| **Message Queues**<br>*(SQS / Service Bus)* | `boto3`<br>`azure-servicebus` | `AWSSDK.SQS`<br>`Azure.Messaging.ServiceBus` | `@aws-sdk/client-sqs`<br>`@azure/service-bus` | `software.amazon.awssdk:sqs`<br>`com.azure:azure-messaging-servicebus` |
| **Secrets Management**<br>*(Secrets Mgr / Key Vault)* | `boto3`<br>`azure-keyvault-secrets` | `AWSSDK.SecretsManager`<br>`Azure.Security.KeyVault.Secrets` | `@aws-sdk/client-secrets-manager`<br>`@azure/keyvault-secrets` | `software.amazon.awssdk:secretsmanager`<br>`com.azure:azure-security-keyvault-secrets` |
| **NoSQL Databases**<br>*(DynamoDB / Cosmos DB)* | `boto3`<br>`azure-cosmos` | `AWSSDK.DynamoDBv2`<br>`Microsoft.Azure.Cosmos` | `@aws-sdk/lib-dynamodb`<br>`@azure/cosmos` | `software.amazon.awssdk:dynamodb`<br>`com.azure:azure-cosmos` |
| **Serverless Compute**<br>*(Lambda / Functions)* | `boto3`<br>`azure-functions` | `Amazon.Lambda.Core`<br>`Microsoft.Azure.Functions.Worker` | `@aws-sdk/client-lambda`<br>`@azure/functions` | `com.amazonaws:aws-lambda-java-core`<br>`com.microsoft.azure.functions:azure-functions-java-library` |
| **Pub/Sub & Events**<br>*(SNS / Event Grid)* | `boto3`<br>`azure-eventgrid` | `AWSSDK.SimpleNotificationService`<br>`Azure.Messaging.EventGrid` | `@aws-sdk/client-sns`<br>`@azure/eventgrid` | `software.amazon.awssdk:sns`<br>`com.azure:azure-messaging-eventgrid` |
| **IAM & Tokens**<br>*(STS / Entra ID)* | `boto3`<br>`azure-identity` | `AWSSDK.SecurityToken`<br>`Azure.Identity` | `@aws-sdk/client-sts`<br>`@azure/identity` | `software.amazon.awssdk:sts`<br>`com.azure:azure-identity` |
| **Observability**<br>*(CloudWatch / Monitor)* | `boto3`<br>`azure-monitor-opentelemetry` | `AWSSDK.CloudWatch`<br>`Azure.Monitor.OpenTelemetry.Exporter` | `@aws-sdk/client-cloudwatch`<br>`@azure/monitor-opentelemetry` | `software.amazon.awssdk:cloudwatch`<br>`com.azure:azure-monitor-opentelemetry-exporter` |
| **Relational DB Auth**<br>*(RDS / Azure SQL & PG)* | `boto3`<br>`psycopg[binary]` | `AWSSDK.RDS`<br>`Npgsql` / `Microsoft.Data.SqlClient` | `@aws-sdk/rds-signer`<br>`pg` | `software.amazon.awssdk:rds`<br>`com.azure:azure-identity-extensions` |

---

## 2. BOM (Bill of Materials) за синхронизиране на версии в Java

В Java проекти винаги използвайте BOM, за да избегнете конфликти между транзитивни зависимости на SDK модулите:

```xml
<dependencyManagement>
    <dependencies>
        <dependency>
            <groupId>software.amazon.awssdk</groupId>
            <artifactId>bom</artifactId>
            <version>2.25.20</version>
            <type>pom</type>
            <scope>import</scope>
        </dependency>
        <dependency>
            <groupId>com.azure</groupId>
            <artifactId>azure-sdk-bom</artifactId>
            <version>1.2.23</version>
            <type>pom</type>
            <scope>import</scope>
        </dependency>
    </dependencies>
</dependencyManagement>
```

---

[⬅️ Предишна](10-04-Relational-Databases-IAM-Auth-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](95-Authentication-And-Credential-Chains-Reference.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
