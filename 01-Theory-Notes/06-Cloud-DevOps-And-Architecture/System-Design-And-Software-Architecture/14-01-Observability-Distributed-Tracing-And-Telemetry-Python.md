[⬅️ Предишна](14-00-Observability-Distributed-Tracing-And-Telemetry.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-02-Observability-Distributed-Tracing-And-Telemetry-CSharp.md)

---

# 🐍 14-01. Observability, Distributed Tracing & Telemetry — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за наблюдаемост и разпределено проследяване в **Python 3.11+**. Покрива **W3C Trace Context Parser & Propagator** (`traceparent` валидация, генериране и предаване на контекст през `contextvars`), **Distributed Tracer & Structured Log Correlator** (йерархични Spans с автоматично инжектиране на `trace_id` и `span_id`), **RED Metrics & Percentile Histogram Calculator (`p50`, `p95`, `p99`)**, **SLO & Error Budget Burn-Rate Evaluator** (засичане на бързо изчерпване на бюджета за грешки), продукционни Python инструменти (**OpenTelemetry Python SDK**, **`structlog`**, **`prometheus-client`**) и изолирани **`pytest`** тестове.

---

## 1. W3C Trace Context Parser & Distributed Tracer (`contextvars`)

Имплементира стандарта **W3C `traceparent`** (`00-<trace-id>-<span-id>-<flags>`) и използва `contextvars`, за да предава автоматично текущия активен Span през асинхронни или вложени извиквания:

```python
from contextlib import contextmanager
from contextvars import ContextVar
from dataclasses import dataclass, field
import json
import math
import re
import secrets
import time
from typing import Any, Iterator

_TRACEPARENT_RE = re.compile(
    r"^(?P<version>[0-9a-f]{2})-(?P<trace_id>[0-9a-f]{32})-(?P<span_id>[0-9a-f]{16})-(?P<flags>[0-9a-f]{2})$"
)

@dataclass(frozen=True)
class TraceContext:
    trace_id: str
    span_id: str
    trace_flags: str = "01"
    version: str = "00"

    @property
    def is_sampled(self) -> bool:
        return (int(self.trace_flags, 16) & 0x01) == 0x01

    def to_traceparent(self) -> str:
        return f"{self.version}-{self.trace_id}-{self.span_id}-{self.trace_flags}"

    @classmethod
    def from_traceparent(cls, header_value: str) -> "TraceContext":
        match = _TRACEPARENT_RE.match(header_value.strip().lower())
        if not match:
            raise ValueError(f"Невалиден W3C traceparent хедър: {header_value!r}")
        if match.group("version") == "ff":
            raise ValueError("Невалидна версия 'ff' в traceparent.")
        trace_id = match.group("trace_id")
        span_id = match.group("span_id")
        if trace_id == "0" * 32 or span_id == "0" * 16:
            raise ValueError("trace_id и span_id не могат да бъдат изцяло нули.")
        return cls(
            trace_id=trace_id,
            span_id=span_id,
            trace_flags=match.group("flags"),
            version=match.group("version"),
        )

@dataclass
class Span:
    service_name: str
    operation_name: str
    trace_id: str
    span_id: str
    parent_span_id: str | None
    start_ns: int
    end_ns: int | None = None
    status: str = "OK"
    attributes: dict[str, Any] = field(default_factory=dict)

    @property
    def duration_ms(self) -> float:
        end = self.end_ns if self.end_ns is not None else time.perf_counter_ns()
        return (end - self.start_ns) / 1_000_000.0

_CURRENT_CONTEXT: ContextVar[TraceContext | None] = ContextVar("otel_current_context", default=None)

class DistributedTracer:
    def __init__(self, service_name: str) -> None:
        self.service_name = service_name
        self.completed_spans: list[Span] = []

    @staticmethod
    def _new_trace_id() -> str:
        return secrets.token_hex(16)

    @staticmethod
    def _new_span_id() -> str:
        return secrets.token_hex(8)

    @contextmanager
    def start_span(
        self,
        operation_name: str,
        incoming_headers: dict[str, str] | None = None,
        attributes: dict[str, Any] | None = None,
    ) -> Iterator[Span]:
        parent_ctx = _CURRENT_CONTEXT.get()
        if parent_ctx is None and incoming_headers:
            raw_tp = incoming_headers.get("traceparent") or incoming_headers.get("Traceparent")
            if raw_tp:
                parent_ctx = TraceContext.from_traceparent(raw_tp)

        trace_id = parent_ctx.trace_id if parent_ctx else self._new_trace_id()
        parent_span_id = parent_ctx.span_id if parent_ctx else None
        span_id = self._new_span_id()
        flags = parent_ctx.trace_flags if parent_ctx else "01"

        span = Span(
            service_name=self.service_name,
            operation_name=operation_name,
            trace_id=trace_id,
            span_id=span_id,
            parent_span_id=parent_span_id,
            start_ns=time.perf_counter_ns(),
            attributes=dict(attributes or {}),
        )
        token = _CURRENT_CONTEXT.set(TraceContext(trace_id=trace_id, span_id=span_id, trace_flags=flags))
        try:
            yield span
        except Exception as exc:
            span.status = "ERROR"
            span.attributes["error.type"] = type(exc).__name__
            span.attributes["error.message"] = str(exc)
            raise
        finally:
            span.end_ns = time.perf_counter_ns()
            _CURRENT_CONTEXT.reset(token)
            if flags == "01":
                self.completed_spans.append(span)

    @staticmethod
    def inject_headers(headers: dict[str, str]) -> dict[str, str]:
        ctx = _CURRENT_CONTEXT.get()
        if ctx is not None:
            headers["traceparent"] = ctx.to_traceparent()
        return headers

    def format_correlated_log(self, level: str, message: str, **extra: Any) -> str:
        ctx = _CURRENT_CONTEXT.get()
        record: dict[str, Any] = {
            "service": self.service_name,
            "level": level.upper(),
            "message": message,
            "trace_id": ctx.trace_id if ctx else None,
            "span_id": ctx.span_id if ctx else None,
            **extra,
        }
        return json.dumps(record, ensure_ascii=False)
```

---

## 2. RED Metrics Recorder & Percentile Calculator (`p50`, `p95`, `p99`)

Изчислява **Rate**, **Errors** и персентили на латентността (**Duration**) без да се подвежда от средно аритметично:

```python
@dataclass(frozen=True)
class RedMetricsSnapshot:
    total_requests: int
    error_requests: int
    error_rate: float
    p50_ms: float
    p95_ms: float
    p99_ms: float

class RedMetricsCollector:
    def __init__(self) -> None:
        self._latencies_ms: list[float] = []
        self._error_count = 0

    def record(self, duration_ms: float, is_error: bool = False) -> None:
        if duration_ms < 0:
            raise ValueError("Латентността не може да е отрицателна.")
        self._latencies_ms.append(duration_ms)
        if is_error:
            self._error_count += 1

    @staticmethod
    def _percentile(sorted_values: list[float], p: float) -> float:
        if not sorted_values:
            return 0.0
        rank = math.ceil((p / 100.0) * len(sorted_values)) - 1
        idx = max(0, min(rank, len(sorted_values) - 1))
        return sorted_values[idx]

    def snapshot(self) -> RedMetricsSnapshot:
        total = len(self._latencies_ms)
        if total == 0:
            return RedMetricsSnapshot(0, 0, 0.0, 0.0, 0.0, 0.0)
        ordered = sorted(self._latencies_ms)
        return RedMetricsSnapshot(
            total_requests=total,
            error_requests=self._error_count,
            error_rate=self._error_count / total,
            p50_ms=self._percentile(ordered, 50.0),
            p95_ms=self._percentile(ordered, 95.0),
            p99_ms=self._percentile(ordered, 99.0),
        )
```

---

## 3. SLO & Error Budget Burn-Rate Evaluator

Изчислява оставащия **Error Budget** и **Burn Rate** (скоростта на изгаряне на бюджета спрямо 30-дневния прозорец, използвана за Multi-Window Multi-Burn-Rate аларми по Google SRE книгата):

