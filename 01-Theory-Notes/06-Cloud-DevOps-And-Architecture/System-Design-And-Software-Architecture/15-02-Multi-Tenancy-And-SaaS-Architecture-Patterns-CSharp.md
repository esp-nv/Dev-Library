[⬅️ Предишна](15-01-Multi-Tenancy-And-SaaS-Architecture-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-03-Multi-Tenancy-And-SaaS-Architecture-Patterns-JavaScript.md)

---

# 🔷 15-02. Multi-Tenancy & SaaS Architecture Patterns — C# / .NET

**Резюме:** Продукционна имплементация на ключовите шаблони за **Multi-Tenant SaaS архитектура** в **C# / .NET 8+**. Покрива **Tenant Context Propagation (`AsyncLocal<T>`)** и сигурен **JWT Claim Tenant Resolver**, **Tenant-Isolated Repository & Cache Key Prefixing** (предотвратяващ Cross-Tenant Data Leaks), **Hybrid Storage Router (`Pool` vs `Silo`)**, **Tenant-Aware Token Bucket Rate Limiter** (защита срещу *Noisy Neighbor*), **Tiered Entitlements & Quota Engine**, продукционни .NET инструменти (**ASP.NET Core Middleware**, **EF Core Global Query Filters**, **Finbuckle.MultiTenant**, **`System.Threading.RateLimiting`**) и изолирани **xUnit** тестове.

---

## 1. Tenant Context Propagation (`AsyncLocal<T>`) & JWT Resolver

Използва `AsyncLocal<TenantContext?>` и `IDisposable` обхват, за да гарантира Fail-Closed достъп и безопасно възстановяване на контекста през `async/await` граници:

```csharp
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace DevLibrary.Architecture.MultiTenancy;

public enum TenantTier
{
    Free,
    Pro,
    Enterprise
}

public enum IsolationMode
{
    Pool,
    Silo
}

public sealed record TenantContext(
    string TenantId,
    TenantTier Tier,
    string UserId,
    IReadOnlySet<string> Roles)
{
    public TenantContext(string tenantId, TenantTier tier, string userId, IEnumerable<string>? roles = null)
        : this(
            string.IsNullOrWhiteSpace(tenantId)
                ? throw new ArgumentException("TenantId не може да е празен.", nameof(tenantId))
                : tenantId.Trim(),
            tier,
            string.IsNullOrWhiteSpace(userId)
                ? throw new ArgumentException("UserId не може да е празен.", nameof(userId))
                : userId.Trim(),
            new HashSet<string>(roles ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase))
    {
    }
}

public sealed class TenantSecurityException : UnauthorizedAccessException
{
    public TenantSecurityException(string message) : base(message) { }
}

public static class TenantContextAccessor
{
    private static readonly AsyncLocal<TenantContext?> Current = new();

    public static TenantContext GetCurrentTenant()
    {
        return Current.Value
            ?? throw new TenantSecurityException("Липсва активен TenantContext. Достъпът е отказан (Fail-Closed).");
    }

    public static IDisposable UseTenantContext(TenantContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var previous = Current.Value;
        Current.Value = context;
        return new Scope(() => Current.Value = previous);
    }

    public static TenantContext ResolveFromVerifiedClaims(IReadOnlyDictionary<string, object?> claims)
    {
        ArgumentNullException.ThrowIfNull(claims);

        var tenantId = (claims.TryGetValue("tid", out var tid) ? tid : null)
            ?? (claims.TryGetValue("tenant_id", out var altTid) ? altTid : null);

        if (tenantId is not string tidStr || string.IsNullOrWhiteSpace(tidStr))
            throw new TenantSecurityException("Токенът не съдържа валиден 'tid' (tenant_id) claim.");

        if (!claims.TryGetValue("sub", out var sub) || sub is not string subStr || string.IsNullOrWhiteSpace(subStr))
            throw new TenantSecurityException("Токенът не съдържа валиден 'sub' (user_id) claim.");

        var rawTier = claims.TryGetValue("tier", out var tierObj) && tierObj is string t && !string.IsNullOrWhiteSpace(t)
            ? t.Trim()
            : nameof(TenantTier.Free);

        if (!Enum.TryParse<TenantTier>(rawTier, ignoreCase: true, out var tier))
            throw new TenantSecurityException($"Непознат абонаментен план: '{rawTier}'.");

        var roles = claims.TryGetValue("roles", out var rolesObj) && rolesObj is IEnumerable<string> rList
            ? rList
            : Array.Empty<string>();

        return new TenantContext(tidStr, tier, subStr, roles);
    }

    private sealed class Scope : IDisposable
    {
        private readonly Action _onDispose;
        private bool _disposed;

        public Scope(Action onDispose) => _onDispose = onDispose;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _onDispose();
        }
    }
}
```

