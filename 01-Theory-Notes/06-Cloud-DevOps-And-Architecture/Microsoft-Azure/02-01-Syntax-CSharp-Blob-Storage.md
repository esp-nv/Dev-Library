[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 02-00. Данни и Файлове: Azure Blob Storage & Azure SQL](02-00-Azure-Storage-And-Databases.md) | [➡️ Следваща: 03-00. Сигурност и Тайни: Azure Key Vault & Managed Identity](03-00-Azure-Security-KeyVault-And-Identity.md)

---

# ☁️ 02-01. Качване и Четене на Файлове от C# (`Azure.Storage.Blobs`) — Syntax

> **Резюме:** Пълен, готов за директно използване C# пример за **ASP.NET Core Web API** — как да инсталирате официалния NuGet пакет `Azure.Storage.Blobs`, да го регистрирате в Dependency Injection и да качвате, изтегляте и триете файлове в **Azure Blob Storage**.

---

## 1. Инсталиране на NuGet Пакетите

```bash
dotnet add package Azure.Storage.Blobs
dotnet add package Azure.Identity
```

---

## 2. Регистрация в `Program.cs` (С Поддръжка на Managed Identity)

```csharp
using Azure.Identity;
using Azure.Storage.Blobs;

var builder = WebApplication.CreateBuilder(args);

// Модерен начин без пароли (чрез DefaultAzureCredential — работи и локално, и в Azure!):
var storageUri = new Uri("https://windows.net");
builder.Services.AddSingleton(new BlobServiceClient(storageUri, new DefaultAzureCredential()));

var app = builder.Build();
```

---

## 3. Пълен C# Сървис за Работа с Файлове (`BlobStorageService.cs`)

```csharp
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace ShopApp.Infrastructure.Storage;

public class BlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private const string ContainerName = "product-images";

    public BlobStorageService(BlobServiceClient blobServiceClient)
    {
        _blobServiceClient = blobServiceClient;
    }

    // 1. КАЧВАНЕ НА ФАЙЛ (Upload) и връщане на неговия URL адрес
    public async Task<string> UploadFileAsync(IFormFile file, CancellationToken ct = default)
    {
        // Взимаме референция към контейнера и го създаваме, ако още не съществува
        var containerClient = _blobServiceClient.GetBlobContainerClient(ContainerName);
        await containerClient.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: ct);

        // Генерираме уникално име на файла, за да не презапишем чужда снимка!
        var uniqueFileName = \$"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var blobClient = containerClient.GetBlobClient(uniqueFileName);

        // Задаваме правилния Content-Type (напр. image/jpeg), за да се отваря в браузъра, а не да се сваля
        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = file.ContentType }
        };

        await using var stream = file.OpenReadStream();
        await blobClient.UploadAsync(stream, uploadOptions, ct);

        return blobClient.Uri.ToString(); // Напр. https://windows.net
    }

    // 2. ИЗТЕГЛЯНЕ НА ФАЙЛ (Download)
    public async Task<(Stream Content, string ContentType)?> DownloadFileAsync(string blobName, CancellationToken ct = default)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(ContainerName);
        var blobClient = containerClient.GetBlobClient(blobName);

        if (!await blobClient.ExistsAsync(ct))
            return null;

        var response = await blobClient.DownloadStreamingAsync(cancellationToken: ct);
        return (response.Value.Content, response.Value.Details.ContentType);
    }

    // 3. ИЗТРИВАНЕ НА ФАЙЛ (Delete)
    public async Task DeleteFileAsync(string blobName, CancellationToken ct = default)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(ContainerName);
        var blobClient = containerClient.GetBlobClient(blobName);

        await blobClient.DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: ct);
    }
}
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 02-00. Данни и Файлове: Azure Blob Storage & Azure SQL](02-00-Azure-Storage-And-Databases.md) | [➡️ Следваща: 03-00. Сигурност и Тайни: Azure Key Vault & Managed Identity](03-00-Azure-Security-KeyVault-And-Identity.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
