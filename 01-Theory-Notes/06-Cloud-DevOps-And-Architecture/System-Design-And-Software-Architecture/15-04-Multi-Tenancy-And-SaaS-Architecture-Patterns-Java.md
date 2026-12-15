[⬅️ Предишна](15-03-Multi-Tenancy-And-SaaS-Architecture-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 15-04. Multi-Tenancy & SaaS Architecture Patterns — Java

**Резюме:** Продукционна имплементация на ключовите шаблони за **Multi-Tenant SaaS архитектура** в **Java 21+**. Покрива **Tenant Context Propagation (`ThreadLocal<T>` + `AutoCloseable`)** и сигурен **JWT Claim Tenant Resolver**, **Tenant-Isolated Repository & Cache Key Prefixing** (предотвратяващ Cross-Tenant Data Leaks), **Hybrid Storage Router (`Pool` vs `Silo`)**, **Tenant-Aware Token Bucket Rate Limiter** (защита срещу *Noisy Neighbor*), **Tiered Entitlements & Quota Engine**, продукционни JVM инструменти (**Hibernate Multi-Tenancy / `@TenantId`**, **Spring Security JWT Resource Server**, **Bucket4j + Redis**, **PostgreSQL RLS**) и изолирани **JUnit 5** тестове.

---

## 1. Tenant Context Propagation (`ThreadLocal` + `AutoCloseable`) & JWT Resolver

Използва `ThreadLocal<TenantContext>` в комбинация с `try-with-resources`, за да гарантира Fail-Closed достъп и безопасно почистване на контекста след края на заявката (напълно съвместимо и с Java 21 Virtual Threads):

```java
package com.devlibrary.architecture.multitenancy;

import java.util.Collection;
import java.util.Collections;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Objects;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;

public enum TenantTier {
    FREE,
    PRO,
    ENTERPRISE
}

enum IsolationMode {
    POOL,
    SILO
}

final class TenantSecurityException extends RuntimeException {
    public TenantSecurityException(String message) {
        super(message);
    }
}

record TenantContext(
        String tenantId,
        TenantTier tier,
        String userId,
        Set<String> roles
) {
    public TenantContext {
        if (tenantId == null || tenantId.isBlank()) {
            throw new TenantSecurityException("tenantId не може да е празен.");
        }
        if (userId == null || userId.isBlank()) {
            throw new TenantSecurityException("userId не може да е празен.");
        }
        Objects.requireNonNull(tier, "tier не може да е null.");
        tenantId = tenantId.trim();
        userId = userId.trim();
        roles = roles == null ? Set.of() : Set.copyOf(roles);
    }
}

final class TenantContextHolder {
    private static final ThreadLocal<TenantContext> CURRENT = new ThreadLocal<>();

    private TenantContextHolder() {}

    public static TenantContext getCurrentTenant() {
        TenantContext ctx = CURRENT.get();
        if (ctx == null) {
            throw new TenantSecurityException("Липсва активен TenantContext. Достъпът е отказан (Fail-Closed).");
        }
        return ctx;
    }

    public static AutoCloseable useTenantContext(TenantContext context) {
        Objects.requireNonNull(context, "context не може да е null.");
        TenantContext previous = CURRENT.get();
        CURRENT.set(context);
        return () -> {
            if (previous == null) {
                CURRENT.remove();
            } else {
                CURRENT.set(previous);
            }
        };
    }

    public static TenantContext resolveFromVerifiedClaims(Map<String, Object> claims) {
        if (claims == null) {
            throw new TenantSecurityException("Липсват JWT claims.");
        }

        Object rawTid = claims.containsKey("tid") ? claims.get("tid") : claims.get("tenant_id");
        if (!(rawTid instanceof String tid) || tid.isBlank()) {
            throw new TenantSecurityException("Токенът не съдържа валиден 'tid' (tenant_id) claim.");
        }

        Object rawSub = claims.get("sub");
        if (!(rawSub instanceof String sub) || sub.isBlank()) {
            throw new TenantSecurityException("Токенът не съдържа валиден 'sub' (user_id) claim.");
        }

        String rawTier = claims.get("tier") instanceof String t && !t.isBlank()
                ? t.trim().toUpperCase(Locale.ROOT)
                : TenantTier.FREE.name();

        TenantTier tier;
        try {
            tier = TenantTier.valueOf(rawTier);
        } catch (IllegalArgumentException ex) {
            throw new TenantSecurityException("Непознат абонаментен план: '" + rawTier + "'.");
        }

        Set<String> roles = new HashSet<>();
        if (claims.get("roles") instanceof Collection<?> rawRoles) {
            for (Object role : rawRoles) {
                if (role != null) {
                    roles.add(role.toString());
                }
            }
        }

        return new TenantContext(tid, tier, sub, roles);
    }
}
```

---

## 2. Hybrid Storage Router (`Pool` vs `Silo`) & Tenant-Isolated Repository

Рутира клиентите към споделен Pool клъстер или изолиран Silo сървър и гарантира строга изолация на данните и кеш ключовете:

```java
record TenantStorageConfig(
        String tenantId,
        IsolationMode mode,
        String jdbcUrl,
        String schemaName
) {}

final class HybridStorageRouter {
    private final String poolJdbcUrl;
    private final Map<String, TenantStorageConfig> siloOverrides = new ConcurrentHashMap<>();

    public HybridStorageRouter(String poolJdbcUrl) {
        this.poolJdbcUrl = Objects.requireNonNull(poolJdbcUrl);
    }

    public void registerSiloTenant(String tenantId, String siloJdbcUrl, String schemaName) {
        siloOverrides.put(
                tenantId,
                new TenantStorageConfig(tenantId, IsolationMode.SILO, siloJdbcUrl, schemaName)
        );
    }

    public TenantStorageConfig resolveStorage() {
        TenantContext ctx = TenantContextHolder.getCurrentTenant();
        return siloOverrides.getOrDefault(
                ctx.tenantId(),
                new TenantStorageConfig(ctx.tenantId(), IsolationMode.POOL, poolJdbcUrl, "public")
        );
    }
}

record TenantEntity(String id, String tenantId, Map<String, Object> data) {
    public TenantEntity {
        data = Collections.unmodifiableMap(new LinkedHashMap<>(data));
    }
}

final class TenantScopedRepository {
    private record CompositeKey(String tenantId, String entityId) {}

    private final Map<CompositeKey, TenantEntity> records = new ConcurrentHashMap<>();
    private final Map<String, TenantEntity> cache = new ConcurrentHashMap<>();

    private static String buildCacheKey(String tenantId, String entityId) {
        return "tenant:" + tenantId + ":entity:" + entityId;
    }

    public TenantEntity save(String entityId, Map<String, Object> payload) {
        TenantContext ctx = TenantContextHolder.getCurrentTenant();
        TenantEntity entity = new TenantEntity(entityId, ctx.tenantId(), payload);

        records.put(new CompositeKey(ctx.tenantId(), entityId), entity);
        cache.put(buildCacheKey(ctx.tenantId(), entityId), entity);
        return entity;
    }

    public TenantEntity findById(String entityId) {
        TenantContext ctx = TenantContextHolder.getCurrentTenant();
        String cacheKey = buildCacheKey(ctx.tenantId(), entityId);

        TenantEntity cached = cache.get(cacheKey);
        if (cached != null) {
            return cached;
        }

        TenantEntity stored = records.get(new CompositeKey(ctx.tenantId(), entityId));
        if (stored != null) {
            cache.put(cacheKey, stored);
        }
        return stored;
    }

    public List<TenantEntity> findAll() {
        TenantContext ctx = TenantContextHolder.getCurrentTenant();
        return records.entrySet().stream()
                .filter(e -> e.getKey().tenantId().equals(ctx.tenantId()))
                .map(Map.Entry::getValue)
                .toList();
    }
}
```
## 3. Noisy Neighbor Protection: Tenant-Aware Token Bucket & Entitlements

Потокобезопасен **Token Bucket Rate Limiter** на ниво тенант и **Entitlements Engine** за проверка на функции и квоти според абонаментния план:

```java
record TierPolicy(
        double requestsPerSecond,
        int burstCapacity,
        int maxSeats,
        Set<String> allowedFeatures
) {}

final class DefaultTierPolicies {
    private DefaultTierPolicies() {}

    public static final Map<TenantTier, TierPolicy> ALL = Map.of(
            TenantTier.FREE, new TierPolicy(
                    2.0, 5, 3, Set.of("basic_reports")
            ),
            TenantTier.PRO, new TierPolicy(
                    20.0, 50, 25, Set.of("basic_reports", "api_access", "webhooks")
            ),
            TenantTier.ENTERPRISE, new TierPolicy(
                    200.0, 500, 10_000, Set.of("basic_reports", "api_access", "webhooks", "sso_saml", "dedicated_silo")
            )
    );
}

final class TenantTokenBucketLimiter {
    private record BucketState(double tokens, double lastRefillSeconds) {}

    private final Map<TenantTier, TierPolicy> policies;
    private final Map<String, BucketState> buckets = new ConcurrentHashMap<>();

    public TenantTokenBucketLimiter() {
        this(DefaultTierPolicies.ALL);
    }

    public TenantTokenBucketLimiter(Map<TenantTier, TierPolicy> policies) {
        this.policies = policies;
    }

    public synchronized boolean allowRequest(double nowSeconds, double cost) {
        TenantContext ctx = TenantContextHolder.getCurrentTenant();
        TierPolicy policy = policies.get(ctx.tier());

        BucketState state = buckets.getOrDefault(
                ctx.tenantId(),
                new BucketState(policy.burstCapacity(), nowSeconds)
        );

        double elapsed = Math.max(0.0, nowSeconds - state.lastRefillSeconds());
        double refilled = Math.min(policy.burstCapacity(), state.tokens() + elapsed * policy.requestsPerSecond());

        if (refilled < cost) {
            buckets.put(ctx.tenantId(), new BucketState(refilled, nowSeconds));
            return false;
        }

        buckets.put(ctx.tenantId(), new BucketState(refilled - cost, nowSeconds));
        return true;
    }
}

final class EntitlementsEngine {
    private final Map<TenantTier, TierPolicy> policies;

    public EntitlementsEngine() {
        this(DefaultTierPolicies.ALL);
    }

    public EntitlementsEngine(Map<TenantTier, TierPolicy> policies) {
        this.policies = policies;
    }

    public boolean hasFeature(String featureName) {
        TenantContext ctx = TenantContextHolder.getCurrentTenant();
        return policies.get(ctx.tier()).allowedFeatures().contains(featureName);
    }

    public boolean checkSeatQuota(int currentActiveSeats, int requestedAdditional) {
        TenantContext ctx = TenantContextHolder.getCurrentTenant();
        return (currentActiveSeats + requestedAdditional) <= policies.get(ctx.tier()).maxSeats();
    }
}
```

---

## 4. Продукционни Инструменти в Java / JVM Екосистемата

* **Hibernate 6+ `@TenantId` & `CurrentTenantIdentifierResolver`:** Вградена поддръжка за Pool multi-tenancy (автоматичен `WHERE tenant_id = ?` филтър при всяко JPQL/Criteria запитване), както и `MultiTenantConnectionProvider` за Schema/Database Silo рутиране.
* **Spring Security OAuth2 Resource Server (`JwtAuthenticationConverter`):** Криптографски верифицира JWT токена от IdP (Keycloak, Auth0, Okta, Entra ID) и зарежда `TenantContext` преди изпълнение на контролерите.
* **Bucket4j + Redis (`ProxyManager`):** Разпределена имплементация на алгоритъма Token Bucket за клъстерни Spring Boot приложения с отделни лимити по `tenantId` и абонаментен план.
* **PostgreSQL RLS с `DelegatingDataSource`:** При взимане на JDBC конекция от HikariCP се изпълнява `SET LOCAL app.current_tenant = '...'`, осигурявайки защита на ниво база данни.

---

## 5. Unit Тестове (JUnit 5)

```java
package com.devlibrary.architecture.multitenancy;

import org.junit.jupiter.api.Test;

import java.util.List;
import java.util.Map;
import java.util.Set;

import static org.junit.jupiter.api.Assertions.*;

class MultiTenancyPatternsTest {

    @Test
    void repository_ThrowsTenantSecurityException_WhenContextIsMissing() {
        TenantScopedRepository repo = new TenantScopedRepository();

        assertThrows(TenantSecurityException.class, () ->
                repo.save("inv-100", Map.of("amount", 120)));
    }

    @Test
    void repository_EnforcesStrictCrossTenantIsolation() throws Exception {
        TenantScopedRepository repo = new TenantScopedRepository();
        TenantContext tenantA = TenantContextHolder.resolveFromVerifiedClaims(
                Map.of("tid", "tenant-alpha", "sub", "u-1", "tier", "pro", "roles", List.of("admin")));
        TenantContext tenantB = TenantContextHolder.resolveFromVerifiedClaims(
                Map.of("tid", "tenant-beta", "sub", "u-2", "tier", "free"));

        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(tenantA)) {
            repo.save("order-42", Map.of("total", 250.0));
            TenantEntity found = repo.findById("order-42");
            assertNotNull(found);
            assertEquals("tenant-alpha", found.tenantId());
        }

        // Tenant B не може да прочете данните на Tenant A нито от хранилището, нито от кеша
        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(tenantB)) {
            assertNull(repo.findById("order-42"));
            assertTrue(repo.findAll().isEmpty());
        }
    }

    @Test
    void hybridStorageRouter_RoutesSiloAndPoolTenantsCorrectly() throws Exception {
        HybridStorageRouter router = new HybridStorageRouter("jdbc:postgresql://shared-pool:5432/saas_pool");
        router.registerSiloTenant("enterprise-corp", "jdbc:postgresql://dedicated-silo:5432/ent_db", "ent");

        TenantContext smb = new TenantContext("smb-shop", TenantTier.FREE, "u-10", Set.of());
        TenantContext ent = new TenantContext("enterprise-corp", TenantTier.ENTERPRISE, "u-99", Set.of());

        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(smb)) {
            TenantStorageConfig cfg = router.resolveStorage();
            assertEquals(IsolationMode.POOL, cfg.mode());
            assertTrue(cfg.jdbcUrl().contains("shared-pool"));
        }

        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(ent)) {
            TenantStorageConfig cfg = router.resolveStorage();
            assertEquals(IsolationMode.SILO, cfg.mode());
            assertTrue(cfg.jdbcUrl().contains("dedicated-silo"));
            assertEquals("ent", cfg.schemaName());
        }
    }

    @Test
    void tokenBucketLimiter_IsolatesNoisyNeighborFromOtherTenants() throws Exception {
        TenantTokenBucketLimiter limiter = new TenantTokenBucketLimiter();
        TenantContext noisyFree = new TenantContext("noisy-tenant", TenantTier.FREE, "u-1", Set.of());
        TenantContext quietPro = new TenantContext("quiet-tenant", TenantTier.PRO, "u-2", Set.of());

        // Free планът има burstCapacity = 5; 6-тата и 7-мата заявка в t = 100.0 се отхвърлят
        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(noisyFree)) {
            for (int i = 0; i < 5; i++) {
                assertTrue(limiter.allowRequest(100.0, 1.0));
            }
            assertFalse(limiter.allowRequest(100.0, 1.0));
            assertFalse(limiter.allowRequest(100.0, 1.0));
        }

        // Другият тенант остава напълно незасегнат в същия момент t = 100.0
        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(quietPro)) {
            assertTrue(limiter.allowRequest(100.0, 1.0));
        }
    }

    @Test
    void entitlementsEngine_EnforcesFeaturesAndSeatQuotasByTier() throws Exception {
        EntitlementsEngine engine = new EntitlementsEngine();
        TenantContext freeCtx = new TenantContext("t-free", TenantTier.FREE, "u-1", Set.of());
        TenantContext entCtx = new TenantContext("t-ent", TenantTier.ENTERPRISE, "u-2", Set.of());

        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(freeCtx)) {
            assertTrue(engine.hasFeature("basic_reports"));
            assertFalse(engine.hasFeature("sso_saml"));
            assertFalse(engine.checkSeatQuota(3, 1));
        }

        try (AutoCloseable ignored = TenantContextHolder.useTenantContext(entCtx)) {
            assertTrue(engine.hasFeature("sso_saml"));
            assertTrue(engine.checkSeatQuota(3, 1));
        }
    }
}
```

---

[⬅️ Предишна](15-03-Multi-Tenancy-And-SaaS-Architecture-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns



