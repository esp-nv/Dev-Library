[⬅️ Предишна](15-02-Multi-Tenancy-And-SaaS-Architecture-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-04-Multi-Tenancy-And-SaaS-Architecture-Patterns-Java.md)

---

# 🟨 15-03. Multi-Tenancy & SaaS Architecture Patterns — JavaScript / Node.js

**Резюме:** Продукционна имплементация на ключовите шаблони за **Multi-Tenant SaaS архитектура** в **Node.js 20+ (ESM)**. Покрива **Tenant Context Propagation (`AsyncLocalStorage`)** и сигурен **JWT Claim Tenant Resolver**, **Tenant-Isolated Repository & Cache Key Prefixing** (предотвратяващ Cross-Tenant Data Leaks), **Hybrid Storage Router (`Pool` vs `Silo`)**, **Tenant-Aware Token Bucket Rate Limiter** (защита срещу *Noisy Neighbor*), **Tiered Entitlements & Quota Engine**, продукционни Node.js инструменти (**PostgreSQL Row-Level Security**, **Prisma Client Extensions**, **Fastify / Express Middleware**, **`rate-limiter-flexible`**) и изолирани **`node:test`** тестове.

---

## 1. Tenant Context Propagation (`AsyncLocalStorage`) & JWT Resolver

Използва вградения модул `node:async_hooks` (`AsyncLocalStorage`), за да изолира `TenantContext` между паралелни HTTP заявки в еднонишковия event loop на Node.js и да наложи Fail-Closed политика при липса на контекст:

```javascript
import { AsyncLocalStorage } from "node:async_hooks";

export const TenantTier = Object.freeze({
  FREE: "free",
  PRO: "pro",
  ENTERPRISE: "enterprise",
});

export const IsolationMode = Object.freeze({
  POOL: "pool",
  SILO: "silo",
});

export class TenantSecurityError extends Error {
  constructor(message) {
    super(message);
    this.name = "TenantSecurityError";
  }
}

export class TenantContext {
  constructor(tenantId, tier, userId, roles = []) {
    if (typeof tenantId !== "string" || !tenantId.trim()) {
      throw new TenantSecurityError("tenantId не може да е празен.");
    }
    if (typeof userId !== "string" || !userId.trim()) {
      throw new TenantSecurityError("userId не може да е празен.");
    }

    this.tenantId = tenantId.trim();
    this.tier = tier;
    this.userId = userId.trim();
    this.roles = Object.freeze(new Set(roles));
    Object.freeze(this);
  }
}

const tenantStorage = new AsyncLocalStorage();

export function getCurrentTenant() {
  const ctx = tenantStorage.getStore();
  if (!ctx) {
    throw new TenantSecurityError("Липсва активен TenantContext. Достъпът е отказан (Fail-Closed).");
  }
  return ctx;
}

export function runWithTenantContext(context, fn) {
  if (!(context instanceof TenantContext)) {
    throw new TenantSecurityError("Невалиден обект за TenantContext.");
  }
  return tenantStorage.run(context, fn);
}

export function resolveTenantFromVerifiedClaims(claims) {
  if (!claims || typeof claims !== "object") {
    throw new TenantSecurityError("Липсват JWT claims.");
  }

  const tenantId = claims.tid ?? claims.tenant_id;
  if (typeof tenantId !== "string" || !tenantId.trim()) {
    throw new TenantSecurityError("Токенът не съдържа валиден 'tid' (tenant_id) claim.");
  }

  const userId = claims.sub;
  if (typeof userId !== "string" || !userId.trim()) {
    throw new TenantSecurityError("Токенът не съдържа валиден 'sub' (user_id) claim.");
  }

  const rawTier = String(claims.tier ?? TenantTier.FREE).toLowerCase();
  const allowedTiers = Object.values(TenantTier);
  if (!allowedTiers.includes(rawTier)) {
    throw new TenantSecurityError(`Непознат абонаментен план: '${rawTier}'.`);
  }

  const roles = Array.isArray(claims.roles) ? claims.roles.map(String) : [];
  return new TenantContext(tenantId, rawTier, userId, roles);
}
```

---

## 2. Hybrid Storage Router (`Pool` vs `Silo`) & Tenant-Isolated Repository

Рутира клиентите към споделен Pool клъстер или изолиран Silo сървър и гарантира строга изолация на данните и кеш ключовете:

