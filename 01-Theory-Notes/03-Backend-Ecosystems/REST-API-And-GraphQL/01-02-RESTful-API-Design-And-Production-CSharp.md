[⬅️ Предишна](01-01-RESTful-API-Design-And-Production-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-03-RESTful-API-Design-And-Production-JavaScript.md)

---

# 🔷 01-02. RESTful API Design, Validation, RFC 9457 & Rate Limiting — C# / .NET

**Резюме:** Продукционна имплементация на ключовите RESTful API механизми в **C# / .NET 8+**. Покрива стандартизирани грешки по **RFC 9457 (`ApiProblemDetails`)**, thread-safe защита от дублирани `POST` заявки чрез **`IdempotencyStore`** с SHA-256 fingerprint, **Cursor (Keyset) пагинация**, **`TokenBucketRateLimiter`**, интеграция с **ASP.NET Core Minimal APIs (`IExceptionHandler`, `TypedResults`)** и изолирани **`xUnit`** тестове.

---

## 1. Стандартизирани Грешки по RFC 9457 (`ApiProblemDetails`)

Използваме неизменяем `sealed record`, който моделира `application/problem+json` структурата със строга типизация:

```csharp
using System.Text.Json.Serialization;

namespace DevLibrary.RestApi;

public sealed record ApiProblemDetails(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("status")] int Status,
    [property: JsonPropertyName("detail")] string Detail,
    [property: JsonPropertyName("instance")] string Instance,
    [property: JsonPropertyName("traceId"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? TraceId = null,
    [property: JsonPropertyName("errors"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string[]>? Errors = null
);

public sealed class ApiProblemException : Exception
{
    public ApiProblemDetails Problem { get; }

    public ApiProblemException(ApiProblemDetails problem)
        : base(problem.Detail)
    {
        Problem = problem;
    }
}
```

---

## 2. Идемпотентност на `POST` Заявки (`IdempotencyStore`)

Thread-safe хранилище с `lock` и SHA-256 проверка на тялото, което връща кеширан отговор при повторен опит и блокира конкурентни или подменени заявки:

```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DevLibrary.RestApi;

public enum IdempotencyStatus
{
    InProgress,
    Completed
}

public sealed record StoredHttpResponse(
    int StatusCode,
    string JsonBody,
    IReadOnlyDictionary<string, string>? Headers = null
);

public sealed class IdempotencyStore
{
    private sealed class IdempotencyEntry
    {
        public required string PayloadHash { get; init; }
        public required IdempotencyStatus Status { get; set; }
        public required DateTimeOffset ExpiresAt { get; set; }
        public StoredHttpResponse? Response { get; set; }
    }

    private readonly TimeSpan _ttl;
    private readonly Dictionary<string, IdempotencyEntry> _entries = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public IdempotencyStore(TimeSpan? ttl = null)
    {
        _ttl = ttl ?? TimeSpan.FromHours(24);
    }

    public static string ComputePayloadHash(string rawJsonPayload)
    {
        using var doc = JsonDocument.Parse(rawJsonPayload);
        string canonical = JsonSerializer.Serialize(doc.RootElement);
        byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(hashBytes);
    }

    public StoredHttpResponse? BeginOrReplay(
        string? key,
        string rawJsonPayload,
        string instance,
        DateTimeOffset? now = null)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ApiProblemException(new ApiProblemDetails(
                Type: "https://example.com",
                Title: "Missing Idempotency-Key Header",
                Status: 400,
                Detail: "Хедърът 'Idempotency-Key' е задължителен за тази операция.",
                Instance: instance
            ));
        }

        DateTimeOffset currentTime = now ?? DateTimeOffset.UtcNow;
        string payloadHash = ComputePayloadHash(rawJsonPayload);

        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var existing) && existing.ExpiresAt <= currentTime)
            {
                _entries.Remove(key);
                existing = null;
            }

            if (existing is null)
            {
                _entries[key] = new IdempotencyEntry
                {
                    PayloadHash = payloadHash,
                    Status = IdempotencyStatus.InProgress,
                    ExpiresAt = currentTime.Add(_ttl)
                };
                return null;
            }

            if (!string.Equals(existing.PayloadHash, payloadHash, StringComparison.Ordinal))
            {
                throw new ApiProblemException(new ApiProblemDetails(
                    Type: "https://example.com",
                    Title: "Idempotency Key Payload Mismatch",
                    Status: 422,
                    Detail: "Същият Idempotency-Key е използван с различно тяло на заявката.",
                    Instance: instance
                ));
            }

            if (existing.Status == IdempotencyStatus.InProgress)
            {
                throw new ApiProblemException(new ApiProblemDetails(
                    Type: "https://example.com",
                    Title: "Concurrent Request In Progress",
                    Status: 409,
                    Detail: "Заявка с този Idempotency-Key все още се обработва.",
                    Instance: instance
                ));
            }

            return existing.Response;
        }
    }

    public void Complete(string key, StoredHttpResponse response, DateTimeOffset? now = null)
    {
        DateTimeOffset currentTime = now ?? DateTimeOffset.UtcNow;
        lock (_gate)
        {
            if (_entries.TryGetValue(key, out var entry))
            {
                entry.Status = IdempotencyStatus.Completed;
                entry.Response = response;
                entry.ExpiresAt = currentTime.Add(_ttl);
            }
        }
    }

    public void Abort(string key)
    {
        lock (_gate)
        {
            _entries.Remove(key);
        }
    }
}
```

---

## 3. Cursor (Keyset) Пагинация & Token Bucket Rate Limiter

Стабилна пагинация без `Skip()`/`OFFSET` деградация и прецизен Token Bucket ограничител на заявките:

```csharp
namespace DevLibrary.RestApi;

public sealed record CursorPage<T>(
    IReadOnlyList<T> Items,
    string? NextCursor,
    bool HasMore
);

public static class KeysetPaginator
{
    private sealed record CursorPayload(long Id);

    public static string EncodeCursor(long lastId)
    {
        string json = JsonSerializer.Serialize(new CursorPayload(lastId));
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static long DecodeCursor(string? cursor, string instance)
    {
        if (string.IsNullOrWhiteSpace(cursor))
            return 0;

        try
        {
            string padded = cursor.Replace('-', '+').Replace('_', '/');
            switch (padded.Length % 4)
            {
                case 2: padded += "=="; break;
                case 3: padded += "="; break;
            }

            byte[] bytes = Convert.FromBase64String(padded);
            var payload = JsonSerializer.Deserialize<CursorPayload>(bytes);
            if (payload is null || payload.Id < 0)
                throw new FormatException("Invalid cursor payload.");

            return payload.Id;
        }
        catch (Exception)
        {
            throw new ApiProblemException(new ApiProblemDetails(
                Type: "https://example.com",
                Title: "Invalid Pagination Cursor",
                Status: 400,
                Detail: "Подаденият курсор за пагинация е невалиден или повреден.",
                Instance: instance
            ));
        }
    }

    public static CursorPage<T> Paginate<T>(
        IEnumerable<T> source,
        Func<T, long> idSelector,
        string? cursor,
        int limit,
        string instance)
    {
        if (limit is < 1 or > 100)
        {
            throw new ApiProblemException(new ApiProblemDetails(
                Type: "https://example.com",
                Title: "Invalid Page Limit",
                Status: 400,
                Detail: "Параметърът 'limit' трябва да бъде между 1 и 100.",
                Instance: instance
            ));
        }

        long afterId = DecodeCursor(cursor, instance);
        var filtered = source
            .OrderBy(idSelector)
            .Where(item => idSelector(item) > afterId)
            .Take(limit + 1)
            .ToList();

        bool hasMore = filtered.Count > limit;
        var pageItems = hasMore ? filtered.Take(limit).ToList() : filtered;
        string? nextCursor = hasMore && pageItems.Count > 0
            ? EncodeCursor(idSelector(pageItems[^1]))
            : null;

        return new CursorPage<T>(pageItems, nextCursor, hasMore);
    }
}

public sealed record RateLimitDecision(
    bool Allowed,
    int Limit,
    int Remaining,
    int RetryAfterSeconds
);

public sealed class TokenBucketRateLimiter
{
    private readonly double _capacity;
    private readonly double _refillRatePerSec;
    private readonly Dictionary<string, (double Available, DateTimeOffset LastUpdated)> _buckets = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public TokenBucketRateLimiter(int capacity, double refillRatePerSec)
    {
        if (capacity <= 0 || refillRatePerSec <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Капацитетът и скоростта трябва да са положителни.");

        _capacity = capacity;
        _refillRatePerSec = refillRatePerSec;
    }

    public RateLimitDecision Consume(string clientKey, double tokens = 1.0, DateTimeOffset? now = null)
    {
        DateTimeOffset currentTime = now ?? DateTimeOffset.UtcNow;

        lock (_gate)
        {
            var (available, lastUpdated) = _buckets.TryGetValue(clientKey, out var state)
                ? state
                : (_capacity, currentTime);

            double elapsedSeconds = Math.Max(0.0, (currentTime - lastUpdated).TotalSeconds);
            available = Math.Min(_capacity, available + elapsedSeconds * _refillRatePerSec);

            if (available >= tokens)
            {
                available -= tokens;
                _buckets[clientKey] = (available, currentTime);
                return new RateLimitDecision(
                    Allowed: true,
                    Limit: (int)_capacity,
                    Remaining: (int)Math.Floor(available),
                    RetryAfterSeconds: 0
                );
            }

            double missing = tokens - available;
            int retryAfter = Math.Max(1, (int)Math.Ceiling(missing / _refillRatePerSec));
            _buckets[clientKey] = (available, currentTime);

            return new RateLimitDecision(
                Allowed: false,
                Limit: (int)_capacity,
                Remaining: 0,
                RetryAfterSeconds: retryAfter
            );
        }
    }
}
```

---

## 4. Продукционна Интеграция с ASP.NET Core 8+ Minimal APIs

В .NET 8+ `IExceptionHandler` прихваща `ApiProblemException` глобално, а `IEndpointFilter` автоматизира идемпотентността и Rate Limiting-а:

```csharp
using Microsoft.AspNetCore.Diagnostics;

namespace DevLibrary.RestApi.Web;

public sealed class GlobalProblemExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ApiProblemException apiEx)
            return false;

        httpContext.Response.StatusCode = apiEx.Problem.Status;
        httpContext.Response.ContentType = "application/problem+json";

        var enriched = apiEx.Problem with { TraceId = httpContext.TraceIdentifier };
        await httpContext.Response.WriteAsJsonAsync(enriched, cancellationToken);
        return true;
    }
}

// Регистрация в Program.cs:
// builder.Services.AddExceptionHandler<GlobalProblemExceptionHandler>();
// builder.Services.AddProblemDetails();
// builder.Services.AddSingleton<IdempotencyStore>();
// builder.Services.AddSingleton(new TokenBucketRateLimiter(capacity: 60, refillRatePerSec: 1.0));
```

---

## 5. Unit Тестове (`xUnit`)

```csharp
using Xunit;

namespace DevLibrary.RestApi.Tests;

public sealed class RestApiPrimitivesTests
{
    [Fact]
    public void IdempotencyStore_ReplaysResponse_AndBlocksConflictsOrMismatches()
    {
        var store = new IdempotencyStore(TimeSpan.FromMinutes(10));
        var t0 = DateTimeOffset.Parse("2026-01-01T10:00:00Z");
        string payload = """{"customerId":"cust-1","amount":120.50,"currency":"EUR"}""";

        // 1. Първа заявка -> null (разрешава изпълнение)
        var first = store.BeginOrReplay("key-100", payload, "/api/v1/orders", t0);
        Assert.Null(first);

        // 2. Конкурентна заявка преди Complete -> 409 Conflict
        var inFlightEx = Assert.Throws<ApiProblemException>(() =>
            store.BeginOrReplay("key-100", payload, "/api/v1/orders", t0.AddSeconds(1)));
        Assert.Equal(409, inFlightEx.Problem.Status);

        // 3. Завършване на заявката
        var stored = new StoredHttpResponse(201, """{"orderId":"ord-55"}""");
        store.Complete("key-100", stored, t0.AddSeconds(2));

        // 4. Повторен опит с идентично тяло -> 201 Replay
        var replayed = store.BeginOrReplay("key-100", payload, "/api/v1/orders", t0.AddSeconds(5));
        Assert.Equal(stored, replayed);

        // 5. Същият ключ с променена сума -> 422 Unprocessable Entity
        var mismatchEx = Assert.Throws<ApiProblemException>(() =>
            store.BeginOrReplay("key-100", """{"customerId":"cust-1","amount":999.00,"currency":"EUR"}""", "/api/v1/orders", t0.AddSeconds(6)));
        Assert.Equal(422, mismatchEx.Problem.Status);
    }

    [Fact]
    public void KeysetPaginator_TraversesItemsSafely_WithoutOffsetDrift()
    {
        var orders = new[] { 10L, 20L, 30L, 40L, 50L }
            .Select(id => new { Id = id, Code = $"ORD-{id}" })
            .ToList();

        var page1 = KeysetPaginator.Paginate(orders, x => x.Id, cursor: null, limit: 2, "/api/v1/orders");
        Assert.Equal(new[] { 10L, 20L }, page1.Items.Select(x => x.Id));
        Assert.True(page1.HasMore);
        Assert.NotNull(page1.NextCursor);

        var page2 = KeysetPaginator.Paginate(orders, x => x.Id, cursor: page1.NextCursor, limit: 2, "/api/v1/orders");
        Assert.Equal(new[] { 30L, 40L }, page2.Items.Select(x => x.Id));
        Assert.True(page2.HasMore);

        var page3 = KeysetPaginator.Paginate(orders, x => x.Id, cursor: page2.NextCursor, limit: 2, "/api/v1/orders");
        Assert.Equal(new[] { 50L }, page3.Items.Select(x => x.Id));
        Assert.False(page3.HasMore);
        Assert.Null(page3.NextCursor);
    }

    [Fact]
    public void TokenBucketRateLimiter_EnforcesBurstCapacity_AndRefillsOverTime()
    {
        var limiter = new TokenBucketRateLimiter(capacity: 2, refillRatePerSec: 0.5);
        var t0 = DateTimeOffset.Parse("2026-01-01T12:00:00Z");

        var d1 = limiter.Consume("tenant-a", now: t0);
        var d2 = limiter.Consume("tenant-a", now: t0);
        var d3 = limiter.Consume("tenant-a", now: t0);

        Assert.True(d1.Allowed);
        Assert.Equal(1, d1.Remaining);
        Assert.True(d2.Allowed);
        Assert.Equal(0, d2.Remaining);
        Assert.False(d3.Allowed);
        Assert.Equal(2, d3.RetryAfterSeconds);

        // След 2 секунди при 0.5 токена/сек има 1 нов токен
        var d4 = limiter.Consume("tenant-a", now: t0.AddSeconds(2));
        Assert.True(d4.Allowed);
        Assert.Equal(0, d4.Remaining);
    }
}
```

---

[⬅️ Предишна](01-01-RESTful-API-Design-And-Production-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-03-RESTful-API-Design-And-Production-JavaScript.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
