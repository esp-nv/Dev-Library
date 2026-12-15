[⬅️ Предишна](06-00-API-Gateway-And-Service-Mesh.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-API-Gateway-And-Service-Mesh-CSharp.md)

---

# 🐍 06-01. API Gateway, BFF & Service Mesh — Python

**Резюме:** Пълна практическа имплементация на основните механизми на **API Gateway & BFF** в **Python 3.11+**. Покрива **Token Bucket Rate Limiter** (с поддръжка на кратки пикове/bursts и инжектиран часовник за детерминистични тестове), **JWT / HMAC Authentication Middleware** с пропагиране на вътрешни хедъри (`X-User-Id`), **Reverse Proxy Route Matcher**, асинхронен **BFF Response Aggregator** (паралелно обединяване на данни от микроуслуги с `asyncio.gather`), продукционни Python инструменти (**Litestar / FastAPI**, **Kong**, **Envoy**) и изолирани **`pytest`** тестове.

---

## 1. Token Bucket Rate Limiter (Ограничаване на трафика)

Алгоритъмът **Token Bucket** позволява кратки пикове от заявки (до `capacity`), като попълва кофата с константна скорост (`refill_rate` жетона в секунда):

```python
from dataclasses import dataclass
import time
from typing import Callable

@dataclass
class _Bucket:
    tokens: float
    last_refill: float

class TokenBucketRateLimiter:
    def __init__(
        self,
        capacity: int,
        refill_rate_per_sec: float,
        clock: Callable[[], float] = time.monotonic,
    ) -> None:
        if capacity <= 0 or refill_rate_per_sec <= 0:
            raise ValueError("Capacity и refill_rate_per_sec трябва да са положителни числа.")
        self._capacity = float(capacity)
        self._refill_rate = refill_rate_per_sec
        self._clock = clock
        self._buckets: dict[str, _Bucket] = {}

    def allow_request(self, client_key: str, tokens_cost: float = 1.0) -> bool:
        now = self._clock()
        bucket = self._buckets.get(client_key)

        if bucket is None:
            bucket = _Bucket(tokens=self._capacity, last_refill=now)
            self._buckets[client_key] = bucket
        else:
            elapsed = max(0.0, now - bucket.last_refill)
            bucket.tokens = min(self._capacity, bucket.tokens + elapsed * self._refill_rate)
            bucket.last_refill = now

        if bucket.tokens >= tokens_cost:
            bucket.tokens -= tokens_cost
            return True

        return False
```

---

## 2. API Gateway Router & Auth Header Propagation

В микросървисната архитектура **API Gateway** валидира външния токен на входа, премахва недоверените клиентски хедъри и инжектира проверени вътрешни хедъри (`X-User-Id`, `X-User-Roles`) към съответния upstream сървис:

```python
from dataclasses import dataclass
import hashlib
import hmac
from typing import Callable

@dataclass(frozen=True)
class GatewayRequest:
    method: str
    path: str
    headers: dict[str, str]

@dataclass(frozen=True)
class RoutedUpstreamRequest:
    upstream_service: str
    target_path: str
    headers: dict[str, str]

class UnauthorizedError(Exception):
    """Невалиден или липсващ токен за достъп."""

class RouteNotFoundError(Exception):
    """Няма конфигуриран upstream маршрут за този път."""

class ApiGatewayRouter:
    def __init__(
        self,
        routes: dict[str, str],
        token_verifier: Callable[[str], tuple[str, list[str]]],
    ) -> None:
        # Пример: {"/api/orders": "http://orders-svc:8080", "/api/users": "http://users-svc:8080"}
        self._routes = dict(sorted(routes.items(), key=lambda kv: len(kv[0]), reverse=True))
        self._token_verifier = token_verifier

    def route(self, request: GatewayRequest) -> RoutedUpstreamRequest:
        auth_header = request.headers.get("Authorization", "")
        if not auth_header.startswith("Bearer "):
            raise UnauthorizedError("Липсва Bearer токен.")

        raw_token = auth_header.removeprefix("Bearer ").strip()
        user_id, roles = self._token_verifier(raw_token)

        for prefix, upstream_url in self._routes.items():
            if request.path == prefix or request.path.startswith(prefix + "/"):
                stripped_path = request.path.removeprefix(prefix) or "/"
                # Почистваме външни X-User-* хедъри, за да предотвратим spoofing атака
                clean_headers = {
                    k: v for k, v in request.headers.items()
                    if not k.lower().startswith("x-user-") and k.lower() != "authorization"
                }
                clean_headers["X-User-Id"] = user_id
                clean_headers["X-User-Roles"] = ",".join(roles)

                return RoutedUpstreamRequest(
                    upstream_service=upstream_url,
                    target_path=stripped_path,
                    headers=clean_headers,
                )

        raise RouteNotFoundError(f"Няма маршрут за {request.path}")

def sign_demo_token(user_id: str, roles: list[str], secret: bytes) -> str:
    payload = f"{user_id}:{','.join(roles)}"
    sig = hmac.new(secret, payload.encode("utf-8"), hashlib.sha256).hexdigest()
    return f"{payload}.{sig}"

def verify_demo_token(token: str, secret: bytes) -> tuple[str, list[str]]:
    if "." not in token:
        raise UnauthorizedError("Невалиден формат на токена.")
    payload, sig = token.rsplit(".", 1)
    expected_sig = hmac.new(secret, payload.encode("utf-8"), hashlib.sha256).hexdigest()
    if not hmac.compare_digest(sig, expected_sig):
        raise UnauthorizedError("Невалиден криптографски подпис.")
    user_id, roles_str = payload.split(":", 1)
    return user_id, [r for r in roles_str.split(",") if r]
```

