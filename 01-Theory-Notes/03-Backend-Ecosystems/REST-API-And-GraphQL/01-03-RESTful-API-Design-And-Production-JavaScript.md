[⬅️ Предишна](01-02-RESTful-API-Design-And-Production-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-RESTful-API-Design-And-Production-Java.md)

---

# 🟨 01-03. RESTful API Design, Validation, RFC 9457 & Rate Limiting — JavaScript / Node.js

**Резюме:** Продукционна имплементация на ключовите RESTful API механизми в **JavaScript / Node.js 20+ (ESM)**. Покрива стандартизирани грешки по **RFC 9457 (`ProblemDetails`)**, защита от дублирани `POST` заявки чрез **`IdempotencyStore`** с каноничен SHA-256 fingerprint, **Cursor (Keyset) пагинация**, **`TokenBucketRateLimiter`**, интеграция с **Fastify + Zod** и изолирани **`node:test`** тестове.

---

## 1. Стандартизирани Грешки по RFC 9457 (`ProblemDetails`)

Чист клас за стандартизирани `application/problem+json` грешки с поддръжка на `traceId` и детайлни валидационни полета:

```javascript
export class ProblemDetails {
  constructor({ type, title, status, detail, instance, traceId = null, errors = null }) {
    this.type = type;
    this.title = title;
    this.status = status;
    this.detail = detail;
    this.instance = instance;
    this.traceId = traceId;
    this.errors = errors;
    Object.freeze(this);
  }

  toJSON() {
    const payload = {
      type: this.type,
      title: this.title,
      status: this.status,
      detail: this.detail,
      instance: this.instance,
    };
    if (this.traceId !== null) {
      payload.traceId = this.traceId;
    }
    if (this.errors !== null) {
      payload.errors = this.errors;
    }
    return payload;
  }
}

export class ApiProblemError extends Error {
  constructor(problem) {
    super(problem.detail);
    this.name = "ApiProblemError";
    this.problem = problem;
  }
}
```

---

## 2. Идемпотентност на `POST` Заявки (`IdempotencyStore`)

Използва вградения модул `node:crypto` за каноничен SHA-256 хеш на JSON тялото, връща кеширания отговор при повторен опит и блокира конкурентни или подменени заявки:

```javascript
import { createHash } from "node:crypto";

export const IdempotencyStatus = Object.freeze({
  IN_PROGRESS: "in_progress",
  COMPLETED: "completed",
});

function canonicalize(value) {
  if (value === null || typeof value !== "object") {
    return JSON.stringify(value);
  }
  if (Array.isArray(value)) {
    return `[${value.map(canonicalize).join(",")}]`;
  }
  const keys = Object.keys(value).sort();
  return `{${keys.map((k) => `${JSON.stringify(k)}:${canonicalize(value[k])}`).join(",")}}`;
}

export class IdempotencyStore {
  constructor(ttlMs = 24 * 60 * 60 * 1000) {
    this.ttlMs = ttlMs;
    this.records = new Map();
  }

  static computePayloadHash(payload) {
    const canonical = canonicalize(payload);
    return createHash("sha256").update(canonical, "utf8").digest("hex");
  }

  beginOrReplay(key, payload, instance, nowMs = Date.now()) {
    if (!key || typeof key !== "string" || key.trim() === "") {
      throw new ApiProblemError(
        new ProblemDetails({
          type: "https://example.com",
          title: "Missing Idempotency-Key Header",
          status: 400,
          detail: "Хедърът 'Idempotency-Key' е задължителен за тази операция.",
          instance,
        })
      );
    }

    const payloadHash = IdempotencyStore.computePayloadHash(payload);
    let existing = this.records.get(key);

    if (existing && existing.expiresAt <= nowMs) {
      this.records.delete(key);
      existing = undefined;
    }

    if (!existing) {
      this.records.set(key, {
        payloadHash,
        status: IdempotencyStatus.IN_PROGRESS,
        expiresAt: nowMs + this.ttlMs,
        response: null,
      });
      return null;
    }

    if (existing.payloadHash !== payloadHash) {
      throw new ApiProblemError(
        new ProblemDetails({
          type: "https://example.com",
          title: "Idempotency Key Payload Mismatch",
          status: 422,
          detail: "Същият Idempotency-Key е използван с различно тяло на заявката.",
          instance,
        })
      );
    }

    if (existing.status === IdempotencyStatus.IN_PROGRESS) {
      throw new ApiProblemError(
        new ProblemDetails({
          type: "https://example.com",
          title: "Concurrent Request In Progress",
          status: 409,
          detail: "Заявка с този Idempotency-Key все още се обработва.",
          instance,
        })
      );
    }

    return existing.response;
  }

  complete(key, response, nowMs = Date.now()) {
    const record = this.records.get(key);
    if (record) {
      record.status = IdempotencyStatus.COMPLETED;
      record.response = response;
      record.expiresAt = nowMs + this.ttlMs;
    }
  }

  abort(key) {
    this.records.delete(key);
  }
}
```

---

## 3. Cursor (Keyset) Пагинация & Token Bucket Rate Limiter

Стабилна пагинация без `OFFSET` деградация с Base64URL курсори и прецизен Token Bucket лимитер:

```javascript
export function encodeCursor(lastId) {
  const raw = JSON.stringify({ id: lastId });
  return Buffer.from(raw, "utf8").toString("base64url");
}

export function decodeCursor(cursor, instance) {
  if (!cursor) {
    return 0;
  }
  try {
    const decoded = Buffer.from(cursor, "base64url").toString("utf8");
    const parsed = JSON.parse(decoded);
    if (!Number.isInteger(parsed?.id) || parsed.id < 0) {
      throw new Error("Invalid cursor id");
    }
    return parsed.id;
  } catch {
    throw new ApiProblemError(
      new ProblemDetails({
        type: "https://example.com",
        title: "Invalid Pagination Cursor",
        status: 400,
        detail: "Подаденият курсор за пагинация е невалиден или повреден.",
        instance,
      })
    );
  }
}

export function paginateKeyset(records, idSelector, { cursor = null, limit = 20, instance = "/" } = {}) {
  if (!Number.isInteger(limit) || limit < 1 || limit > 100) {
    throw new ApiProblemError(
      new ProblemDetails({
        type: "https://example.com",
        title: "Invalid Page Limit",
        status: 400,
        detail: "Параметърът 'limit' трябва да бъде между 1 и 100.",
        instance,
      })
    );
  }

  const afterId = decodeCursor(cursor, instance);
  const filtered = [...records]
    .sort((a, b) => idSelector(a) - idSelector(b))
    .filter((item) => idSelector(item) > afterId);

  const items = filtered.slice(0, limit);
  const hasMore = filtered.length > limit;
  const nextCursor = hasMore && items.length > 0 ? encodeCursor(idSelector(items[items.length - 1])) : null;

  return { items, nextCursor, hasMore };
}

export class TokenBucketRateLimiter {
  constructor(capacity, refillRatePerSec) {
    if (capacity <= 0 || refillRatePerSec <= 0) {
      throw new RangeError("Капацитетът и скоростта на презареждане трябва да са положителни.");
    }
    this.capacity = capacity;
    this.refillRatePerSec = refillRatePerSec;
    this.buckets = new Map();
  }

  consume(clientKey, tokens = 1, nowMs = Date.now()) {
    const state = this.buckets.get(clientKey) ?? {
      available: this.capacity,
      lastUpdatedMs: nowMs,
    };

    const elapsedSec = Math.max(0, (nowMs - state.lastUpdatedMs) / 1000);
    let available = Math.min(this.capacity, state.available + elapsedSec * this.refillRatePerSec);

    if (available >= tokens) {
      available -= tokens;
      this.buckets.set(clientKey, { available, lastUpdatedMs: nowMs });
      return {
        allowed: true,
        limit: this.capacity,
        remaining: Math.floor(available),
        retryAfterSeconds: 0,
      };
    }

    const missing = tokens - available;
    const retryAfterSeconds = Math.max(1, Math.ceil(missing / this.refillRatePerSec));
    this.buckets.set(clientKey, { available, lastUpdatedMs: nowMs });

    return {
      allowed: false,
      limit: this.capacity,
      remaining: 0,
      retryAfterSeconds,
    };
  }
}
```

---

## 4. Продукционна Интеграция с Fastify и Zod

В Node.js тези примитиви се свързват чрез Fastify `setErrorHandler`, `preHandler` hooks и Zod валидация:

```javascript
// Примерен скелет за Fastify + Zod (npm install fastify zod)
import Fastify from "fastify";
import { z } from "zod";

const app = Fastify({ logger: true });
const idempotencyStore = new IdempotencyStore();
const rateLimiter = new TokenBucketRateLimiter(60, 1.0);

const CreateOrderSchema = z.object({
  customerId: z.string().min(3).max(64),
  amount: z.number().positive(),
  currency: z.string().regex(/^[A-Z]{3}\$/),
});

app.setErrorHandler((error, request, reply) => {
  if (error instanceof ApiProblemError) {
    return reply
      .code(error.problem.status)
      .type("application/problem+json")
      .send({ ...error.problem.toJSON(), traceId: request.id });
  }
  if (error instanceof z.ZodError) {
    const problem = new ProblemDetails({
      type: "https://example.com",
      title: "Input Validation Failed",
      status: 422,
      detail: "Входните данни не отговарят на схемата.",
      instance: request.url,
      traceId: request.id,
      errors: error.flatten().fieldErrors,
    });
    return reply.code(422).type("application/problem+json").send(problem.toJSON());
  }
  throw error;
});

app.post("/api/v1/orders", async (request, reply) => {
  const decision = rateLimiter.consume(request.ip);
  reply.header("X-RateLimit-Limit", decision.limit);
  reply.header("X-RateLimit-Remaining", decision.remaining);

  if (!decision.allowed) {
    reply.header("Retry-After", decision.retryAfterSeconds);
    throw new ApiProblemError(
      new ProblemDetails({
        type: "https://example.com",
        title: "Too Many Requests",
        status: 429,
        detail: "Превишен е лимитът от заявки.",
        instance: request.url,
      })
    );
  }

  const validated = CreateOrderSchema.parse(request.body);
  const key = request.headers["idempotency-key"];

  const cached = idempotencyStore.beginOrReplay(key, validated, request.url);
  if (cached) {
    return reply.code(cached.statusCode).send(cached.body);
  }

  const created = { orderId: "ord_2001", ...validated, status: "created" };
  idempotencyStore.complete(key, { statusCode: 201, body: created });
  return reply.code(201).send(created);
});
```

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from "node:test";
import assert from "node:assert/strict";

describe("REST API Primitives", () => {
  it("IdempotencyStore replays completed response and rejects conflicts/mismatches", () => {
    const store = new IdempotencyStore(60_000);
    const payload = { customerId: "cust-1", amount: 85.0, currency: "EUR" };

    // 1. Първа заявка -> null
    assert.equal(store.beginOrReplay("req-1", payload, "/api/v1/orders", 1000), null);

    // 2. Конкурентна заявка преди complete -> 409 Conflict
    assert.throws(
      () => store.beginOrReplay("req-1", payload, "/api/v1/orders", 1500),
      (err) => err instanceof ApiProblemError && err.problem.status === 409
    );

    // 3. Завършване
    const expected = { statusCode: 201, body: { orderId: "ord-99" } };
    store.complete("req-1", expected, 2000);

    // 4. Повторен опит с различен ред на ключовете в обекта -> 201 Replay
    const reordered = { currency: "EUR", amount: 85.0, customerId: "cust-1" };
    assert.deepEqual(store.beginOrReplay("req-1", reordered, "/api/v1/orders", 3000), expected);

    // 5. Различна стойност на поле със същия ключ -> 422 Unprocessable Entity
    assert.throws(
      () => store.beginOrReplay("req-1", { ...payload, amount: 500 }, "/api/v1/orders", 4000),
      (err) => err instanceof ApiProblemError && err.problem.status === 422
    );
  });

  it("paginateKeyset traverses pages cleanly without offset drift", () => {
    const orders = [10, 20, 30, 40, 50].map((id) => ({ id, sku: `SKU-${id}` }));

    const p1 = paginateKeyset(orders, (x) => x.id, { cursor: null, limit: 2, instance: "/orders" });
    assert.deepEqual(p1.items.map((x) => x.id), [10, 20]);
    assert.equal(p1.hasMore, true);

    const p2 = paginateKeyset(orders, (x) => x.id, { cursor: p1.nextCursor, limit: 2, instance: "/orders" });
    assert.deepEqual(p2.items.map((x) => x.id), [30, 40]);
    assert.equal(p2.hasMore, true);

    const p3 = paginateKeyset(orders, (x) => x.id, { cursor: p2.nextCursor, limit: 2, instance: "/orders" });
    assert.deepEqual(p3.items.map((x) => x.id), [50]);
    assert.equal(p3.hasMore, false);
    assert.equal(p3.nextCursor, null);
  });

  it("TokenBucketRateLimiter enforces burst capacity and refills over time", () => {
    const limiter = new TokenBucketRateLimiter(2, 0.5);

    const d1 = limiter.consume("ip-1", 1, 0);
    const d2 = limiter.consume("ip-1", 1, 0);
    const d3 = limiter.consume("ip-1", 1, 0);

    assert.equal(d1.allowed, true);
    assert.equal(d1.remaining, 1);
    assert.equal(d2.allowed, true);
    assert.equal(d2.remaining, 0);
    assert.equal(d3.allowed, false);
    assert.equal(d3.retryAfterSeconds, 2);

    // След 2000ms (2 сек) при 0.5 токена/сек има 1 нов токен
    const d4 = limiter.consume("ip-1", 1, 2000);
    assert.equal(d4.allowed, true);
    assert.equal(d4.remaining, 0);
  });
});
```

---

[⬅️ Предишна](01-02-RESTful-API-Design-And-Production-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-RESTful-API-Design-And-Production-Java.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
