[⬅️ Предишна: 02-00. Файлове и Бази Данни: Amazon S3 & Amazon RDS](02-00-AWS-Storage-S3-And-RDS.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 03-00. Сигурност и Достъп: AWS IAM & Secrets Manager](03-00-AWS-Security-IAM-And-Secrets.md)

---

# 🟠 02-01. Синтаксис: Работа с Amazon S3 от C# (`AWSSDK.S3`) & AWS CLI

> **Резюме:** Практически примери с коментиран код за управление на S3 кофи и файлове през терминала (`aws s3`) и директно от ASP.NET Core приложение чрез официалния NuGet пакет **`AWSSDK.S3`** (включително генериране на сигурни **Pre-Signed URL** линкове).

---

## 1. Управление на Файлове с AWS CLI (`aws s3`)

```bash
# Създаване на нова S3 кофа в региона Франкфурт (eu-central-1)
aws s3 mb s3://enterprise-reports-prod-eu-2026 --region eu-central-1

# Блокиране на всякакъв публичен достъп (Златна практика за сигурност!)
aws s3api put-public-access-block \
  --bucket enterprise-reports-prod-eu-2026 \
  --public-access-block-configuration "BlockPublicAcls=true,IgnorePublicAcls=true,BlockPublicPolicy=true,RestrictPublicBuckets=true"

# Качване на единичен файл в S3
aws s3 cp ./report-april.pdf s3://enterprise-reports-prod-eu-2026/2026/04/report-april.pdf

# Синхронизиране на цяла локална папка към S3 (качва само новите/променените файлове)
aws s3 sync ./exported-reports s3://enterprise-reports-prod-eu-2026/backups/ --delete

# Извеждане на списък с всички файлове в кофата
aws s3 ls s3://enterprise-reports-prod-eu-2026 --recursive --human-readable
```

---

## 2. Работа с Amazon S3 от ASP.NET Core (`AWSSDK.S3`)

### Инсталация на NuGet пакетите
```bash
dotnet add package AWSSDK.S3
dotnet add package AWSSDK.Extensions.NETCore.Setup
```

### Регистрация в Dependency Injection (`Program.cs`)
```csharp
using Amazon.S3;

var builder = WebApplication.CreateBuilder(args);

// Автоматично чете настройките от appsettings.json (секция "AWS")
// и използва IAM Role в продукция или ~/.aws/credentials при локална разработка!
builder.Services.AddDefaultAWSOptions(builder.Configuration.GetAWSOptions());
builder.Services.AddAWSService<IAmazonS3>();
```

### Пълен S3 Сървис в C# (Качване, Сваляне и Pre-Signed URL)
```csharp
using Amazon.S3;
using Amazon.S3.Model;

public sealed class S3FileStorageService
{
    private readonly IAmazonS3 _s3Client;
    private const string BucketName = "enterprise-reports-prod-eu-2026";

    public S3FileStorageService(IAmazonS3 s3Client)
    {
        _s3Client = s3Client;
    }

    // 1. Асинхронно качване на файл (Stream) в частна S3 кофа
    public async Task<string> UploadFileAsync(Stream fileStream, string objectKey, string contentType, CancellationToken ct = default)
    {
        var request = new PutObjectRequest
        {
            BucketName = BucketName,
            Key = objectKey,                 // напр. "reports/2026/audit-01.pdf"
            InputStream = fileStream,
            ContentType = contentType,
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256 // Криптиране на диска
        };

        await _s3Client.PutObjectAsync(request, ct);
        return objectKey;
    }

    // 2. Генериране на временен Pre-Signed URL (валиден 15 минути) за сигурно сваляне
    public string GenerateDownloadUrl(string objectKey, int expirationMinutes = 15)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = BucketName,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(expirationMinutes)
        };

        // Не прави мрежова заявка — изчислява подписа локално чрез HMAC-SHA256!
        return _s3Client.GetPreSignedURL(request);
    }

    // 3. Изтриване на файл от S3
    public async Task DeleteFileAsync(string objectKey, CancellationToken ct = default)
    {
        await _s3Client.DeleteObjectAsync(BucketName, objectKey, ct);
    }
}
```

---

[⬅️ Предишна: 02-00. Файлове и Бази Данни: Amazon S3 & Amazon RDS](02-00-AWS-Storage-S3-And-RDS.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 03-00. Сигурност и Достъп: AWS IAM & Secrets Manager](03-00-AWS-Security-IAM-And-Secrets.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
