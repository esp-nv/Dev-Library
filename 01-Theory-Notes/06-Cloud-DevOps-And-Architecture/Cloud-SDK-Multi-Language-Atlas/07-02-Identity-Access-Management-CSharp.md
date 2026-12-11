[⬅️ Предишна](07-01-Identity-Access-Management-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-03-Identity-Access-Management-JavaScript.md)

---

# 🟣 Тема 07: Identity & Access Management — C# (.NET) SDK

Асинхронна имплементация за .NET 8+ чрез **AWSSDK.SecurityToken (STS)** и **Azure.Identity**.

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="AWSSDK.SecurityToken" Version="3.7.301" />
  
</ItemGroup>
```

---

## 2. Amazon Web Services — AWS STS

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.Runtime;
using Amazon.SecurityToken;
using Amazon.SecurityToken.Model;

public sealed class AwsIdentityService : IDisposable
{
    private readonly IAmazonSecurityTokenService _stsClient;

    public AwsIdentityService(RegionEndpoint region)
    {
        _stsClient = new AmazonSecurityTokenServiceClient(region);
    }

    public async Task<string> GetCurrentCallerArnAsync(CancellationToken ct = default)
    {
        GetCallerIdentityResponse response = await _stsClient.GetCallerIdentityAsync(
            new GetCallerIdentityRequest(), ct);
        return response.Arn;
    }

    public async Task<SessionAWSCredentials> AssumeRoleAsync(
        string roleArn, string sessionName, int durationSeconds = 3600, CancellationToken ct = default)
    {
        var request = new AssumeRoleRequest
        {
            RoleArn = roleArn,
            RoleSessionName = sessionName,
            DurationSeconds = durationSeconds
        };

        AssumeRoleResponse response = await _stsClient.AssumeRoleAsync(request, ct);
        Credentials creds = response.Credentials;

        return new SessionAWSCredentials(creds.AccessKeyId, creds.SecretAccessKey, creds.SessionToken);
    }

    public void Dispose() => _stsClient.Dispose();
}
```

---

## 3. Microsoft Azure — Entra ID (`TokenCredential`)

```csharp
using System.Threading;
using System.Threading.Tasks;
using Azure.Core;
using Azure.Identity;

public sealed class AzureIdentityService
{
    private readonly TokenCredential _credential;

    public AzureIdentityService()
    {
        _credential = new DefaultAzureCredential();
    }

    public async Task<string> GetAccessTokenAsync(
        string scope = "https://azure.com", CancellationToken ct = default)
    {
        var context = new TokenRequestContext(new[] { scope });
        AccessToken token = await _credential.GetTokenAsync(context, ct);
        return token.Token;
    }
}
```

---

## 4. Пример за употреба

```csharp
using System;
using System.Threading.Tasks;
using Amazon;
using Amazon.Runtime;

public class Program
{
    public static async Task Main()
    {
        // AWS STS пример
        using var awsIdentity = new AwsIdentityService(RegionEndpoint.EUCentral1);
        string callerArn = await awsIdentity.GetCurrentCallerArnAsync();
        Console.WriteLine(\$"Текущ AWS ARN: {callerArn}");

        SessionAWSCredentials tempCreds = await awsIdentity.AssumeRoleAsync(
            "arn:aws:iam::987654321098:role/CrossAccountReadOnlyRole",
            "DotNetAuditSession");
        Console.WriteLine("Временните AWS ключове са генерирани успешно.");

        // Azure Entra ID пример
        var azureIdentity = new AzureIdentityService();
        string bearerToken = await azureIdentity.GetAccessTokenAsync();
        Console.WriteLine(\$"Entra ID Bearer Token получен (Изтича / валиден): {bearerToken.Length} символа.");
    }
}
```

---

[⬅️ Предишна](07-01-Identity-Access-Management-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-03-Identity-Access-Management-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