---

## 2. Hybrid Storage Router (`Pool` vs `Silo`) & Tenant-Isolated Repository

Рутира клиентите към споделен Pool сървър или изолиран Silo сървър и гарантира строга изолация на данните и кеш ключовете:

```csharp
public sealed record TenantStorageConfig(
    string TenantId,
    IsolationMode Mode,
    string ConnectionString,
    string SchemaName = "dbo");

public sealed class HybridStorageRouter
{
    private readonly string _poolConnectionString;
    private readonly ConcurrentDictionary<string, TenantStorageConfig> _siloOverrides = new();

    public HybridStorageRouter(string poolConnectionString)
    {
        _poolConnectionString = poolConnectionString;
    }

    public void RegisterSiloTenant(string tenantId, string siloConnectionString, string schemaName = "dbo")
    {
        _siloOverrides[tenantId] = new TenantStorageConfig(
            tenantId,
            IsolationMode.Silo,
            siloConnectionString,
            schemaName);
    }

    public TenantStorageConfig ResolveStorage()
    {
        var ctx = TenantContextAccessor.GetCurrentTenant();
        return _siloOverrides.TryGetValue(ctx.TenantId, out var siloConfig)
            ? siloConfig
            : new TenantStorageConfig(ctx.TenantId, IsolationMode.Pool, _poolConnectionString, "dbo");
    }
}

public sealed record TenantDocument(string Id, string TenantId, IReadOnlyDictionary<string, object?> Data);

public sealed class TenantScopedRepository
{
    private readonly ConcurrentDictionary<(string TenantId, string EntityId), TenantDocument> _records = new();
    private readonly ConcurrentDictionary<string, TenantDocument> _cache = new();

    private static string BuildCacheKey(string tenantId, string entityId) =>
        $"tenant:{tenantId}:entity:{entityId}";

    public TenantDocument Save(string entityId, IReadOnlyDictionary<string, object?> payload)
    {
        var ctx = TenantContextAccessor.GetCurrentTenant();
        var doc = new TenantDocument(entityId, ctx.TenantId, new Dictionary<string, object?>(payload));

        _records[(ctx.TenantId, entityId)] = doc;
        _cache[BuildCacheKey(ctx.TenantId, entityId)] = doc;
        return doc;
    }

    public TenantDocument? GetById(string entityId)
    {
        var ctx = TenantContextAccessor.GetCurrentTenant();
        var cacheKey = BuildCacheKey(ctx.TenantId, entityId);

        if (_cache.TryGetValue(cacheKey, out var cached))
            return cached;

        if (_records.TryGetValue((ctx.TenantId, entityId), out var stored))
        {
            _cache[cacheKey] = stored;
            return stored;
        }

        return null;
    }

    public IReadOnlyList<TenantDocument> ListAll()
    {
        var ctx = TenantContextAccessor.GetCurrentTenant();
        return _records
            .Where(kv => kv.Key.TenantId == ctx.TenantId)
            .Select(kv => kv.Value)
            .ToList();
    }
}
```

---

## 3. Noisy Neighbor Protection: Tenant-Aware Token Bucket & Entitlements

Потокобезопасен **Token Bucket Rate Limiter** на ниво тенант и **Entitlements Engine** за контрол на функциите и квотите според плана:

```csharp
public sealed record TierPolicy(
    double RequestsPerSecond,
    int BurstCapacity,
    int MaxSeats,
    IReadOnlySet<string> AllowedFeatures);

public static class DefaultTierPolicies
{
    public static readonly IReadOnlyDictionary<TenantTier, TierPolicy> All =
        new Dictionary<TenantTier, TierPolicy>
        {
            [TenantTier.Free] = new(
                RequestsPerSecond: 2.0,
                BurstCapacity: 5,
                MaxSeats: 3,
                AllowedFeatures: new HashSet<string> { "basic_reports" }),
            [TenantTier.Pro] = new(
                RequestsPerSecond: 20.0,
                BurstCapacity: 50,
                MaxSeats: 25,
                AllowedFeatures: new HashSet<string> { "basic_reports", "api_access", "webhooks" }),
            [TenantTier.Enterprise] = new(
                RequestsPerSecond: 200.0,
                BurstCapacity: 500,
                MaxSeats: 10_000,
                AllowedFeatures: new HashSet<string> { "basic_reports", "api_access", "webhooks", "sso_saml", "dedicated_silo" })
        };
}

public sealed class TenantTokenBucketLimiter
{
    private readonly IReadOnlyDictionary<TenantTier, TierPolicy> _policies;
    private readonly Dictionary<string, (double Tokens, double LastRefillSeconds)> _buckets = new();
    private readonly object _sync = new();

    public TenantTokenBucketLimiter(IReadOnlyDictionary<TenantTier, TierPolicy>? policies = null)
    {
        _policies = policies ?? DefaultTierPolicies.All;
    }

    public bool AllowRequest(double nowSeconds, double cost = 1.0)
    {
        var ctx = TenantContextAccessor.GetCurrentTenant();
        var policy = _policies[ctx.Tier];

        lock (_sync)
        {
            if (!_buckets.TryGetValue(ctx.TenantId, out var state))
                state = (policy.BurstCapacity, nowSeconds);

            var elapsed = Math.Max(0.0, nowSeconds - state.LastRefillSeconds);
            var refilled = Math.Min(policy.BurstCapacity, state.Tokens + elapsed * policy.RequestsPerSecond);

            if (refilled < cost)
            {
                _buckets[ctx.TenantId] = (refilled, nowSeconds);
                return false;
            }

            _buckets[ctx.TenantId] = (refilled - cost, nowSeconds);
            return true;
        }
    }
}

public sealed class EntitlementsEngine
{
    private readonly IReadOnlyDictionary<TenantTier, TierPolicy> _policies;

    public EntitlementsEngine(IReadOnlyDictionary<TenantTier, TierPolicy>? policies = null)
    {
        _policies = policies ?? DefaultTierPolicies.All;
    }

    public bool HasFeature(string featureName)
    {
        var ctx = TenantContextAccessor.GetCurrentTenant();
        return _policies[ctx.Tier].AllowedFeatures.Contains(featureName);
    }

    public bool CheckSeatQuota(int currentActiveSeats, int requestedAdditional = 1)
    {
        var ctx = TenantContextAccessor.GetCurrentTenant();
        return (currentActiveSeats + requestedAdditional) <= _policies[ctx.Tier].MaxSeats;
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **Entity Framework Core Global Query Filters (`HasQueryFilter`):** Позволява автоматично добавяне на `e => e.TenantId == _tenantProvider.TenantId` към всички LINQ заявки за даден `DbContext`, както и `SaveChangesInterceptor` за автоматично попълване и защита на `TenantId`.
* **Finbuckle.MultiTenant:** Водещата open-source библиотека за .NET, предлагаща готови стратегии за извличане на тенант (Host/Subdomain, JWT Claim, Route, Header) и интеграция с ASP.NET Core Identity и EF Core.
* **`System.Threading.RateLimiting` (`PartitionedRateLimiter`):** Вграденият в .NET 7/8+ rate limiter, който позволява партициониране на лимитите директно по `TenantId` с поддръжка на Token Bucket, Sliding Window и Concurrency Limiter.

---

## 5. Unit Тестове (xUnit)

```csharp
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace DevLibrary.Architecture.MultiTenancy.Tests;

public sealed class MultiTenancyPatternsTests
{
    [Fact]
    public void Repository_ThrowsTenantSecurityException_WhenContextIsMissing()
    {
        var repo = new TenantScopedRepository();

        Assert.Throws<TenantSecurityException>(() =>
            repo.Save("inv-100", new Dictionary<string, object?> { ["amount"] = 120m }));
    }

    [Fact]
    public async Task Repository_EnforcesStrictCrossTenantIsolation_AcrossAsyncCalls()
    {
        var repo = new TenantScopedRepository();
        var tenantA = TenantContextAccessor.ResolveFromVerifiedClaims(
            new Dictionary<string, object?> { ["tid"] = "tenant-alpha", ["sub"] = "u-1", ["tier"] = "pro" });
        var tenantB = TenantContextAccessor.ResolveFromVerifiedClaims(
            new Dictionary<string, object?> { ["tid"] = "tenant-beta", ["sub"] = "u-2", ["tier"] = "free" });

        using (TenantContextAccessor.UseTenantContext(tenantA))
        {
            await Task.Delay(5);
            repo.Save("order-42", new Dictionary<string, object?> { ["total"] = 250.0 });
            var found = repo.GetById("order-42");
            Assert.NotNull(found);
            Assert.Equal("tenant-alpha", found!.TenantId);
        }

        // Tenant B не може да прочете данните на Tenant A нито от хранилището, нито от кеша
        using (TenantContextAccessor.UseTenantContext(tenantB))
        {
            await Task.Delay(5);
            Assert.Null(repo.GetById("order-42"));
            Assert.Empty(repo.ListAll());
        }
    }

    [Fact]
    public void HybridStorageRouter_RoutesSiloAndPoolTenantsCorrectly()
    {
        var router = new HybridStorageRouter("Server=shared-pool;Database=SaasPool;");
        router.RegisterSiloTenant("enterprise-corp", "Server=dedicated-silo;Database=EntDb;", "ent");

        var smb = new TenantContext("smb-shop", TenantTier.Free, "u-10");
        var ent = new TenantContext("enterprise-corp", TenantTier.Enterprise, "u-99");

        using (TenantContextAccessor.UseTenantContext(smb))
        {
            var cfg = router.ResolveStorage();
            Assert.Equal(IsolationMode.Pool, cfg.Mode);
            Assert.Contains("shared-pool", cfg.ConnectionString);
        }

        using (TenantContextAccessor.UseTenantContext(ent))
        {
            var cfg = router.ResolveStorage();
            Assert.Equal(IsolationMode.Silo, cfg.Mode);
            Assert.Contains("dedicated-silo", cfg.ConnectionString);
            Assert.Equal("ent", cfg.SchemaName);
        }
    }

    [Fact]
    public void TokenBucketLimiter_IsolatesNoisyNeighborFromOtherTenants()
    {
        var limiter = new TenantTokenBucketLimiter();
        var noisyFree = new TenantContext("noisy-tenant", TenantTier.Free, "u-1");
        var quietPro = new TenantContext("quiet-tenant", TenantTier.Pro, "u-2");

        // Free планът има BurstCapacity = 5; 6-тата и 7-мата заявка в t = 100.0 се отхвърлят
        using (TenantContextAccessor.UseTenantContext(noisyFree))
        {
            for (var i = 0; i < 5; i++)
                Assert.True(limiter.AllowRequest(nowSeconds: 100.0));

            Assert.False(limiter.AllowRequest(nowSeconds: 100.0));
            Assert.False(limiter.AllowRequest(nowSeconds: 100.0));
        }

        // Другият тенант остава напълно незасегнат в същия момент t = 100.0
        using (TenantContextAccessor.UseTenantContext(quietPro))
        {
            Assert.True(limiter.AllowRequest(nowSeconds: 100.0));
        }
    }

    [Fact]
    public void EntitlementsEngine_EnforcesFeaturesAndSeatQuotasByTier()
    {
        var engine = new EntitlementsEngine();
        var freeCtx = new TenantContext("t-free", TenantTier.Free, "u-1");
        var entCtx = new TenantContext("t-ent", TenantTier.Enterprise, "u-2");

        using (TenantContextAccessor.UseTenantContext(freeCtx))
        {
            Assert.True(engine.HasFeature("basic_reports"));
            Assert.False(engine.HasFeature("sso_saml"));
            Assert.False(engine.CheckSeatQuota(currentActiveSeats: 3, requestedAdditional: 1));
        }

        using (TenantContextAccessor.UseTenantContext(entCtx))
        {
            Assert.True(engine.HasFeature("sso_saml"));
            Assert.True(engine.CheckSeatQuota(currentActiveSeats: 3, requestedAdditional: 1));
        }
    }
}
```

---

[⬅️ Предишна](15-01-Multi-Tenancy-And-SaaS-Architecture-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-03-Multi-Tenancy-And-SaaS-Architecture-Patterns-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

            var elapsed = Math.Max(0.0, nowSeconds - state.LastRefillSeconds);
