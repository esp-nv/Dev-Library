[⬅️ Предишна](10-02-Observability-And-Distributed-Tracing-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-04-Observability-And-Distributed-Tracing-Java.md)

---

# 🟨 10-03. Observability & Distributed Tracing — TypeScript / Node.js 20+

**Резюме:** Продукционна имплементация на шаблоните за наблюдаемост и разпределено проследяване в **TypeScript / Node.js 20+**. Покрива **W3C Trace Context (`traceparent`)** парсване и инжектиране, **Distributed Tracer & Span Tree** с вградения в Node.js **`AsyncLocalStorage`** (гарантиращ пълна изолация на контекста между паралелни `async`/`await` заявки в Event Loop-а), **Trace-Correlated Structured JSON Logger**, **RED Metrics & Latency Percentile Histogram (P50/P95/P99)**, продукционни Node.js инструменти (**`@opentelemetry/sdk-node`**, **`pino`**, **`prom-client`**) и изолирани **`node:test`** тестове.

---

## 1. W3C Trace Context (`traceparent`) & Context Propagation

Имплементира стандарта **W3C `traceparent`** (`00-<32-hex-trace-id>-<16-hex-span-id>-<2-hex-flags>`), позволяващ предаване на контекста между микросървиси по HTTP headers или message brokers:

```typescript
import { randomBytes } from "node:crypto";

const TRACEPARENT_REGEX =
  /^(?<version>[0-9a-f]{2})-(?<traceId>[0-9a-f]{32})-(?<spanId>[0-9a-f]{16})-(?<flags>[0-9a-f]{2})$/;

export interface SpanContext {
  readonly traceId: string;
  readonly spanId: string;
  readonly traceFlags: number; // 0x01 = Sampled
}

export function isSampled(ctx: SpanContext): boolean {
  return (ctx.traceFlags & 0x01) === 0x01;
}

export function formatTraceparent(ctx: SpanContext): string {
  const flagsHex = ctx.traceFlags.toString(16).padStart(2, "0");
  return `00-${ctx.traceId}-${ctx.spanId}-${flagsHex}`;
}

export function parseTraceparent(header: string): SpanContext | null {
  const match = TRACEPARENT_REGEX.exec(header.trim().toLowerCase());
  if (!match?.groups) {
    return null;
  }

  const { version, traceId, spanId, flags } = match.groups;
  if (
    version === "ff" ||
    traceId === "0".repeat(32) ||
    spanId === "0".repeat(16)
  ) {
    return null;
  }

  return {
    traceId,
    spanId,
    traceFlags: Number.parseInt(flags, 16),
  };
}

export function createRootContext(sampled = true): SpanContext {
  return {
    traceId: randomBytes(16).toString("hex"), // 128-bit
    spanId: randomBytes(8).toString("hex"),   // 64-bit
    traceFlags: sampled ? 0x01 : 0x00,
  };
}
```

---

## 2. Distributed Tracer с `AsyncLocalStorage` и Structured Trace-Correlated Logger

Използва **`AsyncLocalStorage`** от `node:async_hooks`, за да пази активния Span изолиран за всяка асинхронна заявка в Node.js Event Loop-а, и автоматично вмъква `trace_id` и `span_id` във всеки JSON лог запис:

