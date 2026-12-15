[⬅️ Предишна](13-02-Data-Storage-And-Consistency-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-04-Data-Storage-And-Consistency-Patterns-Java.md)

---

# 🟨 13-03. Data Storage & Consistency Patterns — JavaScript / TypeScript (Node.js 20+)

**Резюме:** Продукционна имплементация на ключовите шаблони за съхранение на данни, мащабиране и консистентност в **Node.js 20+ / TypeScript**. Покрива **Optimistic Concurrency Control (OCC)** с версиониране и автоматичен retry при конфликт, **Consistent Hashing Ring с Virtual Nodes** (минимално преразпределение на ключове при добавяне/премахване на шард), **Orchestration Saga Engine с Compensating Actions** (устойчиви разпределени транзакции с обратно възстановяване при отказ), **Read-Your-Writes Replica Router** (базиран на LSN — Log Sequence Number), продукционни Node.js инструменти (**Prisma / Drizzle ORM**, **`pg` (node-postgres)**, **Temporal TypeScript SDK**, **`ioredis`**) и изолирани тестове с вградения **`node:test`** runner.

---

## 1. Optimistic Locking Store & Automatic Retry

Предотвратява загубени обновявания (**Lost Updates**) при паралелни модификации без тежки заключвания в базата данни, като проверява монотонно нарастващ `version` номер:

```typescript
export class OptimisticLockError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "OptimisticLockError";
  }
}

export interface AccountRecord {
  readonly accountId: string;
  readonly balanceCents: number;
  readonly version: number;
}

export class OptimisticAccountStore {
  private readonly records = new Map<string, AccountRecord>();
  public readInterceptor?: (accountId: string) => AccountRecord;

  createAccount(accountId: string, initialBalanceCents: number): AccountRecord {
    if (this.records.has(accountId)) {
      throw new Error(`Сметка ${accountId} вече съществува.`);
    }
    const record: AccountRecord = { accountId, balanceCents: initialBalanceCents, version: 1 };
    this.records.set(accountId, record);
    return record;
  }

  get(accountId: string): AccountRecord {
    if (this.readInterceptor) {
      return this.readInterceptor(accountId);
    }
    return this.getInternal(accountId);
  }

  getInternal(accountId: string): AccountRecord {
    const rec = this.records.get(accountId);
    if (!rec) {
      throw new Error(`Сметка ${accountId} не е намерена.`);
    }
    return rec;
  }

  compareAndSwapBalance(
    accountId: string,
    expectedVersion: number,
    newBalanceCents: number,
  ): AccountRecord {
    const current = this.records.get(accountId);
    if (!current) {
      throw new Error(`Сметка ${accountId} не е намерена.`);
    }
    if (current.version !== expectedVersion) {
      throw new OptimisticLockError(
        `Конфликт на версии за ${accountId}: очаквана ${expectedVersion}, текуща ${current.version}.`,
      );
    }
    const updated: AccountRecord = {
      accountId,
      balanceCents: newBalanceCents,
      version: current.version + 1,
    };
    this.records.set(accountId, updated);
    return updated;
  }

  withdrawWithRetry(
    accountId: string,
    amountCents: number,
    maxRetries: number = 5,
    onConflict?: (attempt: number) => void,
  ): AccountRecord {
    if (amountCents <= 0) {
      throw new RangeError("Сумата трябва да е положителна.");
    }

    for (let attempt = 1; attempt <= maxRetries; attempt++) {
      const snapshot = this.get(accountId);
      if (snapshot.balanceCents < amountCents) {
        throw new Error("Недостатъчна наличност.");
      }

      try {
        return this.compareAndSwapBalance(
          accountId,
          snapshot.version,
          snapshot.balanceCents - amountCents,
        );
      } catch (err) {
        if (err instanceof OptimisticLockError) {
          onConflict?.(attempt);
          if (attempt === maxRetries) throw err;
          continue;
        }
        throw err;
      }
    }

    throw new OptimisticLockError("Превишен максимален брой опити при Optimistic Locking.");
  }
}
```

---

## 2. Consistent Hashing Ring с Virtual Nodes

Разпределя ключовете върху 32-битов хеш пръстен с виртуални възли (`vnodes`), гарантирайки равномерно натоварване и минимално преместване на данни при скалиране на шардовете:

