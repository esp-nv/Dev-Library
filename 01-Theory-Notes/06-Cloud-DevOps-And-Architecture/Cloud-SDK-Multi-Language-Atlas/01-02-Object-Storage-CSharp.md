[⬅️ Предишна: 01-01. Python Имплементация](01-01-Object-Storage-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-03. JavaScript Имплементация](01-03-Object-Storage-JavaScript.md)

---

# 🟣 01-02. C# Имплементация (`AWSSDK.S3` & `Azure.Storage.Blobs`)

## 1. Инсталация
```bash
dotnet add package AWSSDK.S3
dotnet add package Azure.Storage.Blobs
dotnet add package Azure.Identity
```

---

## 2. 🟠 Amazon S3 с `AWSSDK.S3`
```csharp
using Amazon.S3;
using Amazon.S3.Model;

public sealed class AwsS3StorageService(IAmazonS3 s3Client)
{
    public async Task UploadStreamAsync(string bucket, string key, Stream stream, string contentType, CancellationToken ct = default)
    {
        var request = new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = stream,
            ContentType = contentType,
            AutoCloseStream = false
        };
        await s3Client.PutObjectAsync(request, ct);
    }

    public async Task DownloadToStreamAsync(string bucket, string key, Stream destination, CancellationToken ct = default)
    {
        using GetObjectResponse response = await s3Client.GetObjectAsync(bucket, key, ct);
        await response.ResponseStream.CopyToAsync(destination, ct);
    }

    public string GeneratePreSignedUrl(string bucket, string key, int minutes = 15)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucket,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(minutes)
        };
        return s3Client.GetPreSignedURL(request);
    }
}
```

---

## 3. 🔵 Azure Blob Storage с `Azure.Storage.Blobs`
```csharp
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;

public sealed class AzureBlobStorageService
{
    private readonly BlobServiceClient _serviceClient =
        new(new Uri("https://windows.net"), new DefaultAzureCredential());

    public async Task UploadStreamAsync(string container, string blobName, Stream stream, string contentType, CancellationToken ct = default)
    {
        BlobClient blobClient = _serviceClient.GetBlobContainerClient(container).GetBlobClient(blobName);
        await blobClient.UploadAsync(stream, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        }, ct);
    }

    public async Task DownloadToStreamAsync(string container, string blobName, Stream destination, CancellationToken ct = default)
    {
        BlobClient blobClient = _serviceClient.GetBlobContainerClient(container).GetBlobClient(blobName);
        await blobClient.DownloadToAsync(destination, ct);
    }

    public async Task<Uri> GenerateUserDelegationSasAsync(string container, string blobName, int minutes = 15, CancellationToken ct = default)
    {
        DateTimeOffset startsOn = DateTimeOffset.UtcNow;
        DateTimeOffset expiresOn = startsOn.AddMinutes(minutes);

        UserDelegationKey delegationKey = await _serviceClient.GetUserDelegationKeyAsync(startsOn, expiresOn, ct);
        BlobClient blobClient = _serviceClient.GetBlobContainerClient(container).GetBlobClient(blobName);

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = container,
            BlobName = blobName,
            Resource = "b",
            StartsOn = startsOn,
            ExpiresOn = expiresOn
        };
        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        string sasQuery = sasBuilder.ToSasQueryParameters(delegationKey, _serviceClient.AccountName).ToString();
        return new UriBuilder(blobClient.Uri) { Query = sasQuery }.Uri;
    }
}
```

---

## 4. C# Cheat Sheet

| Операция | 🟠 `IAmazonS3` | 🔵 `BlobClient` |
| :--- | :--- | :--- |
| **Качване** | `await s3.PutObjectAsync(req, ct)` | `await blob.UploadAsync(stream, options, ct)` |
| **Сваляне** | `using var res = await s3.GetObjectAsync(...)` | `await blob.DownloadToAsync(destStream, ct)` |
| **Изтриване** | `await s3.DeleteObjectAsync(bucket, key, ct)` | `await blob.DeleteIfExistsAsync(cancellationToken: ct)` |
| **Pre-Signed** | `s3.GetPreSignedURL(req)` (синхронен) | `sasBuilder.ToSasQueryParameters(delegationKey, acc)` |

---

[⬅️ Предишна: 01-01. Python Имплементация](01-01-Object-Storage-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-03. JavaScript Имплементация](01-03-Object-Storage-JavaScript.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
