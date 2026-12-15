[⬅️ Предишна](15-00-Multi-Tenancy-And-SaaS-Architecture-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-02-Multi-Tenancy-And-SaaS-Architecture-Patterns-CSharp.md)

---

# 🐍 15-01. Multi-Tenancy & SaaS Architecture Patterns — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за **Multi-Tenant SaaS архитектура** в **Python 3.11+**. Покрива **Tenant Context Propagation (`contextvars`)** и сигурен **JWT Claim Tenant Resolver**, **Tenant-Isolated Repository & Cache Key Prefixing** (предотвратяващ Cross-Tenant Data Leaks), **Hybrid Storage Router (`Pool` vs `Silo`)**, **Tenant-Aware Token Bucket Rate Limiter** (защита срещу *Noisy Neighbor*), **Tiered Entitlements & Quota Engine**, продукционни Python инструменти (**FastAPI Dependencies**, **SQLAlchemy ORM Events**, **PostgreSQL RLS**, **Redis**) и изолирани **`pytest`** тестове.

---

## 1. Tenant Context Propagation (`contextvars`) & JWT Resolver

Използва `contextvars.ContextVar` за безопасно предаване на `TenantContext` през асинхронни или вложени извиквания, без да се подава `tenant_id` като аргумент във всяка бизнес функция:

```python
from contextlib import contextmanager
from contextvars import ContextVar
from dataclasses import dataclass, field
from enum import Enum
import time
from typing import Any, Iterator

class TenantTier(str, Enum):
    FREE = "free"
    PRO = "pro"
    ENTERPRISE = "enterprise"

class IsolationMode(str, Enum):
    POOL = "pool"
    SILO = "silo"

@dataclass(frozen=True)
class TenantContext:
    tenant_id: str
    tier: TenantTier
    user_id: str
    roles: frozenset[str] = field(default_factory=frozenset)

    def __post_init__(self) -> None:
        if not self.tenant_id or not self.tenant_id.strip():
            raise ValueError("tenant_id не може да е празен.")

class TenantSecurityError(PermissionError):
    """Грешка при липсващ или невалиден Tenant контекст или опит за cross-tenant достъп."""

_TENANT_CTX: ContextVar[TenantContext | None] = ContextVar("saas_tenant_context", default=None)

def get_current_tenant() -> TenantContext:
    ctx = _TENANT_CTX.get()
    if ctx is None:
        raise TenantSecurityError("Липсва активен TenantContext. Достъпът е отказан (Fail-Closed).")
    return ctx

@contextmanager
def use_tenant_context(ctx: TenantContext) -> Iterator[TenantContext]:
    token = _TENANT_CTX.set(ctx)
    try:
        yield ctx
    finally:
        _TENANT_CTX.reset(token)

def resolve_tenant_from_claims(verified_jwt_claims: dict[str, Any]) -> TenantContext:
    """Извлича TenantContext единствено от криптографски верифицирани JWT claims."""
    tenant_id = verified_jwt_claims.get("tid") or verified_jwt_claims.get("tenant_id")
    user_id = verified_jwt_claims.get("sub")
    if not isinstance(tenant_id, str) or not tenant_id.strip():
        raise TenantSecurityError("Токенът не съдържа валиден 'tid' (tenant_id) claim.")
    if not isinstance(user_id, str) or not user_id.strip():
        raise TenantSecurityError("Токенът не съдържа валиден 'sub' (user_id) claim.")

    raw_tier = str(verified_jwt_claims.get("tier", TenantTier.FREE.value)).lower()
    try:
        tier = TenantTier(raw_tier)
    except ValueError as exc:
        raise TenantSecurityError(f"Непознат абонаментен план: {raw_tier!r}") from exc

    raw_roles = verified_jwt_claims.get("roles", [])
    return TenantContext(
        tenant_id=tenant_id.strip(),
        tier=tier,
        user_id=user_id.strip(),
        roles=frozenset(str(r) for r in raw_roles),
    )
```

---

## 2. Hybrid Storage Router (`Pool` vs `Silo`) & Tenant-Isolated Repository

Рутира заявките към споделена Pool база или изолирана Silo база според конфигурацията на тенанта и автоматично налага `tenant_id` филтриране и кеш префикси:

```python
@dataclass(frozen=True)
class TenantStorageConfig:
    tenant_id: str
    mode: IsolationMode
    connection_dsn: str
    schema_name: str = "public"

class HybridStorageRouter:
    def __init__(self, pool_dsn: str) -> None:
        self._pool_dsn = pool_dsn
        self._overrides: dict[str, TenantStorageConfig] = {}

    def register_silo_tenant(self, tenant_id: str, silo_dsn: str, schema_name: str = "public") -> None:
        self._overrides[tenant_id] = TenantStorageConfig(
            tenant_id=tenant_id,
            mode=IsolationMode.SILO,
            connection_dsn=silo_dsn,
            schema_name=schema_name,
        )

    def resolve_storage(self) -> TenantStorageConfig:
        ctx = get_current_tenant()
        if ctx.tenant_id in self._overrides:
            return self._overrides[ctx.tenant_id]
        return TenantStorageConfig(
            tenant_id=ctx.tenant_id,
            mode=IsolationMode.POOL,
            connection_dsn=self._pool_dsn,
            schema_name="public",
        )

class TenantScopedRepository:
    """Repository с автоматична изолация по текущия TenantContext (Pool модел + Cache prefixing)."""

    def __init__(self) -> None:
        self._records: dict[tuple[str, str], dict[str, Any]] = {}
        self._cache: dict[str, dict[str, Any]] = {}

    @staticmethod
    def _cache_key(tenant_id: str, entity_id: str) -> str:
        return f"tenant:{tenant_id}:entity:{entity_id}"

    def save(self, entity_id: str, payload: dict[str, Any]) -> dict[str, Any]:
        ctx = get_current_tenant()
        stored = {
            **payload,
            "id": entity_id,
            "tenant_id": ctx.tenant_id,
        }
        self._records[(ctx.tenant_id, entity_id)] = stored
        self._cache[self._cache_key(ctx.tenant_id, entity_id)] = stored
        return dict(stored)

    def get_by_id(self, entity_id: str) -> dict[str, Any] | None:
        ctx = get_current_tenant()
        ckey = self._cache_key(ctx.tenant_id, entity_id)
        if ckey in self._cache:
            return dict(self._cache[ckey])

        record = self._records.get((ctx.tenant_id, entity_id))
        if record is None:
            return None
        self._cache[ckey] = record
        return dict(record)

    def list_all(self) -> list[dict[str, Any]]:
        ctx = get_current_tenant()
        return [
            dict(rec)
            for (tid, _), rec in self._records.items()
            if tid == ctx.tenant_id
        ]
```

---

## 3. Noisy Neighbor Protection: Tenant-Aware Token Bucket & Entitlements

Защитава платформата от претоварване от един клиент чрез **Token Bucket Rate Limiter** по `tenant_id` и контролира достъпа до функции и квоти чрез **Entitlements Engine**:

```python
@dataclass(frozen=True)
class TierPolicy:
    requests_per_second: float
    burst_capacity: int
    max_seats: int
    allowed_features: frozenset[str]

DEFAULT_TIER_POLICIES: dict[TenantTier, TierPolicy] = {
    TenantTier.FREE: TierPolicy(
        requests_per_second=2.0,
        burst_capacity=5,
        max_seats=3,
        allowed_features=frozenset({"basic_reports"}),
    ),
    TenantTier.PRO: TierPolicy(
        requests_per_second=20.0,
        burst_capacity=50,
        max_seats=25,
        allowed_features=frozenset({"basic_reports", "api_access", "webhooks"}),
    ),
    TenantTier.ENTERPRISE: TierPolicy(
        requests_per_second=200.0,
        burst_capacity=500,
        max_seats=10_000,
        allowed_features=frozenset({"basic_reports", "api_access", "webhooks", "sso_saml", "dedicated_silo"}),
    ),
}

class TenantTokenBucketLimiter:
    def __init__(self, policies: dict[TenantTier, TierPolicy] = DEFAULT_TIER_POLICIES) -> None:
        self._policies = policies
        self._buckets: dict[str, tuple[float, float]] = {}

    def allow_request(self, now: float | None = None, cost: float = 1.0) -> bool:
        ctx = get_current_tenant()
        policy = self._policies[ctx.tier]
        current_time = time.monotonic() if now is None else now

        tokens, last_refill = self._buckets.get(
            ctx.tenant_id, (float(policy.burst_capacity), current_time)
        )
        elapsed = max(0.0, current_time - last_refill)
        tokens = min(float(policy.burst_capacity), tokens + elapsed * policy.requests_per_second)

        if tokens < cost:
            self._buckets[ctx.tenant_id] = (tokens, current_time)
            return False

        self._buckets[ctx.tenant_id] = (tokens - cost, current_time)
        return True

class EntitlementsEngine:
    def __init__(self, policies: dict[TenantTier, TierPolicy] = DEFAULT_TIER_POLICIES) -> None:
        self._policies = policies

    def has_feature(self, feature_name: str) -> bool:
        ctx = get_current_tenant()
        return feature_name in self._policies[ctx.tier].allowed_features

    def check_seat_quota(self, current_active_seats: int, requested_additional: int = 1) -> bool:
        ctx = get_current_tenant()
        max_seats = self._policies[ctx.tier].max_seats
        return (current_active_seats + requested_additional) <= max_seats
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **PostgreSQL Row-Level Security (RLS) + SQLAlchemy:** При взимане на конекция от pool-а се изпълнява `SET LOCAL app.current_tenant = :tid;` в рамките на трансакцията. Така PostgreSQL гарантира изолацията на ниво ядро на БД.
* **FastAPI Dependency Injection (`Depends`):** Middleware или `Depends(get_tenant_context)` декодира JWT токена от `Authorization: Bearer ...`, валидира подписа чрез JWKS и обгръща заявката в `use_tenant_context(...)`.
* **Redis (`redis-py`) с Key Namespacing:** Всички ключове за rate limiting (`rl:tenant:{tid}`), кеш и distributed locks съдържат `tenant_id`, което позволява лесно изчистване или мигриране на конкретен клиент.

---

## 5. Unit Тестове (`pytest`)

```python
import pytest

def test_fail_closed_when_tenant_context_is_missing() -> None:
    repo = TenantScopedRepository()
    with pytest.raises(TenantSecurityError):
        repo.save("inv-1", {"amount": 100})

def test_strict_cross_tenant_data_and_cache_isolation() -> None:
    repo = TenantScopedRepository()
    tenant_a = resolve_tenant_from_claims({"tid": "tenant-alpha", "sub": "u-1", "tier": "pro"})
    tenant_b = resolve_tenant_from_claims({"tid": "tenant-beta", "sub": "u-2", "tier": "free"})

    with use_tenant_context(tenant_a):
        repo.save("order-42", {"total": 250.0})
        assert repo.get_by_id("order-42") == {"id": "order-42", "tenant_id": "tenant-alpha", "total": 250.0}

    # Tenant B не може да достъпи записа на Tenant A нито от БД, нито от кеша
    with use_tenant_context(tenant_b):
        assert repo.get_by_id("order-42") is None
        assert repo.list_all() == []

def test_hybrid_storage_router_routes_silo_and_pool_tenants() -> None:
    router = HybridStorageRouter(pool_dsn="postgresql://shared-pool:5432/saas_pool")
    router.register_silo_tenant("enterprise-corp", "postgresql://dedicated-silo:5432/ent_db", "ent_schema")

    smb = TenantContext("smb-shop", TenantTier.FREE, "u-10")
    ent = TenantContext("enterprise-corp", TenantTier.ENTERPRISE, "u-99")

    with use_tenant_context(smb):
        cfg_smb = router.resolve_storage()
        assert cfg_smb.mode == IsolationMode.POOL
        assert "shared-pool" in cfg_smb.connection_dsn

    with use_tenant_context(ent):
        cfg_ent = router.resolve_storage()
        assert cfg_ent.mode == IsolationMode.SILO
        assert "dedicated-silo" in cfg_ent.connection_dsn
        assert cfg_ent.schema_name == "ent_schema"

def test_noisy_neighbor_rate_limiter_isolates_tenants() -> None:
    limiter = TenantTokenBucketLimiter()
    noisy_free = TenantContext("noisy-tenant", TenantTier.FREE, "u-1")
    quiet_pro = TenantContext("quiet-tenant", TenantTier.PRO, "u-2")

    # Free планът има burst = 5; изчерпваме го изцяло в момент t = 100.0
    with use_tenant_context(noisy_free):
        results = [limiter.allow_request(now=100.0) for _ in range(7)]
        assert results == [True, True, True, True, True, False, False]

    # Другият тенант остава напълно незасегнат в същия момент t = 100.0
    with use_tenant_context(quiet_pro):
        assert limiter.allow_request(now=100.0) is True

def test_entitlements_and_seat_quotas() -> None:
    engine = EntitlementsEngine()
    free_ctx = TenantContext("t-free", TenantTier.FREE, "u-1")
    ent_ctx = TenantContext("t-ent", TenantTier.ENTERPRISE, "u-2")

    with use_tenant_context(free_ctx):
        assert engine.has_feature("basic_reports") is True
        assert engine.has_feature("sso_saml") is False
        assert engine.check_seat_quota(current_active_seats=3, requested_additional=1) is False

    with use_tenant_context(ent_ctx):
        assert engine.has_feature("sso_saml") is True
        assert engine.check_seat_quota(current_active_seats=3, requested_additional=1) is True
```

---

[⬅️ Предишна](15-00-Multi-Tenancy-And-SaaS-Architecture-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-02-Multi-Tenancy-And-SaaS-Architecture-Patterns-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
