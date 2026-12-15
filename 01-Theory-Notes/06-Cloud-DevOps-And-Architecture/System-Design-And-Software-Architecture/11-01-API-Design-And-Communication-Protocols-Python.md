[⬅️ Предишна](11-00-API-Design-And-Communication-Protocols.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-02-API-Design-And-Communication-Protocols-CSharp.md)

---

# 🐍 11-01. API Design & Communication Protocols — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за проектиране на модерни API и комуникационни протоколи в **Python 3.11+**. Покрива **Idempotency Key Handler** (защита срещу дублирани `POST` плащания/поръчки с откриване на `422 Conflict` при променен payload), **Opaque Cursor (Keyset) Pagination** с HMAC защита срещу манипулация от клиента, **HMAC-SHA256 Webhook Signer & Verifier** (с защита срещу **Replay Attacks** и **Timing Attacks** чрез `hmac.compare_digest`), стандартизирани **RFC 9457 Problem Details** грешки, продукционни Python инструменти (**FastAPI**, **gRPC (`grpcio`)**, **Strawberry GraphQL**, **Pydantic v2**) и изолирани **`pytest`** тестове.

---

## 1. Idempotency Key Handler (Безопасни Повторения на `POST` Заявки)

Гарантира, че при мрежов timeout и повторен опит със същия `Idempotency-Key` операцията се изпълнява точно веднъж, а при опит същият ключ да бъде преизползван с различно тяло (`payload_hash`), се връща грешка за конфликт (`422`):

```python
from dataclasses import dataclass
from enum import Enum
import hashlib
import json
import threading
import time
from typing import Any, Callable

class IdempotencyConflictError(Exception):
    """Възниква при преизползване на Idempotency-Key с различен payload или паралелен in-flight процес."""

@dataclass(frozen=True)
class ApiResponse:
    status_code: int
    body: dict[str, Any]

class _EntryState(Enum):
    IN_PROGRESS = "IN_PROGRESS"
    COMPLETED = "COMPLETED"

@dataclass
class _IdempotencyRecord:
    payload_hash: str
    state: _EntryState
    expires_at: float
    response: ApiResponse | None = None

class IdempotencyProcessor:
    def __init__(self, ttl_seconds: float = 86400.0, clock: Callable[[], float] = time.monotonic) -> None:
        self._ttl = ttl_seconds
        self._clock = clock
        self._records: dict[str, _IdempotencyRecord] = {}
        self._lock = threading.Lock()

    @staticmethod
    def _hash_payload(payload: dict[str, Any]) -> str:
        canonical = json.dumps(payload, sort_keys=True, separators=(",", ":")).encode("utf-8")
        return hashlib.sha256(canonical).hexdigest()

    def execute(
        self,
        idempotency_key: str,
        payload: dict[str, Any],
        handler: Callable[[dict[str, Any]], ApiResponse],
    ) -> tuple[ApiResponse, bool]:
        if not idempotency_key.strip():
            raise ValueError("Idempotency-Key не може да бъде празен.")

        payload_hash = self._hash_payload(payload)
        now = self._clock()

        with self._lock:
            existing = self._records.get(idempotency_key)
            if existing is not None and existing.expires_at > now:
                if existing.payload_hash != payload_hash:
                    raise IdempotencyConflictError(
                        "Idempotency-Key вече е използван с различно тяло на заявката."
                    )
                if existing.state == _EntryState.IN_PROGRESS:
                    raise IdempotencyConflictError(
                        "Заявка с този Idempotency-Key се обработва в момента."
                    )
                assert existing.response is not None
                return existing.response, True  # True = върнат от кеша (replayed)

            record = _IdempotencyRecord(
                payload_hash=payload_hash,
                state=_EntryState.IN_PROGRESS,
                expires_at=now + self._ttl,
            )
            self._records[idempotency_key] = record

        try:
            response = handler(payload)
        except Exception:
            with self._lock:
                self._records.pop(idempotency_key, None)
            raise

        with self._lock:
            record.state = _EntryState.COMPLETED
            record.response = response
            record.expires_at = self._clock() + self._ttl

        return response, False
```

---

## 2. Opaque Cursor (Keyset) Pagination с HMAC Подпис

Вместо бавен `OFFSET` и открити вътрешни ID-та, сървърът кодира позицията (`created_at`, `id`) в непрозрачен Base64URL курсор и го подписва с HMAC, за да предотврати подправяне от клиента:

```python
import base64
from dataclasses import dataclass
import hashlib
import hmac
import json
from typing import Any, Sequence

class InvalidCursorError(ValueError):
    """Курсорът е невалиден или подправен."""

@dataclass(frozen=True)
class CursorPosition:
    created_at_iso: str
    item_id: str

@dataclass(frozen=True)
class CursorPage:
    items: list[dict[str, Any]]
    next_cursor: str | None
    has_more: bool

class CursorPaginator:
    def __init__(self, signing_secret: bytes) -> None:
        if len(signing_secret) < 16:
            raise ValueError("Тайният ключ трябва да е поне 16 байта.")
        self._secret = signing_secret

    def encode_cursor(self, pos: CursorPosition) -> str:
        raw_json = json.dumps(
            {"ts": pos.created_at_iso, "id": pos.item_id},
            separators=(",", ":"),
        ).encode("utf-8")
        sig = hmac.new(self._secret, raw_json, hashlib.sha256).digest()[:16]
        token = base64.urlsafe_b64encode(raw_json + b"." + sig).decode("ascii")
        return token.rstrip("=")

    def decode_cursor(self, cursor: str) -> CursorPosition:
        try:
            padded = cursor + "=" * (-len(cursor) % 4)
            decoded = base64.urlsafe_b64decode(padded.encode("ascii"))
            raw_json, provided_sig = decoded.rsplit(b".", 1)
        except Exception as exc:
            raise InvalidCursorError("Невалиден формат на курсора.") from exc

        expected_sig = hmac.new(self._secret, raw_json, hashlib.sha256).digest()[:16]
        if not hmac.compare_digest(provided_sig, expected_sig):
            raise InvalidCursorError("Подписът на курсора е невалиден.")

        data = json.loads(raw_json.decode("utf-8"))
        return CursorPosition(created_at_iso=data["ts"], item_id=data["id"])

    def paginate(
        self,
        sorted_items: Sequence[dict[str, Any]],
        limit: int,
        cursor: str | None = None,
    ) -> CursorPage:
        if limit <= 0:
            raise ValueError("limit трябва да е > 0.")

        start_pos = self.decode_cursor(cursor) if cursor else None

        # Сортирано низходящо по (created_at, id) — симулира SQL WHERE (created_at, id) < (:ts, :id)
        filtered = [
            item
            for item in sorted_items
            if start_pos is None or (item["created_at"], item["id"]) < (start_pos.created_at_iso, start_pos.item_id)
        ]

        # Взимаме limit + 1 елемента, за да разберем без COUNT(*) дали има следваща страница
        window = filtered[: limit + 1]
        has_more = len(window) > limit
        page_items = window[:limit]

        next_cursor = None
        if has_more and page_items:
            last = page_items[-1]
            next_cursor = self.encode_cursor(
                CursorPosition(created_at_iso=last["created_at"], item_id=last["id"])
            )

        return CursorPage(items=page_items, next_cursor=next_cursor, has_more=has_more)
```

---

## 3. HMAC-SHA256 Webhook Signer/Verifier & RFC 9457 Problem Details

Осигурява криптографска автентичност на входящите Webhooks (защита от **Replay Attacks** чрез времеви прозорец и **Timing Attacks** чрез `hmac.compare_digest`) и стандартизиран RFC 9457 отговор при грешка:

```python
import hashlib
import hmac
import time
from typing import Any, Callable

class WebhookVerificationError(Exception):
    """Подписът на Webhook заявката е невалиден или изтекъл."""

class WebhookSigner:
    def __init__(
        self,
        secret: bytes,
        tolerance_seconds: int = 300,
        clock: Callable[[], float] = time.time,
    ) -> None:
        self._secret = secret
        self._tolerance = tolerance_seconds
        self._clock = clock

    def sign(self, raw_body: bytes, timestamp: int | None = None) -> tuple[str, str]:
        ts = int(self._clock()) if timestamp is None else timestamp
        signed_payload = f"{ts}.".encode("utf-8") + raw_body
        digest = hmac.new(self._secret, signed_payload, hashlib.sha256).hexdigest()
        return str(ts), f"v1={digest}"

    def verify(self, raw_body: bytes, timestamp_header: str, signature_header: str) -> None:
        try:
            ts = int(timestamp_header)
        except ValueError as exc:
            raise WebhookVerificationError("Невалиден X-Timestamp header.") from exc

        now = int(self._clock())
        if abs(now - ts) > self._tolerance:
            raise WebhookVerificationError("Webhook timestamp е извън допустимия времеви прозорец (Replay защита).")

        _, expected_sig = self.sign(raw_body, timestamp=ts)
        if not hmac.compare_digest(signature_header.strip(), expected_sig):
            raise WebhookVerificationError("Невалиден HMAC-SHA256 подпис.")

def build_problem_details(
    *,
    problem_type: str,
    title: str,
    status: int,
    detail: str,
    instance: str,
    trace_id: str | None = None,
) -> dict[str, Any]:
    """Изгражда стандартен RFC 9457 (application/problem+json) отговор."""
    body: dict[str, Any] = {
        "type": problem_type,
        "title": title,
        "status": status,
        "detail": detail,
        "instance": instance,
    }
    if trace_id:
        body["trace_id"] = trace_id
    return body
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **FastAPI + Pydantic v2:** Модерният стандарт за високопроизводителни REST API в Python с автоматична генерация на **OpenAPI 3.1** спецификация, строга валидация на типовете и вградена асинхронна поддръжка (`ASGI` / `Uvicorn`).
* **grpcio + grpcio-tools:** Официалната Python имплементация на **gRPC** и **Protocol Buffers** с поддръжка на `grpc.aio` (`asyncio`) за вътрешна микросървисна комуникация с ниска латентност.
* **Strawberry GraphQL:** Модерна, type-safe GraphQL библиотека за Python, базирана на `dataclasses` и type annotations, със защита срещу дълбоки заявки (`QueryDepthLimiter`) и `DataLoader` за елиминиране на N+1 проблема.

---

## 5. Unit Тестове (`pytest`)

```python
import pytest

def test_idempotency_processor_replays_cached_response_and_blocks_payload_mutation() -> None:
    processor = IdempotencyProcessor(ttl_seconds=60.0)
    execution_count = 0

    def charge_card(body: dict[str, object]) -> ApiResponse:
        nonlocal execution_count
        execution_count += 1
        return ApiResponse(status_code=201, body={"payment_id": "pay_101", "amount": body["amount"]})

    # 1. Първоначално изпълнение
    resp1, replayed1 = processor.execute("key-abc-123", {"amount": 100}, charge_card)
    assert resp1.status_code == 201
    assert replayed1 is False
    assert execution_count == 1

    # 2. Повторен опит след мрежов timeout със същия ключ и същото тяло -> връща кеширания отговор
    resp2, replayed2 = processor.execute("key-abc-123", {"amount": 100}, charge_card)
    assert resp2 == resp1
    assert replayed2 is True
    assert execution_count == 1  # Handler-ът НЕ се извиква втори път!

    # 3. Опит за преизползване на ключа с различна сума -> 422 Conflict
    with pytest.raises(IdempotencyConflictError):
        processor.execute("key-abc-123", {"amount": 999}, charge_card)

def test_cursor_paginator_traverses_pages_and_detects_tampering() -> None:
    paginator = CursorPaginator(signing_secret=b"super-secret-signing-key-2026")
    dataset = [
        {"id": "ord-5", "created_at": "2026-12-14T10:05:00Z"},
        {"id": "ord-4", "created_at": "2026-12-14T10:04:00Z"},
        {"id": "ord-3", "created_at": "2026-12-14T10:03:00Z"},
        {"id": "ord-2", "created_at": "2026-12-14T10:02:00Z"},
        {"id": "ord-1", "created_at": "2026-12-14T10:01:00Z"},
    ]

    page1 = paginator.paginate(dataset, limit=2)
    assert [x["id"] for x in page1.items] == ["ord-5", "ord-4"]
    assert page1.has_more is True
    assert page1.next_cursor is not None

    page2 = paginator.paginate(dataset, limit=2, cursor=page1.next_cursor)
    assert [x["id"] for x in page2.items] == ["ord-3", "ord-2"]
    assert page2.has_more is True

    page3 = paginator.paginate(dataset, limit=2, cursor=page2.next_cursor)
    assert [x["id"] for x in page3.items] == ["ord-1"]
    assert page3.has_more is False
    assert page3.next_cursor is None

    # Подправен курсор от клиента -> отхвърлен
    tampered = page1.next_cursor[:-3] + "XYZ"
    with pytest.raises(InvalidCursorError):
        paginator.paginate(dataset, limit=2, cursor=tampered)

def test_webhook_signer_verifies_valid_signature_and_blocks_replay_attacks() -> None:
    current_time = [1_700_000_000.0]
    signer = WebhookSigner(secret=b"whsec_live_secret_987654321", tolerance_seconds=300, clock=lambda: current_time[0])

    payload = b'{"event":"payment.succeeded","id":"evt_1"}'
    ts_header, sig_header = signer.sign(payload)

    # Валиден подпис в рамките на прозореца
    signer.verify(payload, ts_header, sig_header)

    # Подменено тяло -> грешка
    with pytest.raises(WebhookVerificationError):
        signer.verify(b'{"event":"payment.succeeded","id":"evt_999"}', ts_header, sig_header)

    # Replay атака след 10 минути -> грешка
    current_time[0] += 600.0
    with pytest.raises(WebhookVerificationError):
        signer.verify(payload, ts_header, sig_header)
```

---

[⬅️ Предишна](11-00-API-Design-And-Communication-Protocols.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-02-API-Design-And-Communication-Protocols-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
