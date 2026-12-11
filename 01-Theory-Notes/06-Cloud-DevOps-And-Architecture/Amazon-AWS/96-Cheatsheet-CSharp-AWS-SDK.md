[⬅️ Предишна: 95-Cheatsheet. AWS CLI v2 Команди (S3, EC2, ECR, IAM, ECS, Lambda)](95-Cheatsheet-AWS-CLI-Commands.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 97-Troubleshooting. Чести Грешки в AWS (AccessDenied, Security Groups, Billing)](97-Troubleshooting-AWS-Errors.md)

---

# 🟠 96-Cheatsheet. C# AWS SDK (`AWSSDK.*`) Шпаргалка

> **Резюме:** Готови шаблони за интегриране на **AWS SDK for .NET** в ASP.NET Core приложения — конфигурация в `Program.cs`, верига за търсене на Credentials и най-често използваните методи за **S3**, **SQS** и **Secrets Manager**.

---

## 1. NuGet Пакети и DI Регистрация (`Program.cs`)

```bash
dotnet add package AWSSDK.Extensions.NETCore.Setup
dotnet add package AWSSDK.S3
dotnet add package AWSSDK.SQS
dotnet add package AWSSDK.SecretsManager
```

```csharp
using Amazon.S3;
using Amazon.SQS;
using Amazon.SecretsManager;

var builder = WebApplication.CreateBuilder(args);

// Регистрира AWS опциите и услугата в стандартния .NET DI контейнер
builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());
builder.Services.AddAWSService<IAmazonS3>();
builder.Services.AddAWSService<IAmazonSQS>();
builder.Services.AddAWSService<IAmazonSecretsManager>();
```

### Как AWS SDK намира ключове автоматично (Default Credential Provider Chain)?
1. **Environment Variables:** `AWS_ACCESS_KEY_ID` и `AWS_SECRET_ACCESS_KEY`.
2. **Локален профил (при разработка):** `~/.aws/credentials` (създаден от `aws configure`).
3. **ECS Task Role / Lambda Execution Role:** Автоматични временни токени в контейнер/функция.
4. **EC2 Instance Profile (IMDSv2):** Автоматична IAM роля на виртуалната машина.

---

## 2. Бързи Операции по Услуги

### Amazon S3 (`IAmazonS3`)
```csharp
// Качване на поток (Stream)
await s3.PutObjectAsync(new PutObjectRequest
{
    BucketName = "my-bucket",
    Key = "avatars/user-1.png",
    InputStream = stream,
    ContentType = "image/png"
}, ct);

// Сваляне на обект
using GetObjectResponse obj = await s3.GetObjectAsync("my-bucket", "avatars/user-1.png", ct);
await obj.ResponseStream.CopyToAsync(destinationStream, ct);

// Генериране на временен Pre-Signed URL (без мрежова заявка)
string url = s3.GetPreSignedURL(new GetPreSignedUrlRequest
{
    BucketName = "my-bucket",
    Key = "avatars/user-1.png",
    Expires = DateTime.UtcNow.AddMinutes(10)
});
```

### Amazon SQS (`IAmazonSQS`)
```csharp
// Изпращане на съобщение
await sqs.SendMessageAsync(new SendMessageRequest
{
    QueueUrl = queueUrl,
    MessageBody = JsonSerializer.Serialize(payload)
}, ct);

// Четене с Long Polling (20 сек.) и изтриване след обработка
var res = await sqs.ReceiveMessageAsync(new ReceiveMessageRequest
{
    QueueUrl = queueUrl,
    MaxNumberOfMessages = 10,
    WaitTimeSeconds = 20
}, ct);

foreach (var msg in res.Messages)
{
    // Обработка на msg.Body ...
    await sqs.DeleteMessageAsync(queueUrl, msg.ReceiptHandle, ct);
}
```

### AWS Secrets Manager (`IAmazonSecretsManager`)
```csharp
var secret = await secrets.GetSecretValueAsync(new GetSecretValueRequest
{
    SecretId = "prod/api/connection-string",
    VersionStage = "AWSCURRENT"
}, ct);

string rawJson = secret.SecretString;
```

---

[⬅️ Предишна: 95-Cheatsheet. AWS CLI v2 Команди (S3, EC2, ECR, IAM, ECS, Lambda)](95-Cheatsheet-AWS-CLI-Commands.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 97-Troubleshooting. Чести Грешки в AWS (AccessDenied, Security Groups, Billing)](97-Troubleshooting-AWS-Errors.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
