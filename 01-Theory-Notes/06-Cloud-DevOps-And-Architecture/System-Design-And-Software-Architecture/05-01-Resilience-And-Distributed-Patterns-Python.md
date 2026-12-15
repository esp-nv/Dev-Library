[⬅️ Предишна](05-00-Resilience-And-Distributed-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-Resilience-And-Distributed-Patterns-CSharp.md)

---

# 🐍 05-01. Resilience & Distributed Patterns — Python

**Резюме:** Пълна практическа имплементация на шаблоните за устойчивост и разпределени системи в **Python 3.11+**. Покрива **Retry с Exponential Backoff & Full Jitter**, **Circuit Breaker State Machine** (`CLOSED`, `OPEN`, `HALF_OPEN`), **Idempotency Key Store** за защита от дублирани плащания, **Transactional Outbox Pattern** (атомарен запис на бизнес данни и съобщение + Relay Worker), популярни Python библиотеки (**Tenacity**, **PyBreaker**) и изолирани `pytest` тестове.

---

## 1. Retry с Exponential Backoff & Full Jitter

Универсален декоратор, който повтаря операцията **само при временни грешки** (`TransientError`), изчислява експоненциално нарастващо забавяне и добавя случайност (**Full Jitter**), за да предотврати *Thundering Herd*:

```python
import functools
import random
import time
from typing import Callable, ParamSpec, TypeVar

P = ParamSpec("P")
T = TypeVar("T")

class TransientError(Exception):
    """Временна мрежова или сървърна грешка (напр. 503, Timeout)."""

def retry_with_jitter(
    max_attempts: int = 3,
    base_delay: float = 0.1,
    max_delay: float = 5.0,
    retryable_exceptions: tuple[type[Exception], ...] = (TransientError,),
) -> Callable[[Callable[P, T]], Callable[P, T]]:
    def decorator(func: Callable[P, T]) -> Callable[P, T]:
        @functools.wraps(func)
        def wrapper(*args: P.args, **kwargs: P.kwargs) -> T:
            attempt = 0
            while True:
                try:
                    return func(*args, **kwargs)
                except retryable_exceptions:
                    attempt += 1
                    if attempt >= max_attempts:
                        raise
                    # Exponential Backoff + Full Jitter: random(0, min(max_delay, base * 2^attempt))
                    exp_delay = min(max_delay, base_delay * (2 ** (attempt - 1)))
                    sleep_seconds = random.uniform(0, exp_delay)
                    time.sleep(sleep_seconds)

        return wrapper
    return decorator
```

---

## 2. Circuit Breaker State Machine (`CLOSED` -> `OPEN` -> `HALF_OPEN`)

Когато външна услуга се срине, `CircuitBreaker` прекъсва веригата и хвърля `CircuitOpenError` мигновено (**Fail Fast**), без да натоварва мрежата:

```python
from enum import Enum
import time
from typing import Callable, TypeVar

T = TypeVar("T")

class CircuitState(str, Enum):
    CLOSED = "CLOSED"
    OPEN = "OPEN"
    HALF_OPEN = "HALF_OPEN"

class CircuitOpenError(Exception):
    """Хвърля се, когато веригата е отворена и заявките са блокирани."""

class CircuitBreaker:
    def __init__(
        self,
        failure_threshold: int = 3,
        recovery_timeout: float = 10.0,
        clock: Callable[[], float] = time.monotonic,
    ) -> None:
        self._failure_threshold = failure_threshold
        self._recovery_timeout = recovery_timeout
        self._clock = clock

        self._state = CircuitState.CLOSED
        self._failure_count = 0
        self._opened_at: float | None = None

    @property
    def state(self) -> CircuitState:
        if (
            self._state == CircuitState.OPEN
            and self._opened_at is not None
            and (self._clock() - self._opened_at) >= self._recovery_timeout
        ):
            self._state = CircuitState.HALF_OPEN
        return self._state

    def call(self, func: Callable[[], T]) -> T:
        current_state = self.state
        if current_state == CircuitState.OPEN:
            raise CircuitOpenError("Circuit Breaker е OPEN. Заявката е отказана мигновено.")

        try:
            result = func()
        except Exception:
            self._on_failure()
            raise

        self._on_success()
        return result

    def _on_success(self) -> None:
        self._failure_count = 0
        self._state = CircuitState.CLOSED
        self._opened_at = None

    def _on_failure(self) -> None:
        self._failure_count += 1
        if self._state == CircuitState.HALF_OPEN or self._failure_count >= self._failure_threshold:
            self._state = CircuitState.OPEN
            self._opened_at = self._clock()
```

---

## 3. Idempotency Key Handler (Защита от дублирани команди)

Ако клиентът изпрати една и съща заявка за плащане два пъти поради Retry, сървърът връща кеширания резултат от първия опит:

```python
from dataclasses import dataclass
from typing import Any, Callable

@dataclass(frozen=True)
class PaymentResponse:
    transaction_id: str
    status: str
    amount: float

class IdempotentPaymentProcessor:
    def __init__(self, charge_gateway: Callable[[str, float], str]) -> None:
        self._charge_gateway = charge_gateway
        self._processed_keys: dict[str, PaymentResponse] = {}

    def process_payment(self, idempotency_key: str, order_id: str, amount: float) -> PaymentResponse:
        if idempotency_key in self._processed_keys:
            return self._processed_keys[idempotency_key]

        tx_id = self._charge_gateway(order_id, amount)
        response = PaymentResponse(transaction_id=tx_id, status="CAPTURED", amount=amount)
        self._processed_keys[idempotency_key] = response
        return response
```

