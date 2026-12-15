[⬅️ Предишна](09-02-Consensus-And-Distributed-Coordination-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-04-Consensus-And-Distributed-Coordination-Java.md)

---

# 🟨 09-03. Consensus & Distributed Coordination — TypeScript / Node.js 20+

**Резюме:** Продукционна имплементация на шаблоните за разпределена координация и консенсус в **TypeScript / Node.js 20+**. Покрива **Distributed Lock Manager с Fencing Tokens** и **Fenced Storage Guard** (защита срещу Split-Brain при Event Loop блокиране или GC паузи), неизменяем **VectorClock** с детекция на конкурентни конфликти ($V_A \parallel V_B$), асинхронен **Quorum Coordinator ($R + W > N$)** с `AbortController` за отмяна на бавните реплики, продукционни Node.js инструменти (**`etcd3`**, **`node-zookeeper-client`**, **`redlock` + Lua**) и изолирани **`node:test`** тестове.

---

## 1. Distributed Lock с Fencing Tokens & Fenced Storage

Предотвратява загуба на данни при **Event Loop блокиране** или **GC паузи**: координаторът издава монотонно нарастващ **Fencing Token** при всяко придобиване на Lease, а хранилището (`FencedKeyValueStore`) отхвърля всеки запис със стар токен (`fencingToken < lastSeenToken`):

```typescript
export interface Lease {
  readonly resource: string;
  readonly owner: string;
  readonly fencingToken: number;
  readonly expiresAtMs: number;
}

export class StaleFencingTokenError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "StaleFencingTokenError";
  }
}

export class FencedLockCoordinator {
  private readonly now: () => number;
  private tokenSeq = 0;
  private readonly leases = new Map<string, Lease>();

  constructor(now: () => number = () => Date.now()) {
    this.now = now;
  }

  tryAcquire(resource: string, owner: string, ttlMs: number): Lease | null {
    if (ttlMs <= 0) {
      throw new RangeError("ttlMs трябва да е > 0.");
    }

    const currentTime = this.now();
    const current = this.leases.get(resource);

    if (current !== undefined && current.expiresAtMs > currentTime && current.owner !== owner) {
      return null;
    }

    this.tokenSeq += 1;
    const lease: Lease = {
      resource,
      owner,
      fencingToken: this.tokenSeq,
      expiresAtMs: currentTime + ttlMs,
    };
    this.leases.set(resource, lease);
    return lease;
  }

  release(lease: Lease): boolean {
    const current = this.leases.get(lease.resource);
    if (current !== undefined && current.fencingToken === lease.fencingToken) {
      return this.leases.delete(lease.resource);
    }
    return false;
  }
}

export class FencedKeyValueStore<T> {
  private readonly data = new Map<string, T>();
  private readonly highestToken = new Map<string, number>();

  write(key: string, value: T, fencingToken: number): void {
    const lastToken = this.highestToken.get(key) ?? 0;
    if (fencingToken < lastToken) {
      throw new StaleFencingTokenError(
        `Отхвърлен запис за '${key}': token ${fencingToken} < lastSeen ${lastToken}.`
      );
    }
    this.highestToken.set(key, fencingToken);
    this.data.set(key, value);
  }

  read(key: string): T | undefined {
    return this.data.get(key);
  }
}
```

---

## 2. Vector Clock (Логически Часовник и Детекция на Конфликти)

Неизменяем логически часовник за откриване на причинно-следствени връзки (**Happens-Before**) и конкурентни конфликтни записи ($V_A \parallel V_B$):

```typescript
export enum CausalRelation {
  Equal = "equal",
  Before = "before",         // this -> other
  After = "after",           // other -> this
  Concurrent = "concurrent", // Конфликт: нито един не доминира
}

export class VectorClock {
  private readonly versions: ReadonlyMap<string, number>;

  constructor(versions?: Iterable<[string, number]> | Record<string, number>) {
    if (versions === undefined) {
      this.versions = new Map();
    } else if (Symbol.iterator in Object(versions)) {
      this.versions = new Map(versions as Iterable<[string, number]>);
    } else {
      this.versions = new Map(Object.entries(versions));
    }
  }

  tick(nodeId: string): VectorClock {
    const next = new Map(this.versions);
    next.set(nodeId, (next.get(nodeId) ?? 0) + 1);
    return new VectorClock(next);
  }

  merge(other: VectorClock): VectorClock {
    const merged = new Map(this.versions);
    for (const [node, ver] of other.versions) {
      const existing = merged.get(node) ?? 0;
      if (ver > existing) {
        merged.set(node, ver);
      }
    }
    return new VectorClock(merged);
  }

  compare(other: VectorClock): CausalRelation {
    const allNodes = new Set([...this.versions.keys(), ...other.versions.keys()]);
    let less = false;
    let greater = false;

    for (const node of allNodes) {
      const v1 = this.versions.get(node) ?? 0;
      const v2 = other.versions.get(node) ?? 0;
      if (v1 < v2) less = true;
      else if (v1 > v2) greater = true;
    }

    if (!less && !greater) return CausalRelation.Equal;
    if (less && !greater) return CausalRelation.Before;
    if (greater && !less) return CausalRelation.After;
    return CausalRelation.Concurrent;
  }

  toRecord(): Record<string, number> {
    return Object.fromEntries(this.versions);
  }
}
```