```javascript
export class HybridStorageRouter {
  constructor(poolDsn) {
    this._poolDsn = poolDsn;
    this._siloOverrides = new Map();
  }

  registerSiloTenant(tenantId, siloDsn, schemaName = "public") {
    this._siloOverrides.set(tenantId, Object.freeze({
      tenantId,
      mode: IsolationMode.SILO,
      connectionDsn: siloDsn,
      schemaName,
    }));
  }

  resolveStorage() {
    const ctx = getCurrentTenant();
    if (this._siloOverrides.has(ctx.tenantId)) {
      return this._siloOverrides.get(ctx.tenantId);
    }
    return Object.freeze({
      tenantId: ctx.tenantId,
      mode: IsolationMode.POOL,
      connectionDsn: this._poolDsn,
      schemaName: "public",
    });
  }
}

export class TenantScopedRepository {
  constructor() {
    this._records = new Map();
    this._cache = new Map();
  }

  static _compositeKey(tenantId, entityId) {
    return `${tenantId}::${entityId}`;
  }

  static _cacheKey(tenantId, entityId) {
    return `tenant:${tenantId}:entity:${entityId}`;
  }

  save(entityId, payload) {
    const ctx = getCurrentTenant();
    const doc = {
      ...payload,
      id: entityId,
      tenantId: ctx.tenantId,
    };

    this._records.set(TenantScopedRepository._compositeKey(ctx.tenantId, entityId), doc);
    this._cache.set(TenantScopedRepository._cacheKey(ctx.tenantId, entityId), doc);
    return { ...doc };
  }

  getById(entityId) {
    const ctx = getCurrentTenant();
    const ckey = TenantScopedRepository._cacheKey(ctx.tenantId, entityId);
    if (this._cache.has(ckey)) {
      return { ...this._cache.get(ckey) };
    }

    const stored = this._records.get(TenantScopedRepository._compositeKey(ctx.tenantId, entityId));
    if (!stored) {
      return null;
    }

    this._cache.set(ckey, stored);
    return { ...stored };
  }

  listAll() {
    const ctx = getCurrentTenant();
    const results = [];
    for (const doc of this._records.values()) {
      if (doc.tenantId === ctx.tenantId) {
        results.push({ ...doc });
      }
    }
    return results;
  }
}
```

---

## 3. Noisy Neighbor Protection: Tenant-Aware Token Bucket & Entitlements

Защитава Node.js услугата от претоварване от един клиент чрез **Token Bucket Rate Limiter** на ниво `tenantId` и управлява достъпа до функции и квоти чрез **Entitlements Engine**:

```javascript
export const DEFAULT_TIER_POLICIES = Object.freeze({
  [TenantTier.FREE]: Object.freeze({
    requestsPerSecond: 2,
    burstCapacity: 5,
    maxSeats: 3,
    allowedFeatures: new Set(["basic_reports"]),
  }),
  [TenantTier.PRO]: Object.freeze({
    requestsPerSecond: 20,
    burstCapacity: 50,
    maxSeats: 25,
    allowedFeatures: new Set(["basic_reports", "api_access", "webhooks"]),
  }),
  [TenantTier.ENTERPRISE]: Object.freeze({
    requestsPerSecond: 200,
    burstCapacity: 500,
    maxSeats: 10_000,
    allowedFeatures: new Set(["basic_reports", "api_access", "webhooks", "sso_saml", "dedicated_silo"]),
  }),
});

export class TenantTokenBucketLimiter {
  constructor(policies = DEFAULT_TIER_POLICIES) {
    this._policies = policies;
    this._buckets = new Map();
  }

  allowRequest(nowSeconds = performance.now() / 1000, cost = 1) {
    const ctx = getCurrentTenant();
    const policy = this._policies[ctx.tier];

    const state = this._buckets.get(ctx.tenantId) ?? {
      tokens: policy.burstCapacity,
      lastRefill: nowSeconds,
    };

    const elapsed = Math.max(0, nowSeconds - state.lastRefill);
    const refilled = Math.min(policy.burstCapacity, state.tokens + elapsed * policy.requestsPerSecond);

    if (refilled < cost) {
      this._buckets.set(ctx.tenantId, { tokens: refilled, lastRefill: nowSeconds });
      return false;
    }

    this._buckets.set(ctx.tenantId, { tokens: refilled - cost, lastRefill: nowSeconds });
    return true;
  }
}

export class EntitlementsEngine {
  constructor(policies = DEFAULT_TIER_POLICIES) {
    this._policies = policies;
  }

  hasFeature(featureName) {
    const ctx = getCurrentTenant();
    return this._policies[ctx.tier].allowedFeatures.has(featureName);
  }

  checkSeatQuota(currentActiveSeats, requestedAdditional = 1) {
    const ctx = getCurrentTenant();
    return currentActiveSeats + requestedAdditional <= this._policies[ctx.tier].maxSeats;
  }
}
```

---

## 4. Продукционни Инструменти в Node.js Екосистемата

* **Prisma Client Extensions (`$extends`):** Позволява прихващане на всички `findMany`, `findUnique`, `update` и `delete` операции и автоматично инжектиране на `where: { tenantId }` от `AsyncLocalStorage`, гарантирайки изолация на ORM ниво.
* **PostgreSQL Row-Level Security (RLS) с `pg` / Drizzle:** Всяка заявка изпълнява трансакционно `SELECT set_config('app.current_tenant', $1, true);`, така че дори сурови SQL заявки да са защитени от базата данни.
* **`rate-limiter-flexible` + Redis:** Разпределен Token Bucket / Sliding Window rate limiter с динамични точки (points) и лимити според абонаментния план на тенанта (`rl:tenant:${tenantId}`).
* **Fastify `onRequest` Hook:** Верифицира JWT токена чрез `jose`, създава `TenantContext` и стартира остатъка от заявката в `runWithTenantContext(...)`.

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from "node:test";
import assert from "node:assert/strict";

describe("Multi-Tenancy & SaaS Architecture Patterns", () => {
  it("отказва достъп (Fail-Closed), когато липсва активен TenantContext", () => {
    const repo = new TenantScopedRepository();
    assert.throws(() => {
      repo.save("inv-100", { amount: 120 });
    }, TenantSecurityError);
  });

  it("изолира стриктно данните и кеша между различни тенанти през async граници", async () => {
    const repo = new TenantScopedRepository();
    const tenantA = resolveTenantFromVerifiedClaims({ tid: "tenant-alpha", sub: "u-1", tier: "pro" });
    const tenantB = resolveTenantFromVerifiedClaims({ tid: "tenant-beta", sub: "u-2", tier: "free" });

    await runWithTenantContext(tenantA, async () => {
      await new Promise((r) => setTimeout(r, 5));
      repo.save("order-42", { total: 250 });
      const found = repo.getById("order-42");
      assert.ok(found);
      assert.equal(found.tenantId, "tenant-alpha");
    });

    // Tenant B не може да прочете данните на Tenant A нито от хранилището, нито от кеша
    await runWithTenantContext(tenantB, async () => {
      await new Promise((r) => setTimeout(r, 5));
      assert.equal(repo.getById("order-42"), null);
      assert.deepEqual(repo.listAll(), []);
    });
  });

  it("рутира правилно Silo и Pool тенанти чрез HybridStorageRouter", () => {
    const router = new HybridStorageRouter("postgres://shared-pool:5432/saas_pool");
    router.registerSiloTenant("enterprise-corp", "postgres://dedicated-silo:5432/ent_db", "ent");

    const smb = new TenantContext("smb-shop", TenantTier.FREE, "u-10");
    const ent = new TenantContext("enterprise-corp", TenantTier.ENTERPRISE, "u-99");

    runWithTenantContext(smb, () => {
      const cfg = router.resolveStorage();
      assert.equal(cfg.mode, IsolationMode.POOL);
      assert.ok(cfg.connectionDsn.includes("shared-pool"));
    });

    runWithTenantContext(ent, () => {
      const cfg = router.resolveStorage();
      assert.equal(cfg.mode, IsolationMode.SILO);
      assert.ok(cfg.connectionDsn.includes("dedicated-silo"));
      assert.equal(cfg.schemaName, "ent");
    });
  });

  it("изолира Noisy Neighbor тенант чрез Token Bucket Rate Limiter", () => {
    const limiter = new TenantTokenBucketLimiter();
    const noisyFree = new TenantContext("noisy-tenant", TenantTier.FREE, "u-1");
    const quietPro = new TenantContext("quiet-tenant", TenantTier.PRO, "u-2");

    // Free планът има burstCapacity = 5; 6-тата и 7-мата заявка в t = 100.0 се отхвърлят
    runWithTenantContext(noisyFree, () => {
      const outcomes = Array.from({ length: 7 }, () => limiter.allowRequest(100.0));
      assert.deepEqual(outcomes, [true, true, true, true, true, false, false]);
    });

    // Другият тенант остава напълно незасегнат в същия момент t = 100.0
    runWithTenantContext(quietPro, () => {
      assert.equal(limiter.allowRequest(100.0), true);
    });
  });

  it("проверява правилно функции и квоти за места (Seats) според плана", () => {
    const engine = new EntitlementsEngine();
    const freeCtx = new TenantContext("t-free", TenantTier.FREE, "u-1");
    const entCtx = new TenantContext("t-ent", TenantTier.ENTERPRISE, "u-2");

    runWithTenantContext(freeCtx, () => {
      assert.equal(engine.hasFeature("basic_reports"), true);
      assert.equal(engine.hasFeature("sso_saml"), false);
      assert.equal(engine.checkSeatQuota(3, 1), false);
    });

    runWithTenantContext(entCtx, () => {
      assert.equal(engine.hasFeature("sso_saml"), true);
      assert.equal(engine.checkSeatQuota(3, 1), true);
    });
  });
});
```

---

[⬅️ Предишна](15-02-Multi-Tenancy-And-SaaS-Architecture-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-04-Multi-Tenancy-And-SaaS-Architecture-Patterns-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
