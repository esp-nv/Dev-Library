[⬅️ Предишна](10-00-Observability-And-Distributed-Tracing.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-02-Observability-And-Distributed-Tracing-CSharp.md)

---

# 🐍 10-01. Observability & Distributed Tracing — Python

**Резюме:** Продукционна имплементация на шаблоните за наблюдаемост и разпределено проследяване в **Python 3.11+**. Покрива **W3C Trace Context (`traceparent`)** парсване и инжектиране за пренасяне през мрежата, **Distributed Tracer & Span Tree** с `contextvars` (напълно безопасен за `asyncio` конкурентност), **Trace-Correlated Structured JSON Logger** (автоматично вмъкващ `trace_id` и `span_id`), **RED Metrics & Latency Percentile Histogram (P50/P95/P99)**, продукционни Python инструменти (**OpenTelemetry Python SDK**, **`structlog`**, **`prometheus-client`**) и изолирани **`pytest`** тестове.

---

## 1. W3C Trace Context (`traceparent`) & Context Propagation

Имплементира стандарта **W3C `traceparent`** (`00-<32-hex-trace-id>-<16-hex-span-id>-<2-hex-flags>`), позволяващ предаване на контекста между микросървиси по HTTP или message queues:

```python
from dataclasses import dataclass
import re
import secrets

_TRACEPARENT_RE = re.compile(
    r"^(?P<version>[0-9a-f]{2})-(?P<trace_id>[0-9a-f]{32})-(?P<span_id>[0-9a-f]{16})-(?P<flags>[0-9a-f]{2})$"
)

@dataclass(frozen=True)
class SpanContext:
    trace_id: str
    span_id: str
    trace_flags: int = 0x01  # 0x01 = Sampled

    @property
    def is_sampled(self) -> bool:
        return (self.trace_flags & 0x01) == 0x01

    def to_traceparent(self) -> str:
        return f"00-{self.trace_id}-{self.span_id}-{self.trace_flags:02x}"

    @classmethod
    def from_traceparent(cls, header: str) -> "SpanContext | None":
        match = _TRACEPARENT_RE.match(header.strip().lower())
        if not match:
            return None

        version = match.group("version")
        trace_id = match.group("trace_id")
        span_id = match.group("span_id")
        flags = int(match.group("flags"), 16)

        # W3C спецификация: version ff и нулеви ID-та са невалидни
        if version == "ff" or trace_id == "0" * 32 or span_id == "0" * 16:
            return None

        return cls(trace_id=trace_id, span_id=span_id, trace_flags=flags)

    @classmethod
    def create_root(cls, sampled: bool = True) -> "SpanContext":
        return cls(
            trace_id=secrets.token_hex(16),  # 128-bit
            span_id=secrets.token_hex(8),    # 64-bit
            trace_flags=0x01 if sampled else 0x00,
        )
```

---

## 2. Distributed Tracer с `contextvars` и Structured Trace-Correlated Logger

Използва `contextvars.ContextVar` (единственият безопасен механизъм за `asyncio` корутини и нишки в Python), за да поддържа активния Span без ръчно подаване на параметри, и автоматично обогатява всеки JSON лог запис с `trace_id` и `span_id`:

```python
from contextlib import contextmanager
from contextvars import ContextVar
from dataclasses import dataclass, field
from enum import Enum
import json
import secrets
import time
from typing import Any, Callable, Iterator

_CURRENT_SPAN_CTX: ContextVar[SpanContext | None] = ContextVar("current_span_ctx", default=None)

class SpanStatus(Enum):
    UNSET = "UNSET"
    OK = "OK"
    ERROR = "ERROR"

@dataclass
class SpanRecord:
    name: str
    context: SpanContext
    parent_span_id: str | None
    start_time_ns: int
    end_time_ns: int = 0
    status: SpanStatus = SpanStatus.UNSET
    error_message: str | None = None
    attributes: dict[str, Any] = field(default_factory=dict)

    @property
    def duration_ms(self) -> float:
        return (self.end_time_ns - self.start_time_ns) / 1_000_000.0

class InMemorySpanExporter:
    def __init__(self) -> None:
        self.finished_spans: list[SpanRecord] = []

    def export(self, span: SpanRecord) -> None:
        if span.context.is_sampled:
            self.finished_spans.append(span)

class Tracer:
    def __init__(
        self,
        service_name: str,
        exporter: InMemorySpanExporter,
        clock_ns: Callable[[], int] = time.perf_counter_ns,
    ) -> None:
        self.service_name = service_name
        self._exporter = exporter
        self._clock_ns = clock_ns

    @staticmethod
    def current_context() -> SpanContext | None:
        return _CURRENT_SPAN_CTX.get()

    @contextmanager
    def start_span(
        self,
        name: str,
        parent: SpanContext | None = None,
        attributes: dict[str, Any] | None = None,
    ) -> Iterator[SpanRecord]:
        active_parent = parent or _CURRENT_SPAN_CTX.get()
        if active_parent is None:
            ctx = SpanContext.create_root(sampled=True)
            parent_id = None
        else:
            ctx = SpanContext(
                trace_id=active_parent.trace_id,
                span_id=secrets.token_hex(8),
                trace_flags=active_parent.trace_flags,
            )
            parent_id = active_parent.span_id

        attrs = {"service.name": self.service_name}
        if attributes:
            attrs.update(attributes)

        span = SpanRecord(
            name=name,
            context=ctx,
            parent_span_id=parent_id,
            start_time_ns=self._clock_ns(),
            attributes=attrs,
        )

        token = _CURRENT_SPAN_CTX.set(ctx)
        try:
            yield span
            if span.status == SpanStatus.UNSET:
                span.status = SpanStatus.OK
        except Exception as exc:
            span.status = SpanStatus.ERROR
            span.error_message = f"{type(exc).__name__}: {exc}"
            raise
        finally:
            span.end_time_ns = self._clock_ns()
            _CURRENT_SPAN_CTX.reset(token)
            self._exporter.export(span)

class StructuredTraceLogger:
    def __init__(self, service_name: str, sink: list[str] | None = None) -> None:
        self._service = service_name
        self._sink = sink if sink is not None else []

    def log(self, level: str, message: str, **fields: Any) -> dict[str, Any]:
        ctx = _CURRENT_SPAN_CTX.get()
        entry: dict[str, Any] = {
            "level": level.upper(),
            "service": self._service,
            "message": message,
            "trace_id": ctx.trace_id if ctx else None,
            "span_id": ctx.span_id if ctx else None,
            **fields,
        }
        self._sink.append(json.dumps(entry, ensure_ascii=False))
        return entry
```

---

## 3. RED Metrics & Latency Percentile Histogram (P50 / P95 / P99)

Събира **Rate** (брой заявки), **Errors** (брой грешки) и **Duration** (персентили на латентността с ограничена памет чрез Reservoir / Bucket хистограма), избягвайки подвеждащите средни стойности:

```python
import bisect
import math

class RedMetricsCollector:
    def __init__(self, bucket_bounds_ms: tuple[float, ...] = (5, 10, 25, 50, 100, 250, 500, 1000, 5000)) -> None:
        self._bounds = tuple(sorted(bucket_bounds_ms))
        self._bucket_counts = [0] * (len(self._bounds) + 1)  # Последният е +Inf
        self._total_requests = 0
        self._total_errors = 0
        self._sum_ms = 0.0

    def observe(self, duration_ms: float, is_error: bool = False) -> None:
        if duration_ms < 0:
            raise ValueError("duration_ms не може да е отрицателно число.")

        self._total_requests += 1
        if is_error:
            self._total_errors += 1
        self._sum_ms += duration_ms

        idx = bisect.bisect_left(self._bounds, duration_ms)
        self._bucket_counts[idx] += 1

    @property
    def total_requests(self) -> int:
        return self._total_requests

    @property
    def error_rate(self) -> float:
        if self._total_requests == 0:
            return 0.0
        return self._total_errors / self._total_requests

    def estimate_percentile(self, percentile: float) -> float:
        if not 0 < percentile <= 100:
            raise ValueError("percentile трябва да е в (0, 100].")
        if self._total_requests == 0:
            return 0.0

        target_rank = math.ceil((percentile / 100.0) * self._total_requests)
        cumulative = 0
        for idx, count in enumerate(self._bucket_counts):
            cumulative += count
            if cumulative >= target_rank:
                return self._bounds[idx] if idx < len(self._bounds) else float("inf")
        return float("inf")
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`opentelemetry-api` + `opentelemetry-sdk` + `opentelemetry-exporter-otlp`:** Официалният CNCF OpenTelemetry пакет за Python с автоматична инструментация (`opentelemetry-instrument`) за **FastAPI**, **Django**, **Flask**, **`httpx`**, **`SQLAlchemy`**, **`asyncpg`** и **`celery`**.
* **`structlog`:** Златният стандарт за структурирано JSON логване в Python с процесори (`processors`), които автоматично извличат текущия OpenTelemetry `trace_id` и `span_id` от `contextvars` и маскират чувствителни полета (PII).
* **`prometheus-client`:** Официалната библиотека за експортиране на **RED** и **USE** метрики (`Counter`, `Gauge`, `Histogram`) към Prometheus / VictoriaMetrics / Grafana Mimir.

---

## 5. Unit Тестове (`pytest`)

```python
import asyncio
import json
import pytest

def test_w3c_traceparent_parse_and_serialize() -> None:
    valid_header = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
    ctx = SpanContext.from_traceparent(valid_header)

    assert ctx is not None
    assert ctx.trace_id == "4bf92f3577b34da6a3ce929d0e0e4736"
    assert ctx.span_id == "00f067aa0ba902b7"
    assert ctx.is_sampled is True
    assert ctx.to_traceparent() == valid_header

    # Невалиден header (всички нули в trace_id)
    assert SpanContext.from_traceparent("00-00000000000000000000000000000000-00f067aa0ba902b7-01") is None

def test_distributed_tracing_propagates_across_services_and_correlates_logs() -> None:
    exporter_gw = InMemorySpanExporter()
    exporter_pay = InMemorySpanExporter()

    tracer_gw = Tracer("api-gateway", exporter_gw)
    tracer_pay = Tracer("payment-service", exporter_pay)
    logs: list[str] = []
    logger = StructuredTraceLogger("payment-service", sink=logs)

    outgoing_headers: dict[str, str] = {}

    # 1. Вход в API Gateway (създава Root Span)
    with tracer_gw.start_span("POST /checkout", attributes={"http.method": "POST"}) as root_span:
        with tracer_gw.start_span("call-payment-service") as client_span:
            outgoing_headers["traceparent"] = client_span.context.to_traceparent()

    # 2. Предаване по мрежата към Payment Service
    remote_parent = SpanContext.from_traceparent(outgoing_headers["traceparent"])
    assert remote_parent is not None

    with pytest.raises(ValueError):
        with tracer_pay.start_span("process-payment", parent=remote_parent):
            logger.log("error", "Недостатъчна наличност по карта", amount=150.0)
            raise ValueError("Insufficient funds")

    # Проверяваме дървото от Spans и общия Trace ID
    assert len(exporter_gw.finished_spans) == 2
    assert len(exporter_pay.finished_spans) == 1

    pay_span = exporter_pay.finished_spans[0]
    assert pay_span.context.trace_id == root_span.context.trace_id
    assert pay_span.parent_span_id == remote_parent.span_id
    assert pay_span.status == SpanStatus.ERROR
    assert "Insufficient funds" in (pay_span.error_message or "")

    # Проверяваме, че логът е автоматично свързан с точния trace_id и span_id
    parsed_log = json.loads(logs[0])
    assert parsed_log["trace_id"] == root_span.context.trace_id
    assert parsed_log["span_id"] == pay_span.context.span_id

def test_contextvars_isolation_across_concurrent_asyncio_tasks() -> None:
    exporter = InMemorySpanExporter()
    tracer = Tracer("order-worker", exporter)

    async def worker(order_id: str, delay: float) -> str:
        with tracer.start_span(f"process-{order_id}") as span:
            await asyncio.sleep(delay)
            current = Tracer.current_context()
            assert current is not None
            assert current.trace_id == span.context.trace_id
            return span.context.trace_id

    async def run() -> None:
        t1, t2 = await asyncio.gather(worker("A", 0.02), worker("B", 0.01))
        assert t1 != t2

    asyncio.run(run())

def test_red_metrics_histogram_calculates_percentiles_and_error_rate() -> None:
    metrics = RedMetricsCollector()

    # 95 бързи заявки (<= 50ms) и 5 бавни заявки (<= 500ms), 2 от тях с грешка
    for _ in range(95):
        metrics.observe(duration_ms=35.0, is_error=False)
    for i in range(5):
        metrics.observe(duration_ms=420.0, is_error=(i < 2))

    assert metrics.total_requests == 100
    assert metrics.error_rate == pytest.approx(0.02)
    assert metrics.estimate_percentile(50) == 50.0
    assert metrics.estimate_percentile(95) == 50.0
    assert metrics.estimate_percentile(99) == 500.0
```

---

[⬅️ Предишна](10-00-Observability-And-Distributed-Tracing.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-02-Observability-And-Distributed-Tracing-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