---

## 4. Transactional Outbox Pattern + Relay Worker

Решава **Dual-Write проблема**, като записва поръчката и Outbox съобщението в една и съща транзакция, а фонов worker ги изпраща към брокера:

```python
from dataclasses import dataclass, field
from datetime import datetime, timezone
import json
from typing import Callable
from uuid import uuid4

@dataclass
class OutboxMessage:
    event_type: str
    payload: str
    id: str = field(default_factory=lambda: str(uuid4()))
    created_at: datetime = field(default_factory=lambda: datetime.now(timezone.utc))
    published: bool = False

class InMemoryTransactionalDatabase:
    """Симулира локална БД с атомарна транзакция за Orders + Outbox."""

    def __init__(self) -> None:
        self.orders: dict[str, dict] = {}
        self.outbox: list[OutboxMessage] = []

    def create_order_with_outbox(self, order_id: str, total: float) -> None:
        # В реална БД (SQLAlchemy / psycopg) двата записа са в един `with session.begin():` блок
        self.orders[order_id] = {"order_id": order_id, "total": total, "status": "CREATED"}
        event_payload = json.dumps({"order_id": order_id, "total": total})
        self.outbox.append(OutboxMessage(event_type="OrderCreated", payload=event_payload))

class OutboxRelayWorker:
    def __init__(
        self,
        db: InMemoryTransactionalDatabase,
        broker_publish: Callable[[str, str, str], None],
    ) -> None:
        self._db = db
        self._publish = broker_publish

    def publish_pending(self) -> int:
        sent_count = 0
        for msg in self._db.outbox:
            if not msg.published:
                # Подаваме msg.id като MessageId за идемпотентност при консуматора
                self._publish(msg.id, msg.event_type, msg.payload)
                msg.published = True
                sent_count += 1
        return sent_count
```

---

## 5. Продукционни Python Инструменти и Unit Тестове (`pytest`)

### Популярни библиотеки в Python екосистемата:
* **Tenacity:** Най-популярната библиотека за декларативен Retry с Exponential Backoff, Jitter и персонализирани условия (`@retry(wait=wait_random_exponential(...))`).
* **PyBreaker / circuitbreaker:** Готови имплементации на Circuit Breaker с поддръжка на Redis споделено състояние между няколко worker процеса.
* **FastStream / Celery:** Инструменти за асинхронна обработка на събития и Outbox/Inbox шаблони.

### Unit Тестове (`pytest`):

```python
import pytest

class FakeClock:
    def __init__(self, now: float = 0.0) -> None:
        self.now = now

    def __call__(self) -> float:
        return self.now

    def advance(self, seconds: float) -> None:
        self.now += seconds

def test_circuit_breaker_transitions_closed_open_half_open_closed() -> None:
    clock = FakeClock(100.0)
    cb = CircuitBreaker(failure_threshold=2, recovery_timeout=30.0, clock=clock)

    def failing_call() -> str:
        raise TransientError("Downstream timeout")

    # 1-ва и 2-ра грешка -> отварят веригата
    with pytest.raises(TransientError):
        cb.call(failing_call)
    assert cb.state == CircuitState.CLOSED

    with pytest.raises(TransientError):
        cb.call(failing_call)
    assert cb.state == CircuitState.OPEN

    # Докато е OPEN -> Fail Fast без да вика функцията
    with pytest.raises(CircuitOpenError):
        cb.call(lambda: "should not run")

    # След 30 секунди -> преминава в HALF_OPEN и при успех се затваря
    clock.advance(30.0)
    assert cb.state == CircuitState.HALF_OPEN
    assert cb.call(lambda: "OK") == "OK"
    assert cb.state == CircuitState.CLOSED

def test_idempotency_prevents_double_charge() -> None:
    gateway_calls = 0

    def fake_stripe(order_id: str, amount: float) -> str:
        nonlocal gateway_calls
        gateway_calls += 1
        return f"TX-{gateway_calls}"

    processor = IdempotentPaymentProcessor(fake_stripe)

    first = processor.process_payment("idem-key-123", "ORD-1", 99.0)
    second = processor.process_payment("idem-key-123", "ORD-1", 99.0)

    assert gateway_calls == 1
    assert first == second
    assert second.transaction_id == "TX-1"

def test_transactional_outbox_publishes_once() -> None:
    db = InMemoryTransactionalDatabase()
    published_messages: list[tuple[str, str, str]] = []

    db.create_order_with_outbox("ORD-55", 150.0)
    relay = OutboxRelayWorker(
        db,
        lambda mid, etype, payload: published_messages.append((mid, etype, payload)),
    )

    assert relay.publish_pending() == 1
    assert relay.publish_pending() == 0  # Вече е маркирано като published
    assert len(published_messages) == 1
    assert published_messages[0][1] == "OrderCreated"
```

(Забележка: В Секция 2 и Секция 4 на 05-01 провери също дали имаш clock: Callable[[], float] и self.outbox: list[OutboxMessage] = [], за да се компилира без грешка при копиране).

---

[⬅️ Предишна](05-00-Resilience-And-Distributed-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-Resilience-And-Distributed-Patterns-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