```typescript
import { AsyncLocalStorage } from "node:async_hooks";
import { randomBytes } from "node:crypto";

export enum SpanStatus {
  UNSET = "UNSET",
  OK = "OK",
  ERROR = "ERROR",
}

export interface SpanRecord {
  readonly name: string;
  readonly context: SpanContext;
  readonly parentSpanId: string | null;
  readonly startTimeNs: bigint;
  endTimeNs: bigint;
  status: SpanStatus;
  errorMessage?: string;
  readonly attributes: Record<string, unknown>;
}

export class InMemorySpanExporter {
  readonly finishedSpans: SpanRecord[] = [];

  export(span: SpanRecord): void {
    if (isSampled(span.context)) {
      this.finishedSpans.push(span);
    }
  }
}

const spanStorage = new AsyncLocalStorage<SpanContext>();

export class Tracer {
  readonly serviceName: string;
  private readonly exporter: InMemorySpanExporter;
  private readonly clockNs: () => bigint;

  constructor(
    serviceName: string,
    exporter: InMemorySpanExporter,
    clockNs: () => bigint = () => process.hrtime.bigint()
  ) {
    this.serviceName = serviceName;
    this.exporter = exporter;
    this.clockNs = clockNs;
  }

  static currentContext(): SpanContext | undefined {
    return spanStorage.getStore();
  }

  async withSpan<T>(
    name: string,
    fn: (span: SpanRecord) => Promise<T> | T,
    options?: {
      parent?: SpanContext | null;
      attributes?: Record<string, unknown>;
    }
  ): Promise<T> {
    const activeParent = options?.parent ?? spanStorage.getStore() ?? null;
    const context: SpanContext =
      activeParent === null
        ? createRootContext(true)
        : {
            traceId: activeParent.traceId,
            spanId: randomBytes(8).toString("hex"),
            traceFlags: activeParent.traceFlags,
          };

    const span: SpanRecord = {
      name,
      context,
      parentSpanId: activeParent?.spanId ?? null,
      startTimeNs: this.clockNs(),
      endTimeNs: 0n,
      status: SpanStatus.UNSET,
      attributes: {
        "service.name": this.serviceName,
        ...(options?.attributes ?? {}),
      },
    };

    return spanStorage.run(context, async () => {
      try {
        const result = await fn(span);
        if (span.status === SpanStatus.UNSET) {
          span.status = SpanStatus.OK;
        }
        return result;
      } catch (err) {
        span.status = SpanStatus.ERROR;
        span.errorMessage = err instanceof Error ? `${err.name}: ${err.message}` : String(err);
        throw err;
      } finally {
        span.endTimeNs = this.clockNs();
        this.exporter.export(span);
      }
    });
  }
}

export class StructuredTraceLogger {
  private readonly serviceName: string;
  private readonly sink: string[];

  constructor(serviceName: string, sink: string[] = []) {
    this.serviceName = serviceName;
    this.sink = sink;
  }

  get entries(): readonly string[] {
    return this.sink;
  }

  log(level: string, message: string, fields: Record<string, unknown> = {}): void {
    const ctx = Tracer.currentContext();
    const record = {
      timestamp: new Date().toISOString(),
      level: level.toUpperCase(),
      service: this.serviceName,
      message,
      trace_id: ctx?.traceId ?? null,
      span_id: ctx?.spanId ?? null,
      ...fields,
    };
    this.sink.push(JSON.stringify(record));
  }
}
```

---

## 3. RED Metrics & Latency Percentile Histogram (P50 / P95 / P99)

Събира **Rate**, **Errors** и **Duration** с фиксирани хистограмни кофи (O(1) памет независимо от броя заявки):

```typescript
export class RedMetricsCollector {
  private readonly bounds: readonly number[];
  private readonly bucketCounts: number[];
  private totalRequestsCount = 0;
  private totalErrorsCount = 0;

  constructor(bucketBoundsMs: readonly number[] =) {
    this.bounds = [...bucketBoundsMs].sort((a, b) => a - b);
    this.bucketCounts = new Array<number>(this.bounds.length + 1).fill(0);
  }

  observe(durationMs: number, isError = false): void {
    if (durationMs < 0) {
      throw new RangeError("durationMs не може да е отрицателно число.");
    }
    this.totalRequestsCount += 1;
    if (isError) {
      this.totalErrorsCount += 1;
    }

    let idx = this.bounds.findIndex((b) => durationMs <= b);
    if (idx === -1) {
      idx = this.bounds.length; // +Inf bucket
    }
    this.bucketCounts[idx] += 1;
  }

  get totalRequests(): number {
    return this.totalRequestsCount;
  }

  get errorRate(): number {
    return this.totalRequestsCount === 0 ? 0 : this.totalErrorsCount / this.totalRequestsCount;
  }

  estimatePercentile(percentile: number): number {
    if (percentile <= 0 || percentile > 100) {
      throw new RangeError("percentile трябва да е в (0, 100].");
    }
    if (this.totalRequestsCount === 0) {
      return 0;
    }

    const targetRank = Math.ceil((percentile / 100) * this.totalRequestsCount);
    let cumulative = 0;
    for (let i = 0; i < this.bucketCounts.length; i += 1) {
      cumulative += this.bucketCounts[i];
      if (cumulative >= targetRank) {
        return i < this.bounds.length ? this.bounds[i] : Number.POSITIVE_INFINITY;
      }
    }
    return Number.POSITIVE_INFINITY;
  }
}
```

---

## 4. Продукционни Инструменти в Node.js Екосистемата

