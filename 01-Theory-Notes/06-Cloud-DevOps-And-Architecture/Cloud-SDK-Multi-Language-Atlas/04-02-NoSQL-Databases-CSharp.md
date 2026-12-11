[⬅️ Предишна](04-01-NoSQL-Databases-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-NoSQL-Databases-JavaScript.md)

---

# 🟣 Тема 04: NoSQL Databases — C# (.NET) SDK

Асинхронна имплементация за .NET 8+ чрез **AWSSDK.DynamoDBv2** и **Microsoft.Azure.Cosmos**.

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="AWSSDK.DynamoDBv2" Version="3.7.302" />
  <PackageReference Include="Microsoft.Azure.Cosmos" Version="3.39.0" />
  
</ItemGroup>
```

---

## 2. Amazon Web Services — Amazon DynamoDB

Използва `DynamoDBContext` (Object Persistence Model) за директно мапване към C# класове.

```csharp
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;

[DynamoDBTable("OrdersTable")]
public class DynamoOrder
{
    [DynamoDBHashKey("PK")]
    public string PartitionKey { get; set; } = string.Empty;

    [DynamoDBRangeKey("SK")]
    public string SortKey { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
    public decimal Total { get; set; }
}

public sealed class DynamoDbRepository
{
    private readonly IDynamoDBContext _context;

    public DynamoDbRepository(RegionEndpoint region)
    {
        var client = new AmazonDynamoDBClient(region);
        _context = new DynamoDBContext(client);
    }

    public Task SaveAsync(DynamoOrder order, CancellationToken ct = default)
        => _context.SaveAsync(order, ct);

    public Task<DynamoOrder?> GetAsync(string pk, string sk, CancellationToken ct = default)
        => _context.LoadAsync<DynamoOrder?>(pk, sk, ct);
}
```

---

## 3. Microsoft Azure — Azure Cosmos DB

`CosmosClient` трябва да се регистрира като **Singleton** в .NET приложението.

```csharp
using System.Net;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Azure.Identity;
using Microsoft.Azure.Cosmos;

public record CosmosOrder(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("userId")] string UserId,
    string Status,
    decimal Total
);

public sealed class CosmosDbRepository
{
    private readonly Container _container;

    public CosmosDbRepository(string endpoint, string databaseName, string containerName)
    {
        var client = new CosmosClient(endpoint, new DefaultAzureCredential());
        _container = client.GetContainer(databaseName, containerName);
    }

    public async Task UpsertAsync(CosmosOrder order, CancellationToken ct = default)
    {
        await _container.UpsertItemAsync(order, new PartitionKey(order.UserId), cancellationToken: ct);
    }

    public async Task<CosmosOrder?> ReadAsync(string id, string userId, CancellationToken ct = default)
    {
        try
        {
            ItemResponse<CosmosOrder> response = await _container.ReadItemAsync<CosmosOrder>(
                id, new PartitionKey(userId), cancellationToken: ct);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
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
        // AWS DynamoDB пример
        var dynamoRepo = new DynamoDbRepository(RegionEndpoint.EUCentral1);
        await dynamoRepo.SaveAsync(new DynamoOrder
        {
            PartitionKey = "USER#101",
            SortKey = "ORDER#5001",
            Status = "PAID",
            Total = 120.50m
        });

        // Azure Cosmos DB пример
        var cosmosRepo = new CosmosDbRepository(
            "https://azure.com", "ShopDB", "Orders");
        await cosmosRepo.UpsertAsync(new CosmosOrder("5001", "101", "PAID", 120.50m));
        CosmosOrder? loaded = await cosmosRepo.ReadAsync("5001", "101");
        Console.WriteLine(\$"Cosmos Order Status: {loaded?.Status}");
    }
}
```

---

[⬅️ Предишна](04-01-NoSQL-Databases-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-NoSQL-Databases-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
