[⬅️ Предишна](14-02-Observability-Distributed-Tracing-And-Telemetry-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-04-Observability-Distributed-Tracing-And-Telemetry-Java.md)

---

# 🟨 14-03. Observability, Distributed Tracing & Telemetry — JavaScript / Node.js

**Резюме:** Продукционна имплементация на ключовите шаблони за наблюдаемост и разпределено проследяване в **Node.js 20+ (ESM)**. Покрива **W3C Trace Context Parser & Propagator** (`traceparent` валидация, генериране и автоматично предаване на контекст през вградения **`AsyncLocalStorage`**), **Distributed Tracer & Structured Log Correlator** (йерархични Spans с автоматично инжектиране на `trace_id` и `span_id`), **RED Metrics & Percentile Histogram Calculator (`p50`, `p95`, `p99`)**, **SLO & Error Budget Burn-Rate Evaluator**, продукционни Node.js инструменти (**OpenTelemetry JS SDK**, **Pino**, **`prom-client`**) и изолирани **`node:test`** тестове.

---

## 1. W3C Trace Context Parser & Distributed Tracer (`AsyncLocalStorage`)

В Node.js еднонишковата event-loop архитектура изисква `AsyncLocalStorage` от вградения модул `node:async_hooks`, за да не се смесват `trace_id` и `span_id` между паралелни HTTP заявки:

```javascript
import { AsyncLocalStorage } from "node:async_hooks";
import { randomBytes } from "node:crypto";
import { performance } from "node:perf_hooks";

const TRACEPARENT_REGEX =
  /^(?<version>[0-9a-f]{2})-(?<traceId>[0-9a-f]{32})-(?<spanId>[0-9a-f]{16})-(?<flags>[0-9a-f]{2})$/;

export class TraceContext {
  constructor(traceId, spanId, traceFlags = "01", version = "00") {
    this.traceId = traceId;
    this.spanId = spanId;
    this.traceFlags = traceFlags;
    this.version = version;
    Object.freeze(this);
  }

  get isSampled() {
    return (Number.parseInt(this.traceFlags, 16) & 0x01) === 0x01;
  }

  toTraceparent() {
    return `${this.version}-${this.traceId}-${this.spanId}-${this.traceFlags}`;
  }

  static fromTraceparent(headerValue) {
    if (typeof headerValue !== "string" || !headerValue.trim()) {
      throw new Error("W3C traceparent хедърът не може да е празен.");
    }

    const normalized = headerValue.trim().toLowerCase();
    const match = TRACEPARENT_REGEX.exec(normalized);
    if (!match || !match.groups) {
      throw new Error(`Невалиден W3C traceparent формат: '${headerValue}'.`);
    }

    const { version, traceId, spanId, flags } = match.groups;
    if (version === "ff") {
      throw new Error("Невалидна версия 'ff' в W3C traceparent.");
    }
    if (traceId === "0".repeat(32) || spanId === "0".repeat(16)) {
      throw new Error("traceId и spanId не могат да бъдат изцяло нули.");
    }

    return new TraceContext(traceId, spanId, flags, version);
  }
}

const contextStorage = new AsyncLocalStorage();

export class DistributedTracer {
  constructor(serviceName) {
    this.serviceName = serviceName;
    this.completedSpans = [];
  }

  static _newTraceId() {
    return randomBytes(16).toString("hex");
  }

  static _newSpanId() {
    return randomBytes(8).toString("hex");
  }

  async withSpan(operationName, fn, options = {}) {
    const { incomingHeaders = null, attributes = {} } = options;

    let parentCtx = contextStorage.getStore() ?? null;
    if (!parentCtx && incomingHeaders) {
      const raw = incomingHeaders.traceparent ?? incomingHeaders.Traceparent;
      if (raw) {
        parentCtx = TraceContext.fromTraceparent(raw);
      }
    }

    const traceId = parentCtx ? parentCtx.traceId : DistributedTracer._newTraceId();
    const parentSpanId = parentCtx ? parentCtx.spanId : null;
    const spanId = DistributedTracer._newSpanId();
    const flags = parentCtx ? parentCtx.traceFlags : "01";

    const span = {
      serviceName: this.serviceName,
      operationName,
      traceId,
      spanId,
      parentSpanId,
      status: "OK",
      durationMs: 0,
      attributes: { ...attributes },
    };

    const startTime = performance.now();
    const activeCtx = new TraceContext(traceId, spanId, flags);

    return contextStorage.run(activeCtx, async () => {
      try {
        return await fn(span);
      } catch (err) {
        span.status = "ERROR";
        span.attributes["error.type"] = err?.name ?? "Error";
        span.attributes["error.message"] = err?.message ?? String(err);
        throw err;
      } finally {
        span.durationMs = performance.now() - startTime;
        if (flags === "01") {
          this.completedSpans.push(span);
        }
      }
    });
  }

  static injectHeaders(headers = {}) {
    const ctx = contextStorage.getStore();
    if (ctx) {
      headers.traceparent = ctx.toTraceparent();
    }
    return headers;
  }

  formatCorrelatedLog(level, message, extra = {}) {
    const ctx = contextStorage.getStore();
    return JSON.stringify({
      service: this.serviceName,
      level: level.toUpperCase(),
      message,
      trace_id: ctx?.traceId ?? null,
      span_id: ctx?.spanId ?? null,
      ...extra,
    });
  }
}
```

---

## 2. RED Metrics Recorder & Percentile Calculator (`p50`, `p95`, `p99`)

Изчислява **Rate**, **Errors** и персентили на латентността (**Duration**) за HTTP или RPC заявки:

```javascript
export class RedMetricsCollector {
  constructor() {
    this._latenciesMs = [];
    this._errorCount = 0;
  }

  record(durationMs, isError = false) {
    if (durationMs < 0) {
      throw new RangeError("Латентността не може да е отрицателна.");
    }
    this._latenciesMs.push(durationMs);
    if (isError) {
      this._errorCount += 1;
    }
  }

  static _percentile(sortedValues, p) {
    if (sortedValues.length === 0) return 0;
    const rank = Math.ceil((p / 100) * sortedValues.length) - 1;
    const idx = Math.max(0, Math.min(rank, sortedValues.length - 1));
    return sortedValues[idx];
  }

  snapshot() {
    const total = this._latenciesMs.length;
    if (total === 0) {
      return {
        totalRequests: 0,
        errorRequests: 0,
        errorRate: 0,
        p50Ms: 0,
        p95Ms: 0,
        p99Ms: 0,
      };
    }

    const ordered = [...this._latenciesMs].sort((a, b) => a - b);
    return {
      totalRequests: total,
      errorRequests: this._errorCount,
      errorRate: this._errorCount / total,
      p50Ms: RedMetricsCollector._percentile(ordered, 50),
      p95Ms: RedMetricsCollector._percentile(ordered, 95),
      p99Ms: RedMetricsCollector._percentile(ordered, 99),
    };
  }
}
```

---

## 3. SLO & Error Budget Burn-Rate Evaluator

Изчислява оставащия **Error Budget** и **Burn Rate** спрямо зададения **SLO** таргет:

```javascript
export function evaluateSlo(sloTarget, totalRequests, failedRequests) {
  if (sloTarget <= 0 || sloTarget >= 1) {
    throw new RangeError("SLO целта трябва да е между 0 и 1 (напр. 0.999).");
  }
  if (totalRequests <= 0) {
    throw new RangeError("Общият брой заявки трябва да е > 0.");
  }

  const allowedErrorRate = 1 - sloTarget;
  const observedErrorRate = failedRequests / totalRequests;
  const observedAvailability = 1 - observedErrorRate;

  const consumedRatio = observedErrorRate / allowedErrorRate;
  const remainingRatio = Math.max(0, 1 - consumedRatio);

  return {
    sloTarget,
    observedAvailability,
    errorBudgetTotal: allowedErrorRate,
    errorBudgetRemainingRatio: remainingRatio,
    burnRate: consumedRatio,
    isBudgetExhausted: observedErrorRate > allowedErrorRate,
  };
}
```

---

## 4. Продукционни Инструменти в Node.js Екосистемата