* **`@opentelemetry/sdk-node` + `@opentelemetry/auto-instrumentations-node`:** Официалният OpenTelemetry SDK за Node.js, който автоматично инструментира **Express**, **Fastify**, **NestJS**, **`http`/`undici`/`fetch`**, **`pg` (PostgreSQL)**, **`ioredis`** и **KafkaJS**, пренасяйки W3C `traceparent` без промяна в бизнес кода.
* **`pino` + `pino-opentelemetry-transport`:** Най-бързият структуриран JSON логър за Node.js с минимален overhead върху Event Loop-а и автоматично инжектиране на активния `trace_id` и `span_id` от OpenTelemetry контекста.
* **`prom-client`:** Индустриалният стандарт за Prometheus метрики в Node.js (`Counter`, `Gauge`, `Histogram`, `Summary`) + вградени Node.js runtime метрики (Event Loop lag, Heap usage, GC pause duration).

---

## 5. Unit Тестове (`node:test` + `node:assert`)

```typescript
import test from "node:test";
import assert from "node:assert/strict";
import { setTimeout as delay } from "node:timers/promises";

test("W3C traceparent парсване и сериализация", () => {
  const header = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
  const ctx = parseTraceparent(header);

  assert.ok(ctx !== null);
  assert.equal(ctx.traceId, "4bf92f3577b34da6a3ce929d0e0e4736");
  assert.equal(ctx.spanId, "00f067aa0ba902b7");
  assert.equal(isSampled(ctx), true);
  assert.equal(formatTraceparent(ctx), header);

  // Невалиден header (нулев traceId)
  assert.equal(
    parseTraceparent("00-00000000000000000000000000000000-00f067aa0ba902b7-01"),
    null
  );
});

test("Distributed tracing пренася контекста между услуги и свързва логовете", async () => {
  const exporterGw = new InMemorySpanExporter();
  const exporterPay = new InMemorySpanExporter();

  const tracerGw = new Tracer("api-gateway", exporterGw);
  const tracerPay = new Tracer("payment-service", exporterPay);
  const logger = new StructuredTraceLogger("payment-service");

  const headers: Record<string, string> = {};
  let rootTraceId = "";

  // 1. Вход в API Gateway
  await tracerGw.withSpan("POST /checkout", async (rootSpan) => {
    rootTraceId = rootSpan.context.traceId;
    await tracerGw.withSpan("call-payment-service", async (clientSpan) => {
      headers["traceparent"] = formatTraceparent(clientSpan.context);
    });
  });

  // 2. Извличане на W3C контекст в Payment Service
  const remoteParent = parseTraceparent(headers["traceparent"]);
  assert.ok(remoteParent !== null);

  await assert.rejects(
    () =>
      tracerPay.withSpan(
        "process-payment",
        async () => {
          logger.log("error", "Плащането е отказано от банката", { orderId: "ORD-42" });
          throw new Error("Card declined");
        },
        { parent: remoteParent }
      ),
    /Card declined/
  );

  assert.equal(exporterGw.finishedSpans.length, 2);
  assert.equal(exporterPay.finishedSpans.length, 1);

  const paySpan = exporterPay.finishedSpans[0];
  assert.equal(paySpan.context.traceId, rootTraceId);
  assert.equal(paySpan.parentSpanId, remoteParent.spanId);
  assert.equal(paySpan.status, SpanStatus.ERROR);

  const parsedLog = JSON.parse(logger.entries[0]);
  assert.equal(parsedLog.trace_id, rootTraceId);
  assert.equal(parsedLog.span_id, paySpan.context.spanId);
  assert.equal(parsedLog.orderId, "ORD-42");
});

test("AsyncLocalStorage изолира контекста при паралелни заявки в Event Loop", async () => {
  const exporter = new InMemorySpanExporter();
  const tracer = new Tracer("worker-service", exporter);

  const runJob = (id: string, ms: number) =>
    tracer.withSpan(`job-${id}`, async (span) => {
      await delay(ms);
      const active = Tracer.currentContext();
      assert.equal(active?.traceId, span.context.traceId);
      return span.context.traceId;
    });

  const [traceA, traceB] = await Promise.all([runJob("A", 20), runJob("B", 5)]);
  assert.notEqual(traceA, traceB);
});

test("RedMetricsCollector изчислява error rate и персентили P50/P95/P99", () => {
  const metrics = new RedMetricsCollector();

  for (let i = 0; i < 95; i += 1) {
    metrics.observe(32.0, false);
  }
  for (let i = 0; i < 5; i += 1) {
    metrics.observe(450.0, i < 2);
  }

  assert.equal(metrics.totalRequests, 100);
  assert.equal(metrics.errorRate, 0.02);
  assert.equal(metrics.estimatePercentile(50), 50);
  assert.equal(metrics.estimatePercentile(95), 50);
  assert.equal(metrics.estimatePercentile(99), 500);
});
```

---

[⬅️ Предишна](10-02-Observability-And-Distributed-Tracing-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-04-Observability-And-Distributed-Tracing-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns


