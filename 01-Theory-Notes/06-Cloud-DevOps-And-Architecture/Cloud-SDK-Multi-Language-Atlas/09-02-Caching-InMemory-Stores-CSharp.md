[⬅️ Предишна](09-01-Caching-InMemory-Stores-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-03-Caching-InMemory-Stores-JavaScript.md)

---

# 🟣 Тема 09: Caching & In-Memory Stores — C# (.NET) SDK

Асинхронна продукционна имплементация за .NET 8+ чрез **StackExchange.Redis** и **Microsoft.Azure.StackExchangeRedis** (за автентикация без пароли чрез Entra ID).

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="StackExchange.Redis" Version="2.7.33" />
  <PackageReference Include="Microsoft.Azure.StackExchangeRedis" Version="2.0.0" />
  
</ItemGroup>
```

---

## 2. Инициализация за AWS ElastiCache и Azure Cache for Redis

`ConnectionMultiplexer` е проектиран да бъде споделен **Singleton** за целия жизнен цикъл на приложението.

```csharp
using System;
using System.Text.Json;
using System.Threading.Tasks;
using Azure.Identity;
using StackExchange.Redis;

public sealed class RedisCacheService : IAsyncDisposable
{
    private readonly ConnectionMultiplexer _multiplexer;
    private readonly IDatabase _db;

    private RedisCacheService(ConnectionMultiplexer multiplexer)
    {
        _multiplexer = multiplexer;
        _db = _multiplexer.GetDatabase();
    }

    // Фабричен метод за AWS ElastiCache (TLS)
    public static async Task<RedisCacheService> ConnectAwsElastiCacheAsync(string endpoint)
    {
        var options = ConfigurationOptions.Parse(endpoint);
        options.Ssl = true;
        options.AbortOnConnectFail = false;

        var mux = await ConnectionMultiplexer.ConnectAsync(options);
        return new RedisCacheService(mux);
    }

    // Фабричен метод за Azure Cache for Redis с Entra ID (без пароли)
    public static async Task<RedisCacheService> ConnectAzureEntraIdAsync(string hostName)
    {
        var options = ConfigurationOptions.Parse(\$"{hostName}:6380");
        await options.ConfigureForAzureWithTokenCredentialAsync(new DefaultAzureCredential());

        var mux = await ConnectionMultiplexer.ConnectAsync(options);
        return new RedisCacheService(mux);
    }

    public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan ttl)
    {
        RedisValue cached = await _db.StringGetAsync(key);
        if (cached.HasValue)
        {
            return JsonSerializer.Deserialize<T>(cached.ToString());
        }

        T freshValue = await factory();
        if (freshValue is not null)
        {
            string serialized = JsonSerializer.Serialize(freshValue);
            await _db.StringSetAsync(key, serialized, ttl);
        }

        return freshValue;
    }

    public Task InvalidateAsync(string key) => _db.KeyDeleteAsync(key);

    public async ValueTask DisposeAsync() => await _multiplexer.DisposeAsync();
}
```

---

## 3. Пример за употреба

```csharp
using System;
using System.Threading.Tasks;

public record UserProfile(int Id, string Name, string Tier);

public class Program
{
    public static async Task Main()
    {
        // Свързване към Azure Cache for Redis чрез Managed Identity / Entra ID
        await using var cache = await RedisCacheService.ConnectAzureEntraIdAsync("prod-shop.redis.cache.windows.net");

        UserProfile? profile = await cache.GetOrSetAsync(
            key: "users:v1:1042",
            factory: () => Task.FromResult(new UserProfile(1042, "Ivan Petrov", "PRO")),
            ttl: TimeSpan.FromMinutes(10)
        );

        Console.WriteLine(\$"Потребител: {profile?.Name} ({profile?.Tier})");
    }
}
```

---

[⬅️ Предишна](09-01-Caching-InMemory-Stores-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-03-Caching-InMemory-Stores-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
