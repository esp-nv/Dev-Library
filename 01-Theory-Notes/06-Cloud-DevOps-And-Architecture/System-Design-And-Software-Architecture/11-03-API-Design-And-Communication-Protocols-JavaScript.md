[⬅️ Предишна](11-02-API-Design-And-Communication-Protocols-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-04-API-Design-And-Communication-Protocols-Java.md)

---

# 🟨 11-03. API Design & Communication Protocols — JavaScript / TypeScript (Node.js 20+)

**Резюме:** Продукционна имплементация на ключовите шаблони за проектиране на модерни API и комуникационни протоколи в **Node.js 20+ / TypeScript**. Покрива **Idempotency Key Handler** (защита срещу дублирани `POST` операции с откриване на `422 Conflict` при променено тяло и канонична JSON сериализация), **Opaque Cursor (Keyset) Pagination** с HMAC-SHA256 подпис срещу манипулация от клиента, **Webhook HMAC-SHA256 Signer & Verifier** (със защита срещу **Replay Attacks** и **Timing Attacks** чрез `crypto.timingSafeEqual`), стандартизирани **RFC 9457 Problem Details** грешки, продукционни Node.js инструменти (**Fastify + Zod**, **`@grpc/grpc-js`**, **Apollo Server / GraphQL Yoga**) и изолирани тестове с вградения **`node:test`** runner.

---

## 1. Idempotency Key Handler (Безопасни Повторения на `POST` Заявки)

Гарантира, че при мрежов timeout и повторен опит със същия `Idempotency-Key` операцията се изпълнява точно веднъж, а при опит същият ключ да бъде преизползван с различно тяло (`payloadHash`), се хвърля `IdempotencyConflictError`:

```typescript
import crypto from "node:crypto";

export class IdempotencyConflictError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "IdempotencyConflictError";
  }
}

export interface ApiResponse<T = unknown> {
  readonly statusCode: number;
  readonly body: T;
}

type EntryState = "IN_PROGRESS" | "COMPLETED";

interface IdempotencyRecord<T = unknown> {
  readonly payloadHash: string;
  state: EntryState;
  expiresAt: number;
  response?: ApiResponse<T>;
}

function canonicalize(value: unknown): string {
  if (value === null || typeof value !== "object") {
    return JSON.stringify(value);
  }
  if (Array.isArray(value)) {
    return `[${value.map(canonicalize).join(",")}]`;
  }
  const obj = value as Record<string, unknown>;
  const sortedKeys = Object.keys(obj).sort();
  const entries = sortedKeys.map((k) => `${JSON.stringify(k)}:${canonicalize(obj[k])}`);
  return `{${entries.join(",")}}`;
}

export class IdempotencyProcessor {
  private readonly records = new Map<string, IdempotencyRecord>();

  constructor(
    private readonly ttlMs: number = 24 * 60 * 60 * 1000,
    private readonly clock: () => number = () => Date.now(),
  ) {}

  private hashPayload(payload: unknown): string {
    const canonical = canonicalize(payload);
    return crypto.createHash("sha256").update(canonical, "utf8").digest("hex");
  }

  async execute<TPayload, TResult>(
    idempotencyKey: string,
    payload: TPayload,
    handler: (input: TPayload) => Promise<ApiResponse<TResult>>,
  ): Promise<{ response: ApiResponse<TResult>; replayed: boolean }> {
    if (!idempotencyKey.trim()) {
      throw new Error("Idempotency-Key не може да бъде празен.");
    }

    const payloadHash = this.hashPayload(payload);
    const now = this.clock();
    const existing = this.records.get(idempotencyKey);

    if (existing && existing.expiresAt > now) {
      if (existing.payloadHash !== payloadHash) {
        throw new IdempotencyConflictError(
          "Idempotency-Key вече е използван с различно тяло на заявката.",
        );
      }
      if (existing.state === "IN_PROGRESS") {
        throw new IdempotencyConflictError(
          "Заявка с този Idempotency-Key се обработва в момента.",
        );
      }
      return { response: existing.response as ApiResponse<TResult>, replayed: true };
    }

    const record: IdempotencyRecord<TResult> = {
      payloadHash,
      state: "IN_PROGRESS",
      expiresAt: now + this.ttlMs,
    };
    this.records.set(idempotencyKey, record);

    try {
      const response = await handler(payload);
      record.state = "COMPLETED";
      record.response = response;
      record.expiresAt = this.clock() + this.ttlMs;
      return { response, replayed: false };
    } catch (err) {
      this.records.delete(idempotencyKey);
      throw err;
    }
  }
}
```

---

## 2. Opaque Cursor (Keyset) Pagination с HMAC Подпис

Кодира позицията (`createdAt`, `id`) в непрозрачен Base64URL токен и го подписва с `HMAC-SHA256`, като използва `crypto.timingSafeEqual`, за да предотврати подправяне от клиента:

```typescript
import crypto from "node:crypto";

export class InvalidCursorError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "InvalidCursorError";
  }
}

export interface CursorPosition {
  readonly createdAtIso: string;
  readonly id: string;
}

export interface OrderRecord {
  readonly id: string;
  readonly createdAt: string;
  readonly total: number;
}

export interface CursorPage<T> {
  readonly items: readonly T[];
  readonly nextCursor: string | null;
  readonly hasMore: boolean;
}

export class CursorPaginator {
  constructor(private readonly signingSecret: Buffer) {
    if (signingSecret.length < 16) {
      throw new Error("Тайният ключ трябва да е поне 16 байта.");
    }
  }

  encodeCursor(pos: CursorPosition): string {
    const rawJson = Buffer.from(JSON.stringify({ ts: pos.createdAtIso, id: pos.id }), "utf8");
    const mac = crypto.createHmac("sha256", this.signingSecret).update(rawJson).digest().subarray(0, 16);
    const combined = Buffer.concat([rawJson, Buffer.from("."), mac]);
    return combined.toString("base64url");
  }

  decodeCursor(cursor: string): CursorPosition {
    let decoded: Buffer;
    try {
      decoded = Buffer.from(cursor, "base64url");
    } catch {
      throw new InvalidCursorError("Невалиден Base64URL формат на курсора.");
    }

    const dotIndex = decoded.lastIndexOf(0x2e); // '.'
    if (dotIndex <= 0 || decoded.length - dotIndex - 1 !== 16) {
      throw new InvalidCursorError("Невалидна структура на курсора.");
    }

    const rawJson = decoded.subarray(0, dotIndex);
    const providedMac = decoded.subarray(dotIndex + 1);
    const expectedMac = crypto
      .createHmac("sha256", this.signingSecret)
      .update(rawJson)
      .digest()
      .subarray(0, 16);

    if (!crypto.timingSafeEqual(providedMac, expectedMac)) {
      throw new InvalidCursorError("Подписът на курсора е невалиден.");
    }

    const parsed = JSON.parse(rawJson.toString("utf8")) as { ts?: string; id?: string };
    if (!parsed.ts || !parsed.id) {
      throw new InvalidCursorError("Липсващи полета в курсора.");
    }
    return { createdAtIso: parsed.ts, id: parsed.id };
  }

  paginate(sortedDescItems: readonly OrderRecord[], limit: number, cursor?: string): CursorPage<OrderRecord> {
    if (limit <= 0) {
      throw new RangeError("limit трябва да е > 0.");
    }

    const startPos = cursor ? this.decodeCursor(cursor) : null;

    const filtered = sortedDescItems.filter((item) => {
      if (!startPos) return true;
      if (item.createdAt !== startPos.createdAtIso) {
        return item.createdAt < startPos.createdAtIso;
      }
      return item.id < startPos.id;
    });

    const window = filtered.slice(0, limit + 1);
    const hasMore = window.length > limit;
    const pageItems = window.slice(0, limit);

    const nextCursor =
      hasMore && pageItems.length > 0
        ? this.encodeCursor({
            createdAtIso: pageItems[pageItems.length - 1]!.createdAt,
            id: pageItems[pageItems.length - 1]!.id,
          })
        : null;

    return { items: pageItems, nextCursor, hasMore };
  }
}
```

---

## 3. Webhook HMAC-SHA256 Signer/Verifier & RFC 9457 Problem Details

Осигурява криптографска проверка на входящи Webhooks (защита от **Replay Attacks** чрез времеви прозорец и **Timing Attacks** чрез `crypto.timingSafeEqual`) и стандартизиран RFC 9457 отговор:

```typescript
import crypto from "node:crypto";

export class WebhookVerificationError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "WebhookVerificationError";
  }
}

export interface ProblemDetails {
  readonly type: string;
  readonly title: string;
  readonly status: number;
  readonly detail: string;
  readonly instance: string;
  readonly trace_id?: string;
}

export class WebhookSigner {
  constructor(
    private readonly secret: Buffer,
    private readonly toleranceSeconds: number = 300,
    private readonly clock: () => number = () => Math.floor(Date.now() / 1000),
  ) {}

  sign(rawBody: Buffer, unixTimestamp?: number): { timestampHeader: string; signatureHeader: string } {
    const ts = unixTimestamp ?? this.clock();
    const signedPayload = Buffer.concat([Buffer.from(`${ts}.`, "utf8"), rawBody]);
    const hexDigest = crypto.createHmac("sha256", this.secret).update(signedPayload).digest("hex");
    return {
      timestampHeader: String(ts),
      signatureHeader: `v1=${hexDigest}`,
    };
  }

  verify(rawBody: Buffer, timestampHeader: string, signatureHeader: string): void {
    const ts = Number.parseInt(timestampHeader, 10);
    if (!Number.isFinite(ts) || String(ts) !== timestampHeader.trim()) {
      throw new WebhookVerificationError("Невалиден X-Timestamp header.");
    }

    const now = this.clock();
    if (Math.abs(now - ts) > this.toleranceSeconds) {
      throw new WebhookVerificationError("Webhook timestamp е извън допустимия времеви прозорец (Replay защита).");
    }

    const { signatureHeader: expected } = this.sign(rawBody, ts);
    const providedBuf = Buffer.from(signatureHeader.trim(), "utf8");
    const expectedBuf = Buffer.from(expected, "utf8");

    if (providedBuf.length !== expectedBuf.length || !crypto.timingSafeEqual(providedBuf, expectedBuf)) {
      throw new WebhookVerificationError("Невалиден HMAC-SHA256 подпис.");
    }
  }
}

export function createProblemDetails(params: ProblemDetails): ProblemDetails {
  return { ...params };
}
```
## 4. Продукционни Инструменти в Node.js / TypeScript Екосистемата

* **Fastify + Zod (`fastify-type-provider-zod`):** Изключително бърз HTTP сървър с JSON Schema сериализация, end-to-end TypeScript типизация и автоматично генериране на **OpenAPI 3.1** документация.
* **`@grpc/grpc-js` + `@grpc/proto-loader`:** Чиста JavaScript/TypeScript имплементация на **gRPC** с поддръжка на HTTP/2, Unary и Bidirectional Streaming RPC без нужда от native C++ компилация.
* **GraphQL Yoga + Pothos + DataLoader:** Модерен GraphQL сървър със стандартен Fetch API интерфейс, автоматично групиране на заявките (batching) срещу N+1 проблема и защита срещу дълбоки/сложни query атаки.

---

## 5. Unit Тестове (`node:test`)

```typescript
import assert from "node:assert/strict";
import test from "node:test";

test("IdempotencyProcessor връща кеширан отговор при retry и блокира промяна в payload", async () => {
  const processor = new IdempotencyProcessor();
  let executions = 0;

  const chargeHandler = async (input: { amount: number }) => {
    executions++;
    return { statusCode: 201, body: { paymentId: "pay_555", amount: input.amount } };
  };

  // 1. Първоначално изпълнение
  const res1 = await processor.execute("idem-js-001", { amount: 120 }, chargeHandler);
  assert.equal(res1.response.statusCode, 201);
  assert.equal(res1.replayed, false);
  assert.equal(executions, 1);

  // 2. Повторен опит със същия ключ и същите данни
  const res2 = await processor.execute("idem-js-001", { amount: 120 }, chargeHandler);
  assert.deepEqual(res2.response, res1.response);
  assert.equal(res2.replayed, true);
  assert.equal(executions, 1);

  // 3. Опит за преизползване на ключа с различна сума -> IdempotencyConflictError
  await assert.rejects(
    () => processor.execute("idem-js-001", { amount: 999 }, chargeHandler),
    IdempotencyConflictError,
  );
});

test("CursorPaginator обхожда страниците коректно и засича подправяне", () => {
  const paginator = new CursorPaginator(Buffer.from("node-cursor-secret-key-2026-prod"));
  const orders: OrderRecord[] = [
    { id: "ord-4", createdAt: "2026-12-14T10:04:00Z", total: 40 },
    { id: "ord-3", createdAt: "2026-12-14T10:03:00Z", total: 30 },
    { id: "ord-2", createdAt: "2026-12-14T10:02:00Z", total: 20 },
    { id: "ord-1", createdAt: "2026-12-14T10:01:00Z", total: 10 },
  ];

  const page1 = paginator.paginate(orders, 2);
  assert.deepEqual(page1.items.map((o) => o.id), ["ord-4", "ord-3"]);
  assert.equal(page1.hasMore, true);
  assert.ok(page1.nextCursor);

  const page2 = paginator.paginate(orders, 2, page1.nextCursor!);
  assert.deepEqual(page2.items.map((o) => o.id), ["ord-2", "ord-1"]);
  assert.equal(page2.hasMore, false);
  assert.equal(page2.nextCursor, null);

  const tampered = `${page1.nextCursor!.slice(0, -3)}XYZ`;
  assert.throws(() => paginator.paginate(orders, 2, tampered), InvalidCursorError);
});

test("WebhookSigner валидира подпис и блокира Replay атаки", () => {
  let now = 1_750_000_000;
  const signer = new WebhookSigner(Buffer.from("whsec_node_live_secret_987654"), 300, () => now);

  const rawBody = Buffer.from('{"event":"order.completed","id":"evt_42"}', "utf8");
  const { timestampHeader, signatureHeader } = signer.sign(rawBody);

  // Валиден подпис
  assert.doesNotThrow(() => signer.verify(rawBody, timestampHeader, signatureHeader));

  // Replay атака след 10 минути
  now += 600;
  assert.throws(() => signer.verify(rawBody, timestampHeader, signatureHeader), WebhookVerificationError);
});
```

---

[⬅️ Предишна](11-02-API-Design-And-Communication-Protocols-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-04-API-Design-And-Communication-Protocols-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns


