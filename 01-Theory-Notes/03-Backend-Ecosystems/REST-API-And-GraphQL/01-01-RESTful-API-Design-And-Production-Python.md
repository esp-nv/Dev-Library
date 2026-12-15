[⬅️ Предишна](01-00-RESTful-API-Design-And-Production.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-RESTful-API-Design-And-Production-CSharp.md)

---

# 🐍 01-01. RESTful API Design, Validation, RFC 9457 & Rate Limiting — Python

**Резюме:** Продукционна имплементация на ключовите RESTful API механизми в **Python 3.11+**. Покрива стандартизирани грешки по **RFC 9457 (`ProblemDetails`)**, защита от дублирани `POST` заявки чрез **`IdempotencyStore`** с SHA-256 fingerprint на тялото, **Cursor (Keyset) пагинация** с Base64 кодиране, **`TokenBucketRateLimiter`**, интеграция с **FastAPI + Pydantic v2** и изолирани **`pytest`** тестове.

---

## 1. Стандартизирани Грешки по RFC 9457 (`ProblemDetails`)

Използваме неизменяем `@dataclass(frozen=True)`, който сериализира всяка API грешка в стандартен `application/problem+json` формат:

```python
from dataclasses import dataclass, field
from typing import Any


@dataclass(frozen=True)
class ProblemDetails:
    type: str
    title: str
    status: int
    detail: str
    instance: str
    trace_id: str | None = None
    errors: dict[str, list[str]] | None = None

    def to_dict(self) -> dict[str, Any]:
        payload: dict[str, Any] = {
            "type": self.type,
            "title": self.title,
            "status": self.status,
            "detail": self.detail,
            "instance": self.instance,
        }
        if self.trace_id is not None:
            payload["traceId"] = self.trace_id
        if self.errors is not None:
            payload["errors"] = self.errors
        return payload


class ApiProblemException(Exception):
    def __init__(self, problem: ProblemDetails) -> None:
        super().__init__(problem.detail)
        self.problem = problem
```

---

## 2. Идемпотентност на `POST` Заявки (`IdempotencyStore`)

Гарантира еднократна обработка при мрежови повторения, проверява съвпадението на тялото чрез SHA-256 и предотвратява конкурентни състезания (*in-flight lock*):

```python
from enum import Enum
import hashlib
import json
import threading
import time


class IdempotencyStatus(str, Enum):
    IN_PROGRESS = "in_progress"
    COMPLETED = "completed"


@dataclass(frozen=True)
class StoredHttpResponse:
    status_code: int
    body: dict[str, Any]
    headers: dict[str, str] = field(default_factory=dict)


@dataclass
class _IdempotencyRecord:
    payload_hash: str
    status: IdempotencyStatus
    expires_at: float
    response: StoredHttpResponse | None = None


class IdempotencyStore:
    def __init__(self, ttl_seconds: float = 86400.0) -> None:
        self._ttl_seconds = ttl_seconds
        self._records: dict[str, _IdempotencyRecord] = {}
        self._lock = threading.Lock()

    @staticmethod
    def compute_payload_hash(payload: dict[str, Any]) -> str:
        canonical = json.dumps(payload, sort_keys=True, separators=(",", ":"))
        return hashlib.sha256(canonical.encode("utf-8")).hexdigest()

    def begin_or_replay(
        self,
        key: str,
        payload: dict[str, Any],
        instance: str,
        now: float | None = None,
    ) -> StoredHttpResponse | None:
        if not key or not key.strip():
            raise ApiProblemException(
                ProblemDetails(
                    type="https://example.com",
                    title="Missing Idempotency-Key Header",
                    status=400,
                    detail="Хедърът 'Idempotency-Key' е задължителен за тази операция.",
                    instance=instance,
                )
            )

        current_time = now if now is not None else time.monotonic()
        payload_hash = self.compute_payload_hash(payload)

        with self._lock:
            existing = self._records.get(key)
            if existing is not None and existing.expires_at <= current_time:
                del self._records[key]
                existing = None

            if existing is None:
                self._records[key] = _IdempotencyRecord(
                    payload_hash=payload_hash,
                    status=IdempotencyStatus.IN_PROGRESS,
                    expires_at=current_time + self._ttl_seconds,
                )
                return None

            if existing.payload_hash != payload_hash:
                raise ApiProblemException(
                    ProblemDetails(
                        type="https://example.com",
                        title="Idempotency Key Payload Mismatch",
                        status=422,
                        detail="Същият Idempotency-Key е използван с различно тяло на заявката.",
                        instance=instance,
                    )
                )

            if existing.status == IdempotencyStatus.IN_PROGRESS:
                raise ApiProblemException(
                    ProblemDetails(
                        type="https://example.com",
                        title="Concurrent Request In Progress",
                        status=409,
                        detail="Заявка с този Idempotency-Key все още се обработва.",
                        instance=instance,
                    )
                )

            return existing.response

    def complete(
        self,
        key: str,
        response: StoredHttpResponse,
        now: float | None = None,
    ) -> None:
        current_time = now if now is not None else time.monotonic()
        with self._lock:
            record = self._records.get(key)
            if record is not None:
                record.status = IdempotencyStatus.COMPLETED
                record.response = response
                record.expires_at = current_time + self._ttl_seconds

    def abort(self, key: str) -> None:
        with self._lock:
            self._records.pop(key, None)
```

---

## 3. Cursor (Keyset) Пагинация & Token Bucket Rate Limiter

Стабилна пагинация без `OFFSET` деградация и прецизен алгоритъм за ограничаване на трафика:

```python
import base64
import math
from typing import Callable, Generic, TypeVar

T = TypeVar("T")


@dataclass(frozen=True)
class CursorPage(Generic[T]):
    items: list[T]
    next_cursor: str | None
    has_more: bool


def encode_cursor(last_id: int) -> str:
    raw = json.dumps({"id": last_id}, separators=(",", ":")).encode("utf-8")
    return base64.urlsafe_b64encode(raw).decode("ascii")


def decode_cursor(cursor: str | None, instance: str) -> int:
    if not cursor:
        return 0
    try:
        decoded = base64.urlsafe_b64decode(cursor.encode("ascii")).decode("utf-8")
        data = json.loads(decoded)
        last_id = int(data["id"])
        if last_id < 0:
            raise ValueError("Negative cursor id")
        return last_id
    except Exception as exc:
        raise ApiProblemException(
            ProblemDetails(
                type="https://example.com",
                title="Invalid Pagination Cursor",
                status=400,
                detail="Подаденият курсор за пагинация е невалиден или повреден.",
                instance=instance,
            )
        ) from exc


def paginate_keyset(
    records: list[T],
    id_selector: Callable[[T], int],
    cursor: str | None,
    limit: int,
    instance: str,
) -> CursorPage[T]:
    if limit < 1 or limit > 100:
        raise ApiProblemException(
            ProblemDetails(
                type="https://example.com",
                title="Invalid Page Limit",
                status=400,
                detail="Параметърът 'limit' трябва да бъде между 1 и 100.",
                instance=instance,
            )
        )

    after_id = decode_cursor(cursor, instance)
    ordered = sorted(records, key=id_selector)
    filtered = [item for item in ordered if id_selector(item) > after_id]

    page_items = filtered[:limit]
    has_more = len(filtered) > limit
    next_cursor = encode_cursor(id_selector(page_items[-1])) if has_more and page_items else None

    return CursorPage(items=page_items, next_cursor=next_cursor, has_more=has_more)


@dataclass(frozen=True)
class RateLimitDecision:
    allowed: bool
    limit: int
    remaining: int
    retry_after_seconds: int


class TokenBucketRateLimiter:
    def __init__(self, capacity: int, refill_rate_per_sec: float) -> None:
        if capacity <= 0 or refill_rate_per_sec <= 0:
            raise ValueError("Капацитетът и скоростта на презареждане трябва да са положителни.")
        self._capacity = float(capacity)
        self._refill_rate = float(refill_rate_per_sec)
        self._buckets: dict[str, tuple[float, float]] = {}
        self._lock = threading.Lock()

    def consume(self, client_key: str, tokens: float = 1.0, now: float | None = None) -> RateLimitDecision:
        current_time = now if now is not None else time.monotonic()

        with self._lock:
            available, last_updated = self._buckets.get(client_key, (self._capacity, current_time))
            elapsed = max(0.0, current_time - last_updated)
            available = min(self._capacity, available + elapsed * self._refill_rate)

            if available >= tokens:
                available -= tokens
                self._buckets[client_key] = (available, current_time)
                return RateLimitDecision(
                    allowed=True,
                    limit=int(self._capacity),
                    remaining=int(math.floor(available)),
                    retry_after_seconds=0,
                )

            missing = tokens - available
            retry_after = max(1, math.ceil(missing / self._refill_rate))
            self._buckets[client_key] = (available, current_time)
            return RateLimitDecision(
                allowed=False,
                limit=int(self._capacity),
                remaining=0,
                retry_after_seconds=retry_after,
            )
```

---

## 4. Продукционна Интеграция с FastAPI и Pydantic v2

В реална Python услуга тези компоненти се свързват с **FastAPI** чрез глобален `@app.exception_handler` и Dependency Injection:

```python
# Примерен скелет за FastAPI (изисква: pip install fastapi pydantic)
from fastapi import FastAPI, Header, Request
from fastapi.responses import JSONResponse
from pydantic import BaseModel, Field

app = FastAPI(title="Orders REST API", version="1.0.0")
idempotency_store = IdempotencyStore()
rate_limiter = TokenBucketRateLimiter(capacity=60, refill_rate_per_sec=1.0)


class CreateOrderRequest(BaseModel):
    customer_id: str = Field(min_length=3, max_length=64)
    amount: float = Field(gt=0)
    currency: str = Field(pattern=r"^[A-Z]{3}$")


@app.exception_handler(ApiProblemException)
async def handle_api_problem(request: Request, exc: ApiProblemException) -> JSONResponse:
    return JSONResponse(
        status_code=exc.problem.status,
        content=exc.problem.to_dict(),
        media_type="application/problem+json",
    )


@app.post("/api/v1/orders", status_code=201)
async def create_order(
    request: Request,
    body: CreateOrderRequest,
    idempotency_key: str | None = Header(default=None, alias="Idempotency-Key"),
) -> JSONResponse:
    decision = rate_limiter.consume(request.client.host if request.client else "anonymous")
    if not decision.allowed:
        raise ApiProblemException(
            ProblemDetails(
                type="https://example.com",
                title="Too Many Requests",
                status=429,
                detail="Превишен е лимитът от заявки.",
                instance=str(request.url.path),
            )
        )

    cached = idempotency_store.begin_or_replay(
        key=idempotency_key or "",
        payload=body.model_dump(),
        instance=str(request.url.path),
    )
    if cached is not None:
        return JSONResponse(status_code=cached.status_code, content=cached.body)

    created_payload = {"orderId": "ord_1001", **body.model_dump(), "status": "created"}
    response = StoredHttpResponse(status_code=201, body=created_payload)
    idempotency_store.complete(idempotency_key or "", response)
    return JSONResponse(status_code=201, content=created_payload)
```

---

## 5. Unit Тестове (`pytest`)

```python
import pytest


def test_idempotency_replays_response_and_blocks_payload_mismatch() -> None:
    store = IdempotencyStore(ttl_seconds=60.0)
    payload = {"customer_id": "cust-1", "amount": 120.0, "currency": "EUR"}

    first = store.begin_or_replay("key-abc", payload, "/api/v1/orders", now=100.0)
    assert first is None

    # Конкурентна заявка, докато първата още не е завършила -> 409 Conflict
    with pytest.raises(ApiProblemException) as in_flight_exc:
        store.begin_or_replay("key-abc", payload, "/api/v1/orders", now=101.0)
    assert in_flight_exc.value.problem.status == 409

    # Завършване на първата заявка
    expected = StoredHttpResponse(status_code=201, body={"orderId": "ord-77"})
    store.complete("key-abc", expected, now=102.0)

    # Повторен опит след мрежов timeout -> връща кеширания 201 отговор
    replayed = store.begin_or_replay("key-abc", payload, "/api/v1/orders", now=105.0)
    assert replayed == expected

    # Същият ключ с различно тяло -> 422 Unprocessable Entity
    with pytest.raises(ApiProblemException) as mismatch_exc:
        store.begin_or_replay("key-abc", {"amount": 999.0}, "/api/v1/orders", now=106.0)
    assert mismatch_exc.value.problem.status == 422


def test_cursor_pagination_traverses_collection_without_drift() -> None:
    orders = [{"id": i, "sku": f"ITEM-{i}"} for i in (10, 20, 30, 40, 50)]

    page1 = paginate_keyset(orders, lambda x: x["id"], cursor=None, limit=2, instance="/orders")
    assert [x["id"] for x in page1.items] == [10, 20]
    assert page1.has_more is True
    assert page1.next_cursor is not None

    page2 = paginate_keyset(orders, lambda x: x["id"], cursor=page1.next_cursor, limit=2, instance="/orders")
    assert [x["id"] for x in page2.items] == [30, 40]
    assert page2.has_more is True

    page3 = paginate_keyset(orders, lambda x: x["id"], cursor=page2.next_cursor, limit=2, instance="/orders")
    assert [x["id"] for x in page3.items] == [50]
    assert page3.has_more is False
    assert page3.next_cursor is None


def test_token_bucket_rate_limiter_enforces_capacity_and_refills() -> None:
    limiter = TokenBucketRateLimiter(capacity=2, refill_rate_per_sec=0.5)

    d1 = limiter.consume("client-1", now=0.0)
    d2 = limiter.consume("client-1", now=0.0)
    d3 = limiter.consume("client-1", now=0.0)

    assert d1.allowed is True and d1.remaining == 1
    assert d2.allowed is True and d2.remaining == 0
    assert d3.allowed is False and d3.retry_after_seconds == 2

    # След 2 секунди при 0.5 токена/сек има 1 нов токен
    d4 = limiter.consume("client-1", now=2.0)
    assert d4.allowed is True and d4.remaining == 0
```

---

[⬅️ Предишна](01-00-RESTful-API-Design-And-Production.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-RESTful-API-Design-And-Production-CSharp.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
