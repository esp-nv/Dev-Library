[⬅️ Предишна](10-01-Relational-Databases-IAM-Auth-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-03-Relational-Databases-IAM-Auth-JavaScript.md)

---

# 🟣 Тема 10: Relational Databases & IAM Auth — C# (.NET) SDK

Асинхронна продукционна имплементация за .NET 8+ с нативна поддръжка на автоматично подновяване на токени чрез **Npgsql (`UsePeriodicPasswordProvider`)** и **Microsoft.Data.SqlClient (`Active Directory Default`)**.

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="AWSSDK.RDS" Version="3.7.305" />
  <PackageReference Include="Npgsql" Version="8.0.3" />
  <PackageReference Include="Microsoft.Data.SqlClient" Version="5.2.0" />
  
</ItemGroup>
```

---

## 2. Amazon Web Services — RDS PostgreSQL с `NpgsqlDataSource`

`NpgsqlDataSourceBuilder.UsePeriodicPasswordProvider` автоматично прегенерира IAM токена в кеша на пула на всеки 10 минути.

```csharp
using System;
using System.Threading.Tasks;
using Amazon;
using Amazon.RDS.Util;
using Npgsql;

public static class AwsRdsDataSourceFactory
{
    public static NpgsqlDataSource CreateIamDataSource(
        string host, int port, string database, string dbUser, RegionEndpoint region)
    {
        var connString = \$"Host={host};Port={port};Database={database};Username={dbUser};SSL Mode=Require;";
        var builder = new NpgsqlDataSourceBuilder(connString);

        builder.UsePeriodicPasswordProvider(
            passwordProvider: (_, _) =>
            {
                string token = RDSAuthTokenGenerator.GenerateAuthToken(region, host, port, dbUser);
                return new ValueTask<string>(token);
            },
            successRefreshInterval: TimeSpan.FromMinutes(10),
            failureRefreshInterval: TimeSpan.FromSeconds(10)
        );

        return builder.Build();
    }
}
```

---

## 3. Microsoft Azure — Azure SQL Database с Entra ID

Драйверът `Microsoft.Data.SqlClient` поддържа нативно `Authentication=Active Directory Default`, което автоматично използва `DefaultAzureCredential` (Managed Identity / Azure CLI).

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

public sealed class AzureSqlRepository
{
    private readonly string _connectionString;

    public AzureSqlRepository(string serverFqdn, string database)
    {
        _connectionString =
            \$"Server=tcp:{serverFqdn},1433;Initial Catalog={database};" +
            "Encrypt=True;TrustServerCertificate=False;Authentication=Active Directory Default;";
    }

    public async Task<DateTime> GetServerTimeAsync(CancellationToken ct = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);

        await using var cmd = new SqlCommand("SELECT SYSUTCDATETIME();", connection);
        object? result = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToDateTime(result);
    }
}
```

---

## 4. Пример за употреба

```csharp
using System;
using System.Threading.Tasks;
using Amazon;

public class Program
{
    public static async Task Main()
    {
        // AWS RDS PostgreSQL пример
        await using var rdsSource = AwsRdsDataSourceFactory.CreateIamDataSource(
            "https://amazonaws.com",
            5432, "orders_db", "iam_app_user", RegionEndpoint.EUCentral1);

        await using var pgConn = await rdsSource.OpenConnectionAsync();
        await using var pgCmd = pgConn.CreateCommand();
        pgCmd.CommandText = "SELECT version();";
        Console.WriteLine(\$"AWS RDS Version: {await pgCmd.ExecuteScalarAsync()}");

        // Azure SQL Database пример
        var sqlRepo = new AzureSqlRepository("prod-orders-sql.database.windows.net", "OrdersDB");
        DateTime utcNow = await sqlRepo.GetServerTimeAsync();
        Console.WriteLine(\$"Azure SQL UTC Time: {utcNow:O}");
    }
}
```

---

[⬅️ Предишна](10-01-Relational-Databases-IAM-Auth-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-03-Relational-Databases-IAM-Auth-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
