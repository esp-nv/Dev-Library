[⬅️ Предишна](12-02-Event-Driven-Architecture-And-Messaging-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-04-Event-Driven-Architecture-And-Messaging-Java.md)

---

# 🟨 12-03. Event-Driven Architecture & Messaging — JavaScript / TypeScript (Node.js 20+)

**Резюме:** Продукционна имплементация на ключовите шаблони за събитийно-ориентирани системи и асинхронна комуникация в **Node.js 20+ / TypeScript**. Покрива **Transactional Outbox Store & Relay Worker** (елиминиране на Dual-Write проблема), **Idempotent Consumer (Inbox Pattern)** за постигане на *Effectively-Once* обработка при *At-Least-Once* доставка, **Partitioned Event Broker** (детерминирано маршрутизиране по `partitionKey` чрез SHA-256 за гарантирана FIFO подредба на агрегата), **Retry & Dead Letter Queue (DLQ) Router** за изолиране на *Poison Pill* съобщения, продукционни Node.js инструменти (**KafkaJS**, **BullMQ**, **`amqplib`**, **EventEmitter2 / NestJS Microservices**) и изолирани тестове с вградения **`node:test`** runner.

---

## 1. Transactional Outbox Store & Relay Worker

Осигурява атомарен запис на бизнес промяната и изходящото събитие в една локална транзакция, последван от асинхронен `OutboxRelayWorker`, който изпраща чакащите събития към брокера с устойчивост при временни откази:

```typescript
import crypto from "node:crypto";

export type OutboxStatus = "PENDING" | "PUBLISHED" | "FAILED";

export interface DomainEvent<TPayload = Record<string, unknown>> {
  readonly eventId: string;
  readonly aggregateId: string;
  readonly eventType: string;
  readonly topic: string;
  readonly payload: TPayload;
  readonly occurredAtIso: string;
}

export interface OutboxEntry {
  readonly event: DomainEvent;
  status: OutboxStatus;
  attempts: number;
  lastError?: string;
}

export interface MessagePublisher {
  publish(topic: string, partitionKey: string, event: DomainEvent): Promise<void>;
}

export class TransactionalOutboxStore {
  private readonly orders = new Map<string, { customerId: string; amount: number }>();
  private readonly outbox: OutboxEntry[] = [];

  createOrderWithOutbox(orderId: string, customerId: string, amount: number): DomainEvent {
    if (this.orders.has(orderId)) {
      throw new Error(`Поръчка ${orderId} вече съществува.`);
    }

    const event: DomainEvent = {
      eventId: crypto.randomUUID(),
      aggregateId: orderId,
      eventType: "OrderCreated",
      topic: "orders.events",
      payload: { orderId, customerId, amount },
      occurredAtIso: new Date().toISOString(),
    };

    // Атомарен запис на бизнес данните и Outbox записа в една транзакция
    this.orders.set(orderId, { customerId, amount });
    this.outbox.push({ event, status: "PENDING", attempts: 0 });
    return event;
  }

  fetchPending(batchSize: number = 50): OutboxEntry[] {
    return this.outbox.filter((entry) => entry.status === "PENDING").slice(0, batchSize);
  }

  markPublished(eventId: string): void {
    const entry = this.outbox.find((e) => e.event.eventId === eventId);
    if (entry) {
      entry.status = "PUBLISHED";
    }
  }

  recordFailure(eventId: string, error: string, maxAttempts: number = 5): void {
    const entry = this.outbox.find((e) => e.event.eventId === eventId);
    if (!entry) return;

    entry.attempts += 1;
    entry.lastError = error;
    if (entry.attempts >= maxAttempts) {
      entry.status = "FAILED";
    }
  }
}

export class OutboxRelayWorker {
  constructor(
    private readonly store: TransactionalOutboxStore,
    private readonly publisher: MessagePublisher,
    private readonly maxAttempts: number = 5,
  ) {}

  async runOnce(batchSize: number = 50): Promise<number> {
    let publishedCount = 0;
    for (const entry of this.store.fetchPending(batchSize)) {
      try {
        await this.publisher.publish(entry.event.topic, entry.event.aggregateId, entry.event);
        this.store.markPublished(entry.event.eventId);
        publishedCount += 1;
      } catch (err) {
        const message = err instanceof Error ? err.message : String(err);
        this.store.recordFailure(entry.event.eventId, message, this.maxAttempts);
      }
    }
    return publishedCount;
  }
}
```