---

## 3. Асинхронен Quorum Coordinator ($R + W > N$)

Изпраща заявки паралелно към всички $N$ реплики и приключва веднага щом достигне $W$ (за запис) или $R$ (за четене) успешни отговора, като прекратява висящите заявки към бавните реплики чрез `AbortController`:

```typescript
export interface VersionedValue<T> {
  readonly value: T;
  readonly version: number;
}

export class QuorumError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "QuorumError";
  }
}

export class QuorumCoordinator<T> {
  private readonly replicas: readonly string[];
  private readonly readQuorum: number;
  private readonly writeQuorum: number;

  constructor(replicas: readonly string[], readQuorum: number, writeQuorum: number) {
    const n = replicas.length;
    if (n === 0 || readQuorum <= 0 || writeQuorum <= 0) {
      throw new RangeError("Броят реплики и кворумите трябва да са > 0.");
    }
    if (readQuorum > n || writeQuorum > n) {
      throw new RangeError("Кворумът не може да надвишава общия брой реплики N.");
    }
    this.replicas = [...replicas];
    this.readQuorum = readQuorum;
    this.writeQuorum = writeQuorum;
  }

  async write(
    key: string,
    value: T,
    version: number,
    writeFn: (
      replica: string,
      key: string,
      payload: VersionedValue<T>,
      signal: AbortSignal
    ) => Promise<boolean>
  ): Promise<number> {
    const controller = new AbortController();
    const payload: VersionedValue<T> = { value, version };

    return new Promise<number>((resolve, reject) => {
      let acks = 0;
      let finished = 0;
      const total = this.replicas.length;

      for (const replica of this.replicas) {
        writeFn(replica, key, payload, controller.signal)
          .then((ok) => {
            finished += 1;
            if (ok) {
              acks += 1;
              if (acks >= this.writeQuorum) {
                controller.abort();
                resolve(acks);
                return;
              }
            }
            if (finished === total && acks < this.writeQuorum) {
              reject(new QuorumError(`Неуспешен Write Quorum: получени ${acks} от нужни ${this.writeQuorum}.`));
            }
          })
          .catch(() => {
            finished += 1;
            if (finished === total && acks < this.writeQuorum) {
              reject(new QuorumError(`Неуспешен Write Quorum: получени ${acks} от нужни ${this.writeQuorum}.`));
            }
          });
      }
    });
  }

  async read(
    key: string,
    readFn: (
      replica: string,
      key: string,
      signal: AbortSignal
    ) => Promise<VersionedValue<T> | undefined>
  ): Promise<VersionedValue<T> | undefined> {
    const controller = new AbortController();

    return new Promise<VersionedValue<T> | undefined>((resolve, reject) => {
      const responses: Array<VersionedValue<T> | undefined> = [];
      let finished = 0;
      const total = this.replicas.length;

      for (const replica of this.replicas) {
        readFn(replica, key, controller.signal)
          .then((res) => {
            finished += 1;
            responses.push(res);
            if (responses.length >= this.readQuorum) {
              controller.abort();
              const valid = responses.filter((r): r is VersionedValue<T> => r !== undefined);
              if (valid.length === 0) {
                resolve(undefined);
                return;
              }
              valid.sort((a, b) => b.version - a.version);
              resolve(valid[0]);
              return;
            }
            if (finished === total && responses.length < this.readQuorum) {
              reject(new QuorumError(`Неуспешен Read Quorum: получени ${responses.length} от нужни ${this.readQuorum}.`));
            }
          })
          .catch(() => {
            finished += 1;
            if (finished === total && responses.length < this.readQuorum) {
              reject(new QuorumError(`Неуспешен Read Quorum: получени ${responses.length} от нужни ${this.readQuorum}.`));
            }
          });
      }
    });
  }
}
```

---

## 4. Продукционни Инструменти в Node.js Екосистемата

* **`etcd3`:** Официален gRPC клиент за **etcd v3** в Node.js с вградена поддръжка на **Leases (`lease.grant` + автоматичен keep-alive)**, **Leader Election (`election`)**, Compare-And-Swap транзакции и Watch потоци.
* **`redlock` (`ioredis`):** Популярна библиотека за разпределено заключване в Redis. Важно е да се използва за **Efficiency locks** или в комбинация с атомарен Redis `INCR` fencing counter, проверяван от базата данни.
* **`node-zookeeper-client`:** Клиент за **Apache ZooKeeper** (ZAB протокол) за управление на конфигурация, клъстерно членство и ефимерни възли (`EPHEMERAL_SEQUENTIAL`).

---

## 5. Unit Тестове (`node:test` + `node:assert`)

```typescript
import test from "node:test";
import assert from "node:assert/strict";

test("FencedLockCoordinator предотвратява Split-Brain след GC пауза", () => {
  let fakeNow = 100_000;
  const coordinator = new FencedLockCoordinator(() => fakeNow);
  const storage = new FencedKeyValueStore<string>();

  // 1. Клиент А придобива lease за 10s и получава fencingToken = 1
  const leaseA = coordinator.tryAcquire("account:99", "worker-A", 10_000);
  assert.ok(leaseA !== null);
  assert.equal(leaseA.fencingToken, 1);

  // 2. Клиент А попада в 15s пауза -> lease изтича
  fakeNow += 15_000;

  // 3. Клиент Б придобива нов lease и получава fencingToken = 2
  const leaseB = coordinator.tryAcquire("account:99", "worker-B", 10_000);
  assert.ok(leaseB !== null);
  assert.equal(leaseB.fencingToken, 2);

  // 4. Клиент Б записва успешно с token = 2
  storage.write("account:99", "balance=500", leaseB.fencingToken);
  assert.equal(storage.read("account:99"), "balance=500");

  // 5. Клиент А се събужда и опитва да презапише със стария token = 1 -> отхвърлен!
  assert.throws(
    () => storage.write("account:99", "balance=0", leaseA.fencingToken),
    StaleFencingTokenError
  );
  assert.equal(storage.read("account:99"), "balance=500");
});

test("VectorClock открива причинно-следствени връзки и конкурентни конфликти", () => {
  const vcA = new VectorClock().tick("node-1");
  const vcB = vcA.tick("node-2");

  assert.equal(vcA.compare(vcB), CausalRelation.Before);
  assert.equal(vcB.compare(vcA), CausalRelation.After);

  // Два независими записа от vcA -> конкурентен конфликт!
  const branch1 = vcA.tick("node-1"); // { "node-1": 2 }
  const branch2 = vcA.tick("node-3"); // { "node-1": 1, "node-3": 1 }

  assert.equal(branch1.compare(branch2), CausalRelation.Concurrent);
  const merged = branch1.merge(branch2).tick("node-1");
  assert.deepEqual(merged.toRecord(), { "node-1": 3, "node-3": 1 });
});

test("QuorumCoordinator успява въпреки бавна или паднала реплика", async () => {
  const replicas = ["replica-1", "replica-2", "replica-3"];
  const quorum = new QuorumCoordinator<string>(replicas, 2, 2);

  const store = new Map<string, VersionedValue<string>>();

  const acks = await quorum.write("order:1", "PAID", 5, async (replica, key, payload) => {
    if (replica === "replica-3") {
      throw new Error("Replica 3 е недостъпна");
    }
    store.set(`${replica}:${key}`, payload);
    return true;
  });
  assert.equal(acks, 2);

  // replica-1 има стара версия (v=3), а replica-2 има новата (v=5)
  store.set("replica-1:order:1", { value: "PENDING", version: 3 });

  const result = await quorum.read("order:1", async (replica, key, signal) => {
    if (replica === "replica-3") {
      return new Promise<undefined>((resolve) => {
        signal.addEventListener("abort", () => resolve(undefined), { once: true });
      });
    }
    return store.get(`${replica}:${key}`);
  });

  assert.deepEqual(result, { value: "PAID", version: 5 });
});
```

---

[⬅️ Предишна](09-02-Consensus-And-Distributed-Coordination-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-04-Consensus-And-Distributed-Coordination-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
