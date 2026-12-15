[⬅️ Предишна](07-02-Distributed-Caching-And-Consistency-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-04-Distributed-Caching-And-Consistency-Java.md)

---

# 🟨 07-03. Distributed Caching & Consistency — TypeScript / Node.js 20+

**Резюме:** Продукционна имплементация на шаблоните за разпределено кеширане и съгласуваност в **TypeScript / Node.js 20+**. Покрива **Cache-Aside с TTL Jitter** (защита от Cache Avalanche) и **Negative Caching** (защита от Cache Penetration), асинхронен **Singleflight / Request Coalescing** (защита от Cache Stampede чрез споделяне на `Promise<T>` в `Map`), **Consistent Hashing Ring с Virtual Nodes** за шардиране на кеш сървъри, модерни Node.js инструменти (**`ioredis`**, **`node-redis`**, **`lru-cache`**, **`bentocache`**) и изолирани **`node:test`** тестове.

---

## 1. Cache-Aside с TTL Jitter & Negative Caching

За да предотвратим **Cache Avalanche** (едновременно изтичане на хиляди ключове) и **Cache Penetration** (заявки за несъществуващи ID-та, които удрят директно БД), добавяме случаен **TTL Jitter** и уникален `Symbol("NULL_SENTINEL")` с кратък TTL:

```typescript
const NULL_SENTINEL = Symbol("NULL_SENTINEL");

interface CacheEntry<T> {
  value: T | typeof NULL_SENTINEL;
  expiresAt: number;
}

export interface ResilientCacheOptions {
  baseTtlMs?: number;
  jitterMs?: number;
  nullTtlMs?: number;
  now?: () => number;
  random?: () => number;
}

export class ResilientCacheAside<T> {
  private readonly baseTtlMs: number;
  private readonly jitterMs: number;
  private readonly nullTtlMs: number;
  private readonly now: () => number;
  private readonly random: () => number;
  private readonly store = new Map<string, CacheEntry<T>>();

  constructor(options: ResilientCacheOptions = {}) {
    this.baseTtlMs = options.baseTtlMs ?? 60_000;
    this.jitterMs = options.jitterMs ?? 10_000;
    this.nullTtlMs = options.nullTtlMs ?? 15_000;
    this.now = options.now ?? (() => Date.now());
    this.random = options.random ?? (() => Math.random());
  }

  async getOrLoad(key: string, loader: (key: string) => Promise<T | null>): Promise<T | null> {
    const currentTime = this.now();
    const entry = this.store.get(key);

    if (entry !== undefined && entry.expiresAt > currentTime) {
      return entry.value === NULL_SENTINEL ? null : entry.value;
    }

    // Cache Miss или изтекъл TTL -> зареждаме от БД
    const loaded = await loader(key);
    if (loaded === null) {
      // Negative Caching: предпазва БД от повторни заявки за липсващ ключ
      this.store.set(key, {
        value: NULL_SENTINEL,
        expiresAt: currentTime + this.nullTtlMs,
      });
      return null;
    }

    const effectiveTtl = this.baseTtlMs + this.random() * this.jitterMs;
    this.store.set(key, {
      value: loaded,
      expiresAt: currentTime + effectiveTtl,
    });
    return loaded;
  }

  invalidate(key: string): void {
    this.store.delete(key);
  }
}
```

---

## 2. Singleflight / Request Coalescing (Защита от Cache Stampede)

В еднонишковия Event Loop на Node.js 500 паралелни HTTP заявки за един и същ горещ ключ могат да стартират 500 едновременни заявки към БД. **AsyncSingleflight** съхранява текущия `Promise<T>` в `Map` и го споделя с всички чакащи извиквания:

```typescript
export class AsyncSingleflight<T> {
  private readonly inFlight = new Map<string, Promise<T>>();

  async do(key: string, loader: () => Promise<T>): Promise<T> {
    const existing = this.inFlight.get(key);
    if (existing !== undefined) {
      return existing;
    }

    const promise = (async () => {
      try {
        return await loader();
      } finally {
        this.inFlight.delete(key);
      }
    })();

    this.inFlight.set(key, promise);
    return promise;
  }
}
```

---

## 3. Consistent Hashing Ring с Virtual Nodes

Разпределя ключовете върху 32-битов логически пръстен с двоично търсене ($O(\log(V \cdot N))$). При добавяне или премахване на кеш сървър се преместват само $\approx 1/N$ от ключовете:

```typescript
import { createHash } from "node:crypto";

export class ConsistentHashRing {
  private readonly virtualNodes: number;
  private readonly ring = new Map<number, string>();
  private sortedHashes: number[] = [];

  constructor(virtualNodes = 100) {
    if (virtualNodes <= 0) {
      throw new RangeError("virtualNodes трябва да е положително число.");
    }
    this.virtualNodes = virtualNodes;
  }

  private static computeHash(value: string): number {
    const digest = createHash("md5").update(value, "utf8").digest();
    return digest.readUInt32BE(0);
  }

  addNode(node: string): void {
    for (let i = 0; i < this.virtualNodes; i++) {
      const hash = ConsistentHashRing.computeHash(`${node}#vn${i}`);
      if (!this.ring.has(hash)) {
        this.ring.set(hash, node);
      }
    }
    this.sortedHashes = Array.from(this.ring.keys()).sort((a, b) => a - b);
  }

  removeNode(node: string): void {
    for (const [hash, owner] of this.ring.entries()) {
      if (owner === node) {
        this.ring.delete(hash);
      }
    }
    this.sortedHashes = Array.from(this.ring.keys()).sort((a, b) => a - b);
  }

  getNode(key: string): string {
    if (this.sortedHashes.length === 0) {
      throw new Error("Няма налични възли в пръстена.");
    }

    const keyHash = ConsistentHashRing.computeHash(key);
    let low = 0;
    let high = this.sortedHashes.length - 1;
    let idx = 0;

    while (low <= high) {
      const mid = (low + high) >>> 1;
      if (this.sortedHashes[mid] >= keyHash) {
        idx = mid;
        high = mid - 1;
      } else {
        low = mid + 1;
      }
    }

    return this.ring.get(this.sortedHashes[idx])!;
  }
}
```

---

## 4. Продукционни Инструменти в Node.js Екосистемата

* **`ioredis` & `redis` (`node-redis`):** Стандартните високопроизводителни клиенти за Redis/Valkey с поддръжка на **Redis Cluster**, **Sentinel**, **Pipelining**, **Lua скриптове** (`defineCommand`) и **Client-Side Caching**.
* **`lru-cache` (isaacs):** Изключително бърз L1 in-memory кеш за Node.js с поддръжка на `fetchMethod` (вграден Singleflight / Request Coalescing) и `allowStale`.
* **`bentocache`:** Модерна многослойна (L1 Memory + L2 Redis) кеш библиотека за Node.js/TypeScript с вградена защита от Cache Stampede, Grace Periods (Fail-Safe) и Bus синхронизация между процеси.

---

## 5. Unit Тестове (`node:test` + `node:assert`)

```typescript
import test from "node:test";
import assert from "node:assert/strict";
import { setTimeout as delay } from "node:timers/promises";

test("ResilientCacheAside прилага TTL jitter и Negative Caching", async () => {
  let fakeNow = 100_000;
  let dbCalls = 0;

  const fakeDb = async (key: string): Promise<string | null> => {
    dbCalls++;
    return key === "user:1" ? "user-profile-data" : null;
  };

  const cache = new ResilientCacheAside<string>({
    baseTtlMs: 60_000,
    jitterMs: 10_000,
    nullTtlMs: 15_000,
    now: () => fakeNow,
    random: () => 0.5, // Детерминистичен jitter +5s -> общ TTL = 65s
  });

  // 1. Съществуващ ключ -> зарежда се веднъж и важи 65 секунди
  assert.equal(await cache.getOrLoad("user:1", fakeDb), "user-profile-data");
  assert.equal(await cache.getOrLoad("user:1", fakeDb), "user-profile-data");
  assert.equal(dbCalls, 1);

  fakeNow += 61_000; // Все още валиден заради +5s jitter
  assert.equal(await cache.getOrLoad("user:1", fakeDb), "user-profile-data");
  assert.equal(dbCalls, 1);

  fakeNow += 5_000; // Изтекъл (66s > 65s)
  assert.equal(await cache.getOrLoad("user:1", fakeDb), "user-profile-data");
  assert.equal(dbCalls, 2);

  // 2. Несъществуващ ключ -> Negative Caching за 15 секунди
  assert.equal(await cache.getOrLoad("user:999", fakeDb), null);
  assert.equal(await cache.getOrLoad("user:999", fakeDb), null);
  assert.equal(dbCalls, 3);
});

test("AsyncSingleflight обединява паралелни заявки (Request Coalescing)", async () => {
  const sf = new AsyncSingleflight<string>();
  let dbLoads = 0;

  const slowDbQuery = async (): Promise<string> => {
    dbLoads++;
    await delay(25);
    return "computed-value";
  };

  const results = await Promise.all(
    Array.from({ length: 20 }, () => sf.do("hot-key", slowDbQuery))
  );

  assert.equal(dbLoads, 1);
  assert.ok(results.every((r) => r === "computed-value"));
});

test("ConsistentHashRing минимизира преразпределянето на ключове", () => {
  const ring = new ConsistentHashRing(150);
  ring.addNode("redis-node-1");
  ring.addNode("redis-node-2");
  ring.addNode("redis-node-3");

  const keys = Array.from({ length: 1000 }, (_, i) => `session:${i}`);
  const before = new Map(keys.map((k) => [k, ring.getNode(k)]));

  // Добавяме 4-ти възел -> очакваме ~25% преразпределени ключове
  ring.addNode("redis-node-4");
  let moved = 0;
  for (const k of keys) {
    if (before.get(k) !== ring.getNode(k)) {
      moved++;
    }
  }

  assert.ok(moved >= 150 && moved <= 350, `Преместени ключове: ${moved}`);
});
```

---

[⬅️ Предишна](07-02-Distributed-Caching-And-Consistency-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-04-Distributed-Caching-And-Consistency-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