```python
@dataclass(frozen=True)
class SloEvaluation:
    slo_target: float
    observed_availability: float
    error_budget_total: float
    error_budget_remaining_ratio: float
    burn_rate: float
    is_budget_exhausted: bool

def evaluate_slo(slo_target: float, total_requests: int, failed_requests: int) -> SloEvaluation:
    if not (0.0 < slo_target < 1.0):
        raise ValueError("SLO целта трябва да е между 0 и 1 (напр. 0.999).")
    if total_requests <= 0:
        raise ValueError("Общият брой заявки трябва да е > 0.")

    allowed_error_rate = 1.0 - slo_target
    observed_error_rate = failed_requests / total_requests
    observed_availability = 1.0 - observed_error_rate

    consumed_ratio = observed_error_rate / allowed_error_rate
    remaining_ratio = max(0.0, 1.0 - consumed_ratio)

    return SloEvaluation(
        slo_target=slo_target,
        observed_availability=observed_availability,
        error_budget_total=allowed_error_rate,
        error_budget_remaining_ratio=remaining_ratio,
        burn_rate=consumed_ratio,
        is_budget_exhausted=observed_error_rate > allowed_error_rate,
    )
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **OpenTelemetry Python SDK (`opentelemetry-api`, `opentelemetry-sdk`, `opentelemetry-exporter-otlp`):** Официалната имплементация на CNCF стандарта с автоматична инструментация (`opentelemetry-instrument`) за **FastAPI**, **Flask**, **Django**, **SQLAlchemy**, **`httpx`** и **Kafka**.
* **`structlog`:** Високопроизводителна библиотека за структурирано JSON логване с процесори, които автоматично извличат `trace_id` и `span_id` от активния OpenTelemetry контекст.
* **`prometheus-client`:** Официалният клиент за експортиране на `/metrics` endpoint с поддръжка на `Counter`, `Gauge`, `Histogram` с дефинирани latency buckets и OpenMetrics **Exemplars**.

---

## 5. Unit Тестове (`pytest`)

```python
import json
import pytest

def test_w3c_traceparent_parsing_and_cross_service_propagation() -> None:
    gateway = DistributedTracer("api-gateway")
    order_svc = DistributedTracer("order-service")

    wire_headers: dict[str, str] = {}
    with gateway.start_span("HTTP POST /orders") as root_span:
        gateway.inject_headers(wire_headers)
        assert "traceparent" in wire_headers

        # Вторият микросървис приема хедъра по мрежата и създава Child Span
        with order_svc.start_span("CreateOrder", incoming_headers=wire_headers) as child_span:
            log_json = json.loads(order_svc.format_correlated_log("info", "Order validated", order_id="o-77"))
            assert log_json["trace_id"] == root_span.trace_id
            assert log_json["span_id"] == child_span.span_id

    assert child_span.trace_id == root_span.trace_id
    assert child_span.parent_span_id == root_span.span_id
    assert child_span.span_id != root_span.span_id

def test_invalid_traceparent_raises_value_error() -> None:
    with pytest.raises(ValueError):
        TraceContext.from_traceparent("00-00000000000000000000000000000000-00f067aa0ba902b7-01")

    with pytest.raises(ValueError):
        TraceContext.from_traceparent("invalid-header-format")

def test_red_metrics_calculates_tail_latencies_accurately() -> None:
    collector = RedMetricsCollector()
    # 95 бързи заявки (10..20 ms), 4 средни (80 ms), 1 много бавна опашка (500 ms)
    for i in range(95):
        collector.record(10.0 + (i % 10), is_error=False)
    for _ in range(4):
        collector.record(80.0, is_error=False)
    collector.record(500.0, is_error=True)

    snap = collector.snapshot()
    assert snap.total_requests == 100
    assert snap.error_requests == 1
    assert snap.error_rate == pytest.approx(0.01)
    assert snap.p50_ms <= 20.0
    assert snap.p95_ms == 80.0
    assert snap.p99_ms == 500.0

def test_slo_and_error_budget_burn_rate_evaluation() -> None:
    # SLO = 99.9% -> позволени 0.1% грешки (10 на 10 000 заявки)
    healthy = evaluate_slo(slo_target=0.999, total_requests=10_000, failed_requests=4)
    assert healthy.is_budget_exhausted is False
    assert healthy.burn_rate == pytest.approx(0.4)
    assert healthy.error_budget_remaining_ratio == pytest.approx(0.6)

    # 25 грешки на 10 000 заявки -> Burn Rate = 2.5x, бюджетът е изчерпан
    breached = evaluate_slo(slo_target=0.999, total_requests=10_000, failed_requests=25)
    assert breached.is_budget_exhausted is True
    assert breached.burn_rate == pytest.approx(2.5)
    assert breached.error_budget_remaining_ratio == 0.0
```

---

[⬅️ Предишна](14-00-Observability-Distributed-Tracing-And-Telemetry.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-02-Observability-Distributed-Tracing-And-Telemetry-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