---

## 2. Idempotent Consumer (Inbox Pattern) & Poison Pill DLQ Router

Осигурява дедупликация по `eventId` чрез **Inbox регистър** и разграничава повредените съобщения (`NonRetryableMessageError` / **Poison Pill**) от временните грешки:

```typescript
export class NonRetryableMessageError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "NonRetryableMessageError";
  }
}

export interface DeadLetterEnvelope {
  readonly originalTopic: string;
  readonly partitionKey: string;
  readonly event: DomainEvent;
  readonly reason: string;
  readonly attempts: number;
}

export type ConsumeOutcome = "PROCESSED" | "DUPLICATE_IGNORED" | "SENT_TO_DLQ";

export class IdempotentEventConsumer {
  private readonly processedIds = new Set<string>();

  constructor(
    private readonly maxRetries: number = 3,
    private readonly dlqSink: (envelope: DeadLetterEnvelope) => void = () => {},
  ) {}

  async consume(
    event: DomainEvent,
    handler: (evt: DomainEvent) => Promise<void>,
  ): Promise<ConsumeOutcome> {
    if (this.processedIds.has(event.eventId)) {
      return "DUPLICATE_IGNORED";
    }

    let attempts = 0;
    while (true) {
      attempts += 1;
      try {
        await handler(event);
        this.processedIds.add(event.eventId);
        return "PROCESSED";
      } catch (err) {
        const message = err instanceof Error ? err.message : String(err);
        if (err instanceof NonRetryableMessageError) {
          this.dlqSink({
            originalTopic: event.topic,
            partitionKey: event.aggregateId,
            event,
            reason: `NonRetryable: ${message}`,
            attempts,
          });
          return "SENT_TO_DLQ";
        }
        if (attempts >= this.maxRetries) {
          this.dlqSink({
            originalTopic: event.topic,
            partitionKey: event.aggregateId,
            event,
            reason: `MaxRetriesExceeded: ${message}`,
            attempts,
          });
          return "SENT_TO_DLQ";
        }
      }
    }
  }
}
```

---

## 3. Partitioned Event Broker (Детерминирана Подредба по Ключ)

Насочва всички събития с един и същ `partitionKey` към един и същ дял чрез SHA-256 хеш, гарантирайки строга последователност на събитията за даден бизнес агрегат:

```typescript
export class PartitionedEventBroker implements MessagePublisher {
  private readonly partitions: DomainEvent[][];

  constructor(numPartitions: number = 4) {
    if (numPartitions <= 0) {
      throw new RangeError("Броят дялове трябва да е > 0.");
    }
    this.partitions = Array.from({ length: numPartitions }, () => []);
  }

  resolvePartition(partitionKey: string): number {
    const hash = crypto.createHash("sha256").update(partitionKey, "utf8").digest();
    const value = hash.readBigUInt64BE(0);
    return Number(value % BigInt(this.partitions.length));
  }

  async publish(_topic: string, partitionKey: string, event: DomainEvent): Promise<void> {
    const partitionId = this.resolvePartition(partitionKey);
    this.partitions[partitionId]!.push(event);
  }

  readPartition(partitionId: number): readonly DomainEvent[] {
    return [...(this.partitions[partitionId] ?? [])];
  }
}
```

---

## 4. Продукционни Инструменти в Node.js / TypeScript Екосистемата

