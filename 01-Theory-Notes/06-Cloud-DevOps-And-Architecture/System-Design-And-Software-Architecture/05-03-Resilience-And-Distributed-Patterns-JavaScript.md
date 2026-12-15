[⬅️ Предишна](05-02-Resilience-And-Distributed-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-Resilience-And-Distributed-Patterns-Java.md)

---

# 🟨 05-03. Resilience & Distributed Patterns — JavaScript / TypeScript

**Резюме:** Продукционна имплементация на шаблоните за устойчивост и разпределени системи в **TypeScript / Node.js 20+**. Покрива асинхронен **Retry с Exponential Backoff & Full Jitter**, **Circuit Breaker State Machine** (`CLOSED`, `OPEN`, `HALF_OPEN`) с инжектиран часовник за детерминистични тестове, **Idempotent Payment Processor**, **Transactional Outbox Pattern + Relay Worker**, популярните Node.js библиотеки (**cockatiel**, **opossum**, **BullMQ**) и вградени тестове с **`node:test`** и **`node:assert/strict`**.

---

## 1. Retry с Exponential Backoff & Full Jitter

Асинхронна функция, която повтаря неуспешните извиквания **само при временни грешки** (`TransientError`), прилага експоненциално нарастващо забавяне и добавя **Full Jitter** (`Math.random() * expDelay`), за да избегне синхронизирани вълни от заявки:

```typescript
export class TransientError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "TransientError";
  }
}

export interface RetryOptions {
  maxAttempts?: number;
  baseDelayMs?: number;
  maxDelayMs?: number;
  sleep?: (ms: number) => Promise<void>;
}

const defaultSleep = (ms: number): Promise<void> =>
  new Promise((resolve) => setTimeout(resolve, ms));

export async function retryWithJitter<T>(
  operation: () => Promise<T>,
  options: RetryOptions = {}
): Promise<T> {
  const maxAttempts = options.maxAttempts ?? 3;
  const baseDelayMs = options.baseDelayMs ?? 100;
  const maxDelayMs = options.maxDelayMs ?? 5000;
  const sleep = options.sleep ?? defaultSleep;

  let attempt = 0;

  while (true) {
    try {
      return await operation();
    } catch (error) {
      attempt += 1;
      const isTransient = error instanceof TransientError;

      if (!isTransient || attempt >= maxAttempts) {
        throw error;
      }

      // Exponential Backoff + Full Jitter: random(0, min(maxDelayMs, base * 2^(attempt - 1)))
      const expDelay = Math.min(maxDelayMs, baseDelayMs * Math.pow(2, attempt - 1));
      const jitterDelay = Math.random() * expDelay;
      await sleep(jitterDelay);
    }
  }
}
```

---

## 2. Circuit Breaker State Machine (`CLOSED` -> `OPEN` -> `HALF_OPEN`)

Когато външен API или микроуслуга спре да отговаря, `CircuitBreaker` преминава в състояние `OPEN` и отхвърля заявките мигновено (`CircuitOpenError`), без да чака мрежов timeout:

```typescript
export type CircuitState = "CLOSED" | "OPEN" | "HALF_OPEN";

export class CircuitOpenError extends Error {
  constructor(message = "Circuit Breaker е OPEN. Заявката е блокирана мигновено.") {
    super(message);
    this.name = "CircuitOpenError";
  }
}

export interface CircuitBreakerOptions {
  failureThreshold?: number;
  recoveryTimeoutMs?: number;
  now?: () => number;
}

export class CircuitBreaker {
  private readonly failureThreshold: number;
  private readonly recoveryTimeoutMs: number;
  private readonly now: () => number;

  private currentState: CircuitState = "CLOSED";
  private failureCount = 0;
  private openedAt: number | null = null;

  constructor(options: CircuitBreakerOptions = {}) {
    this.failureThreshold = options.failureThreshold ?? 3;
    this.recoveryTimeoutMs = options.recoveryTimeoutMs ?? 10_000;
    this.now = options.now ?? (() => Date.now());
  }

  get state(): CircuitState {
    if (
      this.currentState === "OPEN" &&
      this.openedAt !== null &&
      this.now() - this.openedAt >= this.recoveryTimeoutMs
    ) {
      this.currentState = "HALF_OPEN";
    }
    return this.currentState;
  }

  async execute<T>(action: () => Promise<T>): Promise<T> {
    if (this.state === "OPEN") {
      throw new CircuitOpenError();
    }

    try {
      const result = await action();
      this.onSuccess();
      return result;
    } catch (error) {
      this.onFailure();
      throw error;
    }
  }

  private onSuccess(): void {
    this.failureCount = 0;
    this.currentState = "CLOSED";
    this.openedAt = null;
  }

  private onFailure(): void {
    this.failureCount += 1;
    if (this.currentState === "HALF_OPEN" || this.failureCount >= this.failureThreshold) {
      this.currentState = "OPEN";
      this.openedAt = this.now();
    }
  }
}
```

---

## 3. Idempotency Key Handler (Защита от дублирани плащания)

Защитава критични операции (като плащания или създаване на ресурси) при повторно изпращане на една и съща HTTP заявка с идентичен `Idempotency-Key` (включително при паралелни заявки в полет чрез кеширане на `Promise`):

```typescript
export interface PaymentResponse {
  transactionId: string;
  status: "CAPTURED";
  amount: number;
}

export type ChargeGateway = (orderId: string, amount: number) => Promise<string>;

export class IdempotentPaymentProcessor {
  private readonly inFlightOrCompleted = new Map<string, Promise<PaymentResponse>>();

  constructor(private readonly chargeGateway: ChargeGateway) {}

  processPayment(
    idempotencyKey: string,
    orderId: string,
    amount: number
  ): Promise<PaymentResponse> {
    const existing = this.inFlightOrCompleted.get(idempotencyKey);
    if (existing) {
      return existing;
    }

    const execution = (async (): Promise<PaymentResponse> => {
      try {
        const transactionId = await this.chargeGateway(orderId, amount);
        return {
          transactionId,
          status: "CAPTURED",
          amount,
        };
      } catch (error) {
        // При провал премахваме ключа, за да може клиентът да опита отново
        this.inFlightOrCompleted.delete(idempotencyKey);
        throw error;
      }
    })();

    this.inFlightOrCompleted.set(idempotencyKey, execution);
    return execution;
  }
}
```

---

## 4. Transactional Outbox Pattern + Relay Worker

Решава **Dual-Write проблема**, като записва поръчката и събитието в една обща транзакция, а фонов worker ги публикува към Message Broker (Kafka / RabbitMQ / SQS):

```typescript
import { randomUUID } from "node:crypto";

export interface OutboxMessage {
  id: string;
  eventType: string;
  payload: string;
  createdAt: string;
  published: boolean;
}

export interface OrderRecord {
  orderId: string;
  total: number;
  status: "CREATED";
}

export class InMemoryTransactionalStore {
  public readonly orders = new Map<string, OrderRecord>();
  public readonly outbox: OutboxMessage[] = [];

  createOrderWithOutbox(orderId: string, total: number): void {
    // В Prisma / Drizzle / Knex двата записа се изпълняват в един `prisma.$transaction([...])`
    this.orders.set(orderId, { orderId, total, status: "CREATED" });
    this.outbox.push({
      id: randomUUID(),
      eventType: "OrderCreated",
      payload: JSON.stringify({ orderId, total }),
      createdAt: new Date().toISOString(),
      published: false,
    });
  }
}

export type BrokerPublisher = (
  messageId: string,
  eventType: string,
  payload: string
) => Promise<void>;

export class OutboxRelayWorker {
  constructor(
    private readonly store: InMemoryTransactionalStore,
    private readonly publishToBroker: BrokerPublisher
  ) {}

  async publishPending(): Promise<number> {
    let sentCount = 0;

    for (const msg of this.store.outbox) {
      if (!msg.published) {
        await this.publishToBroker(msg.id, msg.eventType, msg.payload);
        msg.published = true;
        sentCount += 1;
      }
    }

    return sentCount;
  }
}
```

---

## 5. Продукционни Node.js Инструменти и Unit Тестове (`node:test`)

### Популярни библиотеки в JavaScript / TypeScript екосистемата:
* **cockatiel:** Модерна TypeScript библиотека (вдъхновена от .NET Polly) за композиране на Retry, Circuit Breaker, Timeout и Bulkhead политики.
* **opossum:** Утвърден Circuit Breaker за Node.js с вградени събития (`open`, `halfOpen`, `close`) и Prometheus метрики.
* **BullMQ / Temporal:** Системи за надеждно изпълнение на фонови задачи и разпределени workflow-и с вграден Retry и идемпотентност (`jobId`).

### Unit Тестове (`node:test` + `node:assert/strict`):

```typescript
import test from "node:test";
import assert from "node:assert/strict";

test("CircuitBreaker transitions CLOSED -> OPEN -> HALF_OPEN -> CLOSED", async () => {
  let currentTime = 1_000;
  const cb = new CircuitBreaker({
    failureThreshold: 2,
    recoveryTimeoutMs: 30_000,
    now: () => currentTime,
  });

  const failingCall = async (): Promise<string> => {
    throw new TransientError("Downstream 503");
  };

  // 1-ва и 2-ра грешка отварят веригата
  await assert.rejects(() => cb.execute(failingCall), TransientError);
  assert.equal(cb.state, "CLOSED");

  await assert.rejects(() => cb.execute(failingCall), TransientError);
  assert.equal(cb.state, "OPEN");

  // Докато е OPEN -> Fail Fast без изпълнение
  await assert.rejects(
    () => cb.execute(async () => "should not run"),
    CircuitOpenError
  );

  // Превъртаме времето с 30 сек -> HALF_OPEN -> при успех затваря веригата
  currentTime += 30_000;
  assert.equal(cb.state, "HALF_OPEN");

  const result = await cb.execute(async () => "OK");
  assert.equal(result, "OK");
  assert.equal(cb.state, "CLOSED");
});

test("IdempotentPaymentProcessor prevents double charge even concurrently", async () => {
  let gatewayCalls = 0;

  const processor = new IdempotentPaymentProcessor(async () => {
    gatewayCalls += 1;
    return `TX-${gatewayCalls}`;
  });

  const [first, second] = await Promise.all([
    processor.processPayment("idem-key-77", "ORD-1", 120),
    processor.processPayment("idem-key-77", "ORD-1", 120),
  ]);

  assert.equal(gatewayCalls, 1);
  assert.deepEqual(first, second);
  assert.equal(second.transactionId, "TX-1");
});

test("OutboxRelayWorker publishes pending events once", async () => {
  const store = new InMemoryTransactionalStore();
  const published: Array<{ id: string; eventType: string; payload: string }> = [];

  store.createOrderWithOutbox("ORD-88", 350);

  const relay = new OutboxRelayWorker(store, async (id, eventType, payload) => {
    published.push({ id, eventType, payload });
  });

  assert.equal(await relay.publishPending(), 1);
  assert.equal(await relay.publishPending(), 0);
  assert.equal(published.length, 1);
  assert.equal(published[0].eventType, "OrderCreated");
});
```

(Забележка: В Секция 4 на 05-03 се увери също, че редът е public readonly outbox: OutboxMessage[] = [];.)

---

[⬅️ Предишна](05-02-Resilience-And-Distributed-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-Resilience-And-Distributed-Patterns-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