* **OpenTelemetry JS SDK (`@opentelemetry/sdk-node`, `@opentelemetry/auto-instrumentations-node`):** Автоматично инструментира `http`/`https`, **Express**, **Fastify**, **NestJS**, **`pg`**, **Redis** и **`undici`/`fetch`**, като инжектира W3C `traceparent` хедъри при всяко изходящо извикване.
* **Pino (`pino` + `@opentelemetry/instrumentation-pino`):** Изключително бърз JSON логър с минимален overhead върху event loop-а, който автоматично добавя `trace_id` и `span_id` към всеки лог запис.
* **`prom-client`:** Официалната Prometheus библиотека за Node.js за експортиране на `Counter`, `Gauge`, `Histogram` и дефолтните метрики на V8 runtime-а (GC паузи, event loop lag, heap памет).

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from "node:test";
import assert from "node:assert/strict";

describe("Observability & Distributed Tracing Patterns", () => {
  it("предава W3C traceparent през async граници и между микросървиси", async () => {
    const gateway = new DistributedTracer("api-gateway");
    const inventorySvc = new DistributedTracer("inventory-service");

    const wireHeaders = {};
    let rootTraceId;
    let rootSpanId;
    let childSpanId;

    await gateway.withSpan("HTTP GET /items", async (rootSpan) => {
      rootTraceId = rootSpan.traceId;
      rootSpanId = rootSpan.spanId;

      await new Promise((r) => setTimeout(r, 5));
      DistributedTracer.injectHeaders(wireHeaders);
      assert.ok(wireHeaders.traceparent);

      // Втори микросървис приема хедъра и създава Child Span
      await inventorySvc.withSpan(
        "ReserveStock",
        async (childSpan) => {
          childSpanId = childSpan.spanId;
          const logObj = JSON.parse(
            inventorySvc.formatCorrelatedLog("info", "Stock reserved", { sku: "SKU-99" })
          );
          assert.equal(logObj.trace_id, rootTraceId);
          assert.equal(logObj.span_id, childSpanId);
          assert.equal(childSpan.parentSpanId, rootSpanId);
        },
        { incomingHeaders: wireHeaders }
      );
    });

    assert.equal(inventorySvc.completedSpans.length, 1);
    assert.equal(inventorySvc.completedSpans[0].traceId, rootTraceId);
    assert.notEqual(rootSpanId, childSpanId);
  });

  it("хвърля грешка при невалиден W3C traceparent хедър", () => {
    assert.throws(() => {
      TraceContext.fromTraceparent("00-00000000000000000000000000000000-00f067aa0ba902b7-01");
    });

    assert.throws(() => {
      TraceContext.fromTraceparent("not-a-valid-traceparent");
    });
  });

  it("изчислява точно RED метрики и tail персентили (p50, p95, p99)", () => {
    const collector = new RedMetricsCollector();

    for (let i = 0; i < 95; i += 1) {
      collector.record(10 + (i % 10), false);
    }
    for (let i = 0; i < 4; i += 1) {
      collector.record(90, false);
    }
    collector.record(480, true);

    const snap = collector.snapshot();
    assert.equal(snap.totalRequests, 100);
    assert.equal(snap.errorRequests, 1);
    assert.ok(Math.abs(snap.errorRate - 0.01) < 1e-6);
    assert.ok(snap.p50Ms <= 20);
    assert.equal(snap.p95Ms, 90);
    assert.equal(snap.p99Ms, 480);
  });

  it("оценява правилно SLO и Error Budget Burn Rate", () => {
    const healthy = evaluateSlo(0.999, 10_000, 2);
    assert.equal(healthy.isBudgetExhausted, false);
    assert.ok(Math.abs(healthy.burnRate - 0.2) < 1e-6);
    assert.ok(Math.abs(healthy.errorBudgetRemainingRatio - 0.8) < 1e-6);

    const breached = evaluateSlo(0.999, 10_000, 30);
    assert.equal(breached.isBudgetExhausted, true);
    assert.ok(Math.abs(breached.burnRate - 3.0) < 1e-6);
    assert.equal(breached.errorBudgetRemainingRatio, 0);
  });
});
```

---

[⬅️ Предишна](14-02-Observability-Distributed-Tracing-And-Telemetry-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-04-Observability-Distributed-Tracing-And-Telemetry-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