* **KafkaJS (`kafkajs`):** Модерен Apache Kafka клиент за Node.js с поддръжка на Idempotent Producer (`idempotent: true`), транзакционни съобщения, Consumer Groups и ръчно управление на offsets.
* **BullMQ:** Високопроизводителна система за разпределени опашки и отложени задачи върху Redis (Valkey) с вградени Retry стратегии с exponential backoff, Rate Limiting и Parent-Child Flows.
* **`amqplib`:** Стандартният AMQP 0-9-1 клиент за **RabbitMQ** в Node.js с поддръжка на Publisher Confirms, Dead Letter Exchanges (`x-dead-letter-exchange`) и prefetch flow control (`channel.prefetch()`).

---

## 5. Unit Тестове (`node:test`)

```typescript
import assert from "node:assert/strict";
import test from "node:test";

test("TransactionalOutbox и OutboxRelayWorker се възстановяват след срив на брокера", async () => {
  const store = new TransactionalOutboxStore();
  const broker = new PartitionedEventBroker(4);
  let shouldFail = true;

  const flakyPublisher: MessagePublisher = {
    async publish(topic, partitionKey, event) {
      if (shouldFail) {
        throw new Error("Kafka broker временно недостъпен");
      }
      await broker.publish(topic, partitionKey, event);
    },
  };

  const relay = new OutboxRelayWorker(store, flakyPublisher, 3);
  const event = store.createOrderWithOutbox("ord-3001", "cust-99", 320.0);

  // 1. Брокерът пада -> записът остава PENDING
  assert.equal(await relay.runOnce(), 0);
  assert.equal(store.fetchPending().length, 1);

  // 2. Брокерът се възстановява -> Relay публикува събитието
  shouldFail = false;
  assert.equal(await relay.runOnce(), 1);
  assert.equal(store.fetchPending().length, 0);

  const partitionId = broker.resolvePartition("ord-3001");
  assert.deepEqual(
    broker.readPartition(partitionId).map((e) => e.eventId),
    [event.eventId],
  );
});

test("IdempotentEventConsumer игнорира дубликати и насочва Poison Pill към DLQ", async () => {
  const dlq: DeadLetterEnvelope[] = [];
  const consumer = new IdempotentEventConsumer(3, (env) => dlq.push(env));
  const processed: string[] = [];

  const validEvent: DomainEvent = {
    eventId: "evt-node-1",
    aggregateId: "ord-20",
    eventType: "OrderPaid",
    topic: "orders.events",
    payload: { orderId: "ord-20" },
    occurredAtIso: new Date().toISOString(),
  };

  // Двойна доставка -> обработва се точно веднъж
  const first = await consumer.consume(validEvent, async (e) => {
    processed.push(e.aggregateId);
  });
  const second = await consumer.consume(validEvent, async (e) => {
    processed.push(e.aggregateId);
  });

  assert.equal(first, "PROCESSED");
  assert.equal(second, "DUPLICATE_IGNORED");
  assert.deepEqual(processed, ["ord-20"]);

  // Poison Pill -> веднага в DLQ с 1 опит
  const poisonEvent: DomainEvent = {
    eventId: "evt-node-bad",
    aggregateId: "ord-99",
    eventType: "OrderPaid",
    topic: "orders.events",
    payload: { invalid: true },
    occurredAtIso: new Date().toISOString(),
  };
  let attempts = 0;

  const outcome = await consumer.consume(poisonEvent, async () => {
    attempts += 1;
    throw new NonRetryableMessageError("Невалидна схема на събитието");
  });

  assert.equal(outcome, "SENT_TO_DLQ");
  assert.equal(attempts, 1);
  assert.equal(dlq.length, 1);
  assert.equal(dlq[0]!.event.eventId, "evt-node-bad");
});
```

---

[⬅️ Предишна](12-02-Event-Driven-Architecture-And-Messaging-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-04-Event-Driven-Architecture-And-Messaging-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
