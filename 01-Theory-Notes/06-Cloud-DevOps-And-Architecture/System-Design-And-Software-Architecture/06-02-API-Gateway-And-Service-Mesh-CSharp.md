[⬅️ Предишна](06-01-API-Gateway-And-Service-Mesh-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-API-Gateway-And-Service-Mesh-JavaScript.md)

---

# 🔷 06-02. API Gateway, BFF & Service Mesh — C# (.NET 8+)

**Резюме:** Продукционна имплементация на шаблоните **API Gateway, BFF & Service Mesh** в **C# / .NET 8+**. Покрива потокобезопасен **Token Bucket Rate Limiter** с .NET 8 `TimeProvider`, **API Gateway Router & Header Sanitizer** (HMAC/JWT верификация и защита от spoofing на `X-User-*` хедъри), асинхронен **Mobile BFF Response Aggregator** (`Task.WhenAll`), официалните .NET инструменти (**YARP — Yet Another Reverse Proxy**, `System.Threading.RateLimiting`, **Istio / Linkerd**) и изолирани **xUnit** тестове.

---

## 1. Token Bucket Rate Limiter (Ограничаване на трафика)

Потокобезопасна имплементация на **Token Bucket**, използваща .NET 8 `TimeProvider`, която позволява кратки пикове (**Bursts**) до `capacity` и попълва жетони с константна скорост в секунда:

```csharp
using System;
using System.Collections.Concurrent;

namespace DevLibrary.Gateway;

public sealed class TokenBucketRateLimiter
{
    private sealed class BucketState(double tokens, DateTimeOffset lastRefill)
    {
        public double Tokens { get; set; } = tokens;
        public DateTimeOffset LastRefill { get; set; } = lastRefill;
        public object SyncLock { get; } = new();
    }

    private readonly double _capacity;
    private readonly double _refillRatePerSec;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, BucketState> _buckets = new();

    public TokenBucketRateLimiter(
        int capacity,
        double refillRatePerSec,
        TimeProvider? timeProvider = null)
    {
        if (capacity <= 0 || refillRatePerSec <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity и refillRate трябва да са > 0.");

        _capacity = capacity;
        _refillRatePerSec = refillRatePerSec;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool AllowRequest(string clientKey, double tokensCost = 1.0)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        var bucket = _buckets.GetOrAdd(clientKey, _ => new BucketState(_capacity, now));

        lock (bucket.SyncLock)
        {
            double elapsedSeconds = Math.Max(0.0, (now - bucket.LastRefill).TotalSeconds);
            bucket.Tokens = Math.Min(_capacity, bucket.Tokens + elapsedSeconds * _refillRatePerSec);
            bucket.LastRefill = now;

            if (bucket.Tokens >= tokensCost)
            {
                bucket.Tokens -= tokensCost;
                return true;
            }

            return false;
        }
    }
}
```

---

## 2. API Gateway Router & Auth Header Propagation

Маршрутизира входящите заявки по най-дългия съвпадащ префикс, валидира `Bearer` токена, премахва външни `X-User-*` хедъри (защита срещу Header Spoofing) и инжектира проверен вътрешен контекст:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DevLibrary.Gateway;

public sealed record GatewayRequest(
    string Method,
    string Path,
    IReadOnlyDictionary<string, string> Headers);

public sealed record RoutedUpstreamRequest(
    string UpstreamService,
    string TargetPath,
    IReadOnlyDictionary<string, string> Headers);

public sealed class UnauthorizedGatewayException(string message) : Exception(message);
public sealed class RouteNotFoundException(string message) : Exception(message);

public sealed class ApiGatewayRouter
{
    private readonly List<KeyValuePair<string, string>> _orderedRoutes;
    private readonly Func<string, (string UserId, IReadOnlyList<string> Roles)> _tokenVerifier;

    public ApiGatewayRouter(
        IDictionary<string, string> routes,
        Func<string, (string UserId, IReadOnlyList<string> Roles)> tokenVerifier)
    {
        _orderedRoutes = routes
            .OrderByDescending(kv => kv.Key.Length)
            .ToList();
        _tokenVerifier = tokenVerifier;
    }

    public RoutedUpstreamRequest Route(GatewayRequest request)
    {
        if (!request.Headers.TryGetValue("Authorization", out var authHeader) ||
            !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedGatewayException("Липсва валиден Bearer токен.");
        }

        string rawToken = authHeader["Bearer ".Length..].Trim();
        var (userId, roles) = _tokenVerifier(rawToken);

        foreach (var (prefix, upstreamUrl) in _orderedRoutes)
        {
            if (request.Path.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                request.Path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase))
            {
                string strippedPath = request.Path[prefix.Length..];
                if (string.IsNullOrEmpty(strippedPath))
                {
                    strippedPath = "/";
                }

                // Изчистваме недоверени външни X-User-* хедъри и оригиналния Authorization
                var cleanHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var (key, value) in request.Headers)
                {
                    if (!key.StartsWith("X-User-", StringComparison.OrdinalIgnoreCase) &&
                        !key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                    {
                        cleanHeaders[key] = value;
                    }
                }

                cleanHeaders["X-User-Id"] = userId;
                cleanHeaders["X-User-Roles"] = string.Join(",", roles);

                return new RoutedUpstreamRequest(upstreamUrl, strippedPath, cleanHeaders);
            }
        }

        throw new RouteNotFoundException($"Няма конфигуриран маршрут за {request.Path}");
    }

    public static string SignDemoToken(string userId, IEnumerable<string> roles, byte[] secret)
    {
        string payload = $"{userId}:{string.Join(",", roles)}";
        byte[] hash = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(payload));
        return $"{payload}.{Convert.ToHexString(hash).ToLowerInvariant()}";
    }

    public static (string UserId, IReadOnlyList<string> Roles) VerifyDemoToken(string token, byte[] secret)
    {
        int dotIndex = token.LastIndexOf('.');
        if (dotIndex <= 0)
            throw new UnauthorizedGatewayException("Невалиден формат на токена.");

        string payload = token[..dotIndex];
        string providedSig = token[(dotIndex + 1)..];

        byte[] expectedHash = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(payload));
        string expectedSig = Convert.ToHexString(expectedHash).ToLowerInvariant();

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(providedSig),
                Encoding.UTF8.GetBytes(expectedSig)))
        {
            throw new UnauthorizedGatewayException("Невалиден криптографски подпис.");
        }

        string[] parts = payload.Split(':', 2);
        string[] roles = parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries);
        return (parts[0], roles);
    }
}
```

---

## 3. Backend for Frontend (BFF) — Паралелен Агрегатор

Използва `Task.WhenAll`, за да извика паралелно три вътрешни микроуслуги и да върне компактен DTO модел за мобилно приложение:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.Gateway;

public sealed record UserProfileDto(string Id, string DisplayName);
public sealed record OrderSummaryDto(string OrderId, string Status);
public sealed record LoyaltyDto(int Points);

public sealed record MobileDashboardView(
    string UserName,
    int ActiveOrdersCount,
    int LoyaltyPoints);

public sealed class MobileBffAggregator(
    Func<string, CancellationToken, Task<UserProfileDto>> fetchProfile,
    Func<string, CancellationToken, Task<IReadOnlyList<OrderSummaryDto>>> fetchOrders,
    Func<string, CancellationToken, Task<LoyaltyDto>> fetchLoyalty)
{
    public async Task<MobileDashboardView> GetDashboardAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var profileTask = fetchProfile(userId, cancellationToken);
        var ordersTask = fetchOrders(userId, cancellationToken);
        var loyaltyTask = fetchLoyalty(userId, cancellationToken);

        await Task.WhenAll(profileTask, ordersTask, loyaltyTask).ConfigureAwait(false);

        var profile = await profileTask;
        var orders = await ordersTask;
        var loyalty = await loyaltyTask;

        int activeCount = orders.Count(o => !o.Status.Equals("DELIVERED", StringComparison.OrdinalIgnoreCase));

        return new MobileDashboardView(
            UserName: profile.DisplayName,
            ActiveOrdersCount: activeCount,
            LoyaltyPoints: loyalty.Points);
    }
}
```

---

## 4. Продукционни Инструменти & Service Mesh в .NET 8+

* **YARP (Yet Another Reverse Proxy):** Официалният високопроизводителен Reverse Proxy / API Gateway на Microsoft за .NET (използван вътрешно в Azure). Конфигурира се декларативно чрез `appsettings.json` или динамично в C# код с `IProxyConfigProvider`.
* **`System.Threading.RateLimiting`:** Вграден в .NET 7/8+ namespace с готови `TokenBucketRateLimiter`, `SlidingWindowRateLimiter` и `ConcurrencyLimiter`, интегрирани директно в ASP.NET Core Middleware (`app.UseRateLimiter()`).
* **Service Mesh (Istio / Linkerd) с .NET:**
  * При работа зад Envoy Sidecar **избягвайте дублирането на Retry политики** едновременно в `Microsoft.Extensions.Http.Resilience` и в Istio `VirtualService` (за да не предизвикате *Retry Amplification*).
  * **OpenTelemetry & W3C TraceContext:** .NET `HttpClient` автоматично инжектира `traceparent` и `tracestate` хедъри при всяко изходящо извикване, което позволява на Service Mesh и Jaeger/Tempo да проследяват заявката през всички микроуслуги без допълнителен код.

---

## 5. Unit Тестове (`xUnit` + `FakeTimeProvider`)

```csharp
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DevLibrary.Gateway.Tests;

public sealed class GatewayAndBffTests
{
    [Fact]
    public void TokenBucket_AllowsBurst_AndRefillsOverTime()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
        var limiter = new TokenBucketRateLimiter(capacity: 3, refillRatePerSec: 1.0, timeProvider: fakeTime);

        Assert.True(limiter.AllowRequest("client-1"));
        Assert.True(limiter.AllowRequest("client-1"));
        Assert.True(limiter.AllowRequest("client-1"));
        Assert.False(limiter.AllowRequest("client-1"));

        fakeTime.Advance(TimeSpan.FromSeconds(2));
        Assert.True(limiter.AllowRequest("client-1"));
        Assert.True(limiter.AllowRequest("client-1"));
        Assert.False(limiter.AllowRequest("client-1"));
    }

    [Fact]
    public void ApiGatewayRouter_StripsSpoofedHeaders_AndRoutesUpstream()
    {
        byte[] secret = Encoding.UTF8.GetBytes("super-secret-signing-key");
        string token = ApiGatewayRouter.SignDemoToken("usr-42", ["CUSTOMER", "VIP"], secret);

        var router = new ApiGatewayRouter(
            routes: new Dictionary<string, string> { ["/api/orders"] = "http://orders-service:8080" },
            tokenVerifier: t => ApiGatewayRouter.VerifyDemoToken(t, secret));

        var incoming = new GatewayRequest(
            Method: "GET",
            Path: "/api/orders/123",
            Headers: new Dictionary<string, string>
            {
                ["Authorization"] = \$"Bearer {token}",
                ["X-User-Id"] = "attacker-admin-spoof",
                ["Accept"] = "application/json"
            });

        var routed = router.Route(incoming);

        Assert.Equal("http://orders-service:8080", routed.UpstreamService);
        Assert.Equal("/123", routed.TargetPath);
        Assert.Equal("usr-42", routed.Headers["X-User-Id"]);
        Assert.Equal("CUSTOMER,VIP", routed.Headers["X-User-Roles"]);
        Assert.False(routed.Headers.ContainsKey("Authorization"));
    }

    [Fact]
    public async Task MobileBffAggregator_AggregatesMicroservicesConcurrently()
    {
        var bff = new MobileBffAggregator(
            fetchProfile: (uid, _) => Task.FromResult(new UserProfileDto(uid, "Elena")),
            fetchOrders: (_, _) => Task.FromResult<IReadOnlyList<OrderSummaryDto>>(
                [new("O1", "SHIPPED"), new("O2", "DELIVERED")]),
            fetchLoyalty: (_, _) => Task.FromResult(new LoyaltyDto(450)));

        var dashboard = await bff.GetDashboardAsync("usr-42");

        Assert.Equal("Elena", dashboard.UserName);
        Assert.Equal(1, dashboard.ActiveOrdersCount);
        Assert.Equal(450, dashboard.LoyaltyPoints);
    }
}
```

(Забележка: В Секция 2 на 06-02 също провери дали типовете в подписите на SignDemoToken и VerifyDemoToken са изписани като byte[] secret, byte[] hash, string[] parts и string[] roles.)

---

[⬅️ Предишна](06-01-API-Gateway-And-Service-Mesh-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-API-Gateway-And-Service-Mesh-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