```typescript
import crypto from "node:crypto";

export class ConsistentHashRing {
  private readonly ringHashes: number[] = [];
  private readonly hashToShard = new Map<number, string>();
  private readonly shards = new Set<string>();

  constructor(private readonly virtualNodesPerShard: number = 100) {
    if (virtualNodesPerShard <= 0) {
      throw new RangeError("Броят виртуални възли трябва да е > 0.");
    }
  }

  private static hash32(value: string): number {
    const digest = crypto.createHash("sha256").update(value, "utf8").digest();
    return digest.readUInt32BE(0);
  }

  private lowerBound(target: number): number {
    let low = 0;
    let high = this.ringHashes.length;
    while (low < high) {
      const mid = (low + high) >>> 1;
      if (this.ringHashes[mid]! < target) {
        low = mid + 1;
      } else {
        high = mid;
      }
    }
    return low;
  }

  addShard(shardId: string): void {
    if (this.shards.has(shardId)) return;
    this.shards.add(shardId);

    for (let v = 0; v < this.virtualNodesPerShard; v++) {
      const h = ConsistentHashRing.hash32(`${shardId}#vnode-${v}`);
      if (!this.hashToShard.has(h)) {
        this.hashToShard.set(h, shardId);
        const idx = this.lowerBound(h);
        this.ringHashes.splice(idx, 0, h);
      }
    }
  }

  removeShard(shardId: string): void {
    if (!this.shards.delete(shardId)) return;

    for (let v = 0; v < this.virtualNodesPerShard; v++) {
      const h = ConsistentHashRing.hash32(`${shardId}#vnode-${v}`);
      if (this.hashToShard.get(h) === shardId) {
        this.hashToShard.delete(h);
        const idx = this.lowerBound(h);
        if (idx < this.ringHashes.length && this.ringHashes[idx] === h) {
          this.ringHashes.splice(idx, 1);
        }
      }
    }
  }

  getShard(key: string): string {
    if (this.ringHashes.length === 0) {
      throw new Error("Hash Ring е празен — няма регистрирани шардове.");
    }
    const h = ConsistentHashRing.hash32(key);
    let idx = this.lowerBound(h);
    if (idx === this.ringHashes.length) {
      idx = 0;
    }
    return this.hashToShard.get(this.ringHashes[idx]!)!;
  }
}
```

---

## 3. Orchestration Saga Engine & Read-Your-Writes Replica Router

### 3.1. Orchestration Saga с Compensating Actions
Изпълнява поредица от асинхронни локални стъпки; при отказ на стъпка $k$ автоматично стартира компенсиращите действия $k-1 \dots 1$ в обратен ред:

```typescript
export interface SagaStep<TContext extends Record<string, unknown>> {
  readonly name: string;
  action(ctx: TContext): Promise<void>;
  compensate(ctx: TContext): Promise<void>;
}

export interface SagaExecutionResult {
  readonly succeeded: boolean;
  readonly failedStep?: string;
  readonly errorMessage?: string;
  readonly compensatedSteps: readonly string[];
}

export class SagaOrchestrator<TContext extends Record<string, unknown>> {
  constructor(private readonly steps: readonly SagaStep<TContext>[]) {}

  async execute(context: TContext): Promise<SagaExecutionResult> {
    const completed: SagaStep<TContext>[] = [];

    for (const step of this.steps) {
      try {
        await step.action(context);
        completed.push(step);
      } catch (err) {
        const compensatedSteps: string[] = [];
        for (let i = completed.length - 1; i >= 0; i--) {
          await completed[i]!.compensate(context);
          compensatedSteps.push(completed[i]!.name);
        }
        return {
          succeeded: false,
          failedStep: step.name,
          errorMessage: err instanceof Error ? err.message : String(err),
          compensatedSteps,
        };
      }
    }

    return { succeeded: true, compensatedSteps: [] };
  }
}
```

### 3.2. Read-Your-Writes Replica Router (LSN Tracking)
Избира само реплики, чийто `replayLsn >= minRequiredLsn`, а при изоставане на всички реплики пренасочва заявката към Primary възела:

```typescript
export interface DatabaseNode {
  readonly nodeId: string;
  readonly isPrimary: boolean;
  replayLsn: number;
}

export class ReadYourWritesRouter {
  private rrIndex = 0;

  constructor(
    private readonly primary: DatabaseNode,
    private readonly replicas: readonly DatabaseNode[],
  ) {}

  routeRead(minRequiredLsn: number): DatabaseNode {
    const eligible = this.replicas.filter((r) => r.replayLsn >= minRequiredLsn);
    if (eligible.length === 0) {
      return this.primary;
    }
    const chosen = eligible[this.rrIndex % eligible.length]!;
    this.rrIndex = (this.rrIndex + 1) >>> 0;
    return chosen;
  }
}
```

---

## 4. Продукционни Инструменти в Node.js / TypeScript Екосистемата

* **Prisma ORM / Drizzle ORM:** Поддържат декларативен **Optimistic Concurrency Control** чрез `version` колони и атомарни `updateMany({ where: { id, version } })` проверки за безопасни конкурентни записи.
* **Temporal TypeScript SDK (`@temporalio/workflow`):** Индустриален стандарт за **Durable Execution & Saga Orchestration** в TypeScript с детерминистични workflows, автоматични retries и персистирано състояние при срив.
* **`pg` (node-postgres) + `ioredis`:** Позволяват директно извличане на PostgreSQL WAL позиции (`pg_current_wal_lsn()`) и съхранение на клиентския `min_lsn` в Redis за прецизен **Read-Your-Writes** рутинг.

---

## 5. Unit Тестове (`node:test`)

```typescript
import assert from "node:assert/strict";
import test from "node:test";

test("OptimisticAccountStore засича остаряла версия и прави успешен retry", () => {
  const store = new OptimisticAccountStore();
  store.createAccount("acc-1", 10_000);

  assert.throws(
    () => store.compareAndSwapBalance("acc-1", 99, 5_000),
    OptimisticLockError,
  );

  const conflicts: number[] = [];
  let raceInjected = false;
  store.readInterceptor = (id) => {
    const snap = store.getInternal(id);
    if (!raceInjected) {
      raceInjected = true;
      store.compareAndSwapBalance(id, snap.version, snap.balanceCents - 1_000);
    }
    return snap;
  };

  const finalRecord = store.withdrawWithRetry("acc-1", 2_500, 5, (attempt) => conflicts.push(attempt));
  assert.deepEqual(conflicts, [1]);
  assert.equal(finalRecord.balanceCents, 6_500);
  assert.equal(finalRecord.version, 3);
});

test("ConsistentHashRing минимизира преместването на ключове при добавяне на шард", () => {
  const ring = new ConsistentHashRing(150);
  ring.addShard("shard-a");
  ring.addShard("shard-b");
  ring.addShard("shard-c");

  const keys = Array.from({ length: 1_000 }, (_, i) => `user:${i}`);
  const before = new Map(keys.map((k) => [k, ring.getShard(k)]));

  ring.addShard("shard-d");
  const moved = keys.filter((k) => before.get(k) !== ring.getShard(k)).length;

  assert.ok(moved >= 150 && moved <= 350, `Очаквани 150..350 преместени ключа, получени: ${moved}`);
});

test("SagaOrchestrator компенсира в обратен ред при провал на стъпка", async () => {
  const log: string[] = [];
  const orchestrator = new SagaOrchestrator([
    {
      name: "CreateOrder",
      async action() { log.push("T1:CreateOrder"); },
      async compensate() { log.push("C1:CancelOrder"); },
    },
    {
      name: "ReserveInventory",
      async action() { log.push("T2:ReserveInventory"); },
      async compensate() { log.push("C2:ReleaseInventory"); },
    },
    {
      name: "ChargePayment",
      async action() { throw new Error("Insufficient funds"); },
      async compensate() { log.push("C3:RefundPayment"); },
    },
  ]);

  const result = await orchestrator.execute({});
  assert.equal(result.succeeded, false);
  assert.equal(result.failedStep, "ChargePayment");
  assert.deepEqual(result.compensatedSteps, ["ReserveInventory", "CreateOrder"]);
  assert.deepEqual(log, ["T1:CreateOrder", "T2:ReserveInventory", "C2:ReleaseInventory", "C1:CancelOrder"]);
});

test("ReadYourWritesRouter пада обратно към Primary при изоставащи реплики", () => {
  const primary: DatabaseNode = { nodeId: "pg-primary", isPrimary: true, replayLsn: 500 };
  const rep1: DatabaseNode = { nodeId: "pg-rep-1", isPrimary: false, replayLsn: 480 };
  const rep2: DatabaseNode = { nodeId: "pg-rep-2", isPrimary: false, replayLsn: 500 };

  const router = new ReadYourWritesRouter(primary, [rep1, rep2]);

  assert.equal(router.routeRead(495).nodeId, "pg-rep-2");
  assert.equal(router.routeRead(505).nodeId, "pg-primary");
});
```

---

[⬅️ Предишна](13-02-Data-Storage-And-Consistency-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-04-Data-Storage-And-Consistency-Patterns-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