---

## 3. Backend for Frontend (BFF) — Паралелен Агрегатор

Вместо мобилното приложение да прави 3 последователни HTTP заявки към различни микроуслуги, **Mobile BFF** ги извиква паралелно (`asyncio.gather`) и връща компактен, специализиран JSON модел:

```python
import asyncio
from dataclasses import dataclass
from typing import Awaitable, Callable

@dataclass(frozen=True)
class MobileDashboardView:
    user_name: str
    active_orders_count: int
    loyalty_points: int

class MobileBffAggregator:
    def __init__(
        self,
        fetch_profile: Callable[[str], Awaitable[dict]],
        fetch_orders: Callable[[str], Awaitable[list[dict]]],
        fetch_loyalty: Callable[[str], Awaitable[dict]],
    ) -> None:
        self._fetch_profile = fetch_profile
        self._fetch_orders = fetch_orders
        self._fetch_loyalty = fetch_loyalty

    async def get_dashboard(self, user_id: str) -> MobileDashboardView:
        profile, orders, loyalty = await asyncio.gather(
            self._fetch_profile(user_id),
            self._fetch_orders(user_id),
            self._fetch_loyalty(user_id),
        )

        active_count = sum(1 for o in orders if o.get("status") != "DELIVERED")
        return MobileDashboardView(
            user_name=profile["display_name"],
            active_orders_count=active_count,
            loyalty_points=int(loyalty.get("points", 0)),
        )
```

---

## 4. Продукционни Инструменти & Service Mesh в Python

* **FastAPI / Litestar + `httpx.AsyncClient`:** Най-честият стек за изграждане на **BFF** услуги в Python (задължително с един споделен `httpx.AsyncClient` за connection pooling и стриктни timeouts).
* **SlowAPI / Limits (с Redis):** Стандартни библиотеки за разпределен Rate Limiting (Token Bucket / Sliding Window) между множество Python worker процеси.
* **Service Mesh (Istio / Linkerd) с Python:** При пускане на Python микроуслуга в Kubernetes със Service Mesh:
  * **Не слагайте retry и mTLS в Python кода**, ако Envoy Sidecar вече ги управлява на мрежово ниво (иначе рискувате *Retry Amplification*: 3 опита в Python $\times$ 3 опита в Envoy = 9 заявки!).
  * **Задължително пропагирайте Trace хедърите** (`traceparent`, `b3`, `x-request-id`) от входящите HTTP заявки към изходящите `httpx` заявки, за да може Service Mesh да свърже разпределения tracing.

---

## 5. Unit Тестове (`pytest`)

```python
import asyncio
import pytest

class FakeClock:
    def __init__(self, now: float = 0.0) -> None:
        self.now = now

    def __call__(self) -> float:
        return self.now

    def advance(self, seconds: float) -> None:
        self.now += seconds

def test_token_bucket_allows_burst_and_refills_over_time() -> None:
    clock = FakeClock(10.0)
    limiter = TokenBucketRateLimiter(capacity=3, refill_rate_per_sec=1.0, clock=clock)

    # Позволява burst от 3 мигновени заявки
    assert limiter.allow_request("client-1") is True
    assert limiter.allow_request("client-1") is True
    assert limiter.allow_request("client-1") is True
    assert limiter.allow_request("client-1") is False

    # След 2 секунди се възстановяват 2 жетона
    clock.advance(2.0)
    assert limiter.allow_request("client-1") is True
    assert limiter.allow_request("client-1") is True
    assert limiter.allow_request("client-1") is False

def test_api_gateway_strips_spoofed_headers_and_routes_upstream() -> None:
    secret = b"super-secret-signing-key"
    token = sign_demo_token("usr-42", ["CUSTOMER", "VIP"], secret)

    router = ApiGatewayRouter(
        routes={"/api/orders": "http://orders-service:8080"},
        token_verifier=lambda t: verify_demo_token(t, secret),
    )

    incoming = GatewayRequest(
        method="GET",
        path="/api/orders/123",
        headers={
            "Authorization": f"Bearer {token}",
            "X-User-Id": "attacker-admin-spoof",
            "Accept": "application/json",
        },
    )

    routed = router.route(incoming)
    assert routed.upstream_service == "http://orders-service:8080"
    assert routed.target_path == "/123"
    assert routed.headers["X-User-Id"] == "usr-42"
    assert routed.headers["X-User-Roles"] == "CUSTOMER,VIP"
    assert "Authorization" not in routed.headers

def test_mobile_bff_aggregates_microservices_concurrently() -> None:
    async def run_test() -> None:
        async def get_profile(uid: str) -> dict:
            return {"id": uid, "display_name": "Elena"}

        async def get_orders(uid: str) -> list[dict]:
            return [{"id": "O1", "status": "SHIPPED"}, {"id": "O2", "status": "DELIVERED"}]

        async def get_loyalty(uid: str) -> dict:
            return {"points": 450}

        bff = MobileBffAggregator(get_profile, get_orders, get_loyalty)
        dashboard = await bff.get_dashboard("usr-42")

        assert dashboard == MobileDashboardView(
            user_name="Elena",
            active_orders_count=1,
            loyalty_points=450,
        )

    asyncio.run(run_test())
```

(Забележка: В Секция 1 на 06-01 провери и подписа на clock: Callable[[], float] = time.monotonic.)

---

[⬅️ Предишна](06-00-API-Gateway-And-Service-Mesh.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-API-Gateway-And-Service-Mesh-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
