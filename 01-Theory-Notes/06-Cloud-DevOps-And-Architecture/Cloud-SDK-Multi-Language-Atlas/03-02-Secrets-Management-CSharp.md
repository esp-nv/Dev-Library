[⬅️ Предишна](03-01-Secrets-Management-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-Secrets-Management-JavaScript.md)

---

# 🟣 Тема 03: Secrets Management — C# (.NET) SDK

Асинхронна продукционна имплементация за .NET 8+ чрез официалните NuGet пакети **AWSSDK.SecretsManager** и **Azure.Security.KeyVault.Secrets**.

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="AWSSDK.SecretsManager" Version="3.7.302" />
  
  <PackageReference Include="Azure.Security.KeyVault.Secrets" Version="4.6.0" />
</ItemGroup>
```

---

## 2. Amazon Web Services — AWS Secrets Manager

```csharp
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;

public sealed class AwsSecretsService : IDisposable
{
    private readonly IAmazonSecretsManager _client;

    public AwsSecretsService(RegionEndpoint region)
    {
        _client = new AmazonSecretsManagerClient(region);
    }

    public async Task<string> GetSecretStringAsync(string secretName, CancellationToken ct = default)
    {
        var request = new GetSecretValueRequest
        {
            SecretId = secretName,
            VersionStage = "AWSCURRENT"
        };

        GetSecretValueResponse response = await _client.GetSecretValueAsync(request, ct);
        return response.SecretString;
    }

    public async Task<T?> GetSecretJsonAsync<T>(string secretName, CancellationToken ct = default)
    {
        string json = await GetSecretStringAsync(secretName, ct);
        return JsonSerializer.Deserialize<T>(json);
    }

    public void Dispose() => _client.Dispose();
}
```

---

## 3. Microsoft Azure — Azure Key Vault

`SecretClient` е thread-safe и в ASP.NET Core приложения трябва да се регистрира като **Singleton** в DI контейнера.

```csharp
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

public sealed class AzureKeyVaultService
{
    private readonly SecretClient _client;

    public AzureKeyVaultService(string vaultUrl)
    {
        _client = new SecretClient(new Uri(vaultUrl), new DefaultAzureCredential());
    }

    public async Task<string> GetSecretStringAsync(string secretName, CancellationToken ct = default)
    {
        KeyVaultSecret secret = await _client.GetSecretAsync(secretName, cancellationToken: ct);
        return secret.Value;
    }

    public async Task<T?> GetSecretJsonAsync<T>(string secretName, CancellationToken ct = default)
    {
        string json = await GetSecretStringAsync(secretName, ct);
        return JsonSerializer.Deserialize<T>(json);
    }
}
```

---

## 4. Модел и пример за употреба

```csharp
public record DatabaseSecret(string Host, int Port, string Username, string Password);

public class Program
{
    public static async Task Main()
    {
        // AWS пример
        using var awsService = new AwsSecretsService(RegionEndpoint.EUCentral1);
        DatabaseSecret? awsDb = await awsService.GetSecretJsonAsync<DatabaseSecret>("prod/orders/db");
        Console.WriteLine(\$"AWS DB Host: {awsDb?.Host}");

        // Azure пример
        var azureService = new AzureKeyVaultService("https://azure.net");
        string apiKey = await azureService.GetSecretStringAsync("ExternalPaymentApiKey");
        Console.WriteLine("Azure API Key успешно извлечен.");
    }
}
```

---

[⬅️ Предишна](03-01-Secrets-Management-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-Secrets-Management-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
