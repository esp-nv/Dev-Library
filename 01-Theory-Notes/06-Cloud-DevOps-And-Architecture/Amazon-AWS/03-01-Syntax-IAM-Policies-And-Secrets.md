[⬅️ Предишна: 03-00. Сигурност и Достъп: AWS IAM & Secrets Manager](03-00-AWS-Security-IAM-And-Secrets.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 04-00. Мониторинг и Опашки: CloudWatch, SQS & SNS](04-00-AWS-Monitoring-And-Messaging.md)

---

# 🟠 03-01. Синтаксис: IAM Policies & C# AWS Secrets Manager

> **Резюме:** Практически примери с коментиран JSON синтаксис за писане на **IAM Policy** (по принципа на най-малките привилегии) и директно зареждане на тайни от **AWS Secrets Manager** в C# чрез **`AWSSDK.SecretsManager`**.

---

## 1. Анатомия на IAM Policy (JSON)

Всяко правило (`Statement`) съдържа четири задължителни елемента: **`Effect`**, **`Action`**, **`Resource`** и опционално **`Condition`**.

```json
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Sid": "AllowReadWriteOnlyToInvoicesFolder",
      "Effect": "Allow",
      "Action": [
        "s3:GetObject",
        "s3:PutObject",
        "s3:DeleteObject"
      ],
      "Resource": "arn:aws:s3:::enterprise-reports-prod-eu-2026/invoices/*"
    },
    {
      "Sid": "AllowReadingProdDatabaseSecret",
      "Effect": "Allow",
      "Action": "secretsmanager:GetSecretValue",
      "Resource": "arn:aws:secretsmanager:eu-central-1:123456789012:secret:prod/student-api/db-*"
    }
  ]
}
```

> **Забележка за ARN (Amazon Resource Name):** Всеки ресурс в AWS има уникален адрес във формат `arn:aws:услуга:регион:account-id:ресурс`. Никога не слагайте `"Resource": "*"` в продукционни политики!

---

## 2. Създаване и Четене на Тайна с AWS CLI

```bash
# Записване на JSON с данни за връзка към базата в Secrets Manager
aws secretsmanager create-secret \
  --name prod/student-api/db \
  --description "PostgreSQL RDS credentials for Student API" \
  --secret-string '{"host":"https://amazonaws.com","port":5432,"username":"app_user","password":"SuperSecretPassword123!"}'

# Извличане на стойността през терминала
aws secretsmanager get-secret-value \
  --secret-id prod/student-api/db \
  --query SecretString \
  --output text
```

---

## 3. Зареждане на Тайни от AWS Secrets Manager в C#

### Инсталация на NuGet пакета
```bash
dotnet add package AWSSDK.SecretsManager
```

### Коментиран C# Сървис с Кеширане в Паметта
```csharp
using System.Text.Json;
using Amazon;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;

public sealed record DatabaseSecret(string Host, int Port, string Username, string Password);

public sealed class AwsSecretsService
{
    private readonly IAmazonSecretsManager _secretsClient;

    public AwsSecretsService(string region = "eu-central-1")
    {
        // Използва автоматично IAM Role на EC2/ECS или локалния профил
        _secretsClient = new AmazonSecretsManagerClient(RegionEndpoint.GetBySystemName(region));
    }

    public async Task<DatabaseSecret> GetDatabaseSecretAsync(string secretName, CancellationToken ct = default)
    {
        var request = new GetSecretValueRequest
        {
            SecretId = secretName,
            VersionStage = "AWSCURRENT" // Винаги взима актуалната ротирана версия
        };

        GetSecretValueResponse response = await _secretsClient.GetSecretValueAsync(request, ct);

        if (string.IsNullOrWhiteSpace(response.SecretString))
            throw new InvalidOperationException(\$"Secret '{secretName}' does not contain a string value.");

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<DatabaseSecret>(response.SecretString, options)
               ?? throw new InvalidOperationException("Failed to deserialize database secret.");
    }
}
```

> **Инженерна бележка:** Кеширайте прочетените тайни в паметта (напр. за 15–60 минути), вместо да викате `GetSecretValueAsync` при всяка HTTP заявка, за да избегнете забавяне и излишни API такси!

---

[⬅️ Предишна: 03-00. Сигурност и Достъп: AWS IAM & Secrets Manager](03-00-AWS-Security-IAM-And-Secrets.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 04-00. Мониторинг и Опашки: CloudWatch, SQS & SNS](04-00-AWS-Monitoring-And-Messaging.md)

© 2026 Dev-Library / 🟠 Amazon Web Services

