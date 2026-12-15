[⬅️ Предишна](08-02-Rate-Limiting-And-Load-Shedding-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-04-Rate-Limiting-And-Load-Shedding-Java.md)

---

# 🟨 08-03. Rate Limiting & Load Shedding — TypeScript / Node.js 20+

**Резюме:** Продукционна имплементация на шаблоните за контрол на трафика и самозащита на сървъри в **TypeScript / Node.js 20+**. Покрива **Token Bucket Rate Limiter** с поддръжка на burst и изчисляване на `retryAfterMs`, **Sliding Window Counter** с $O(1)$ памет срещу Boundary Burst ефекта, **Priority-Based Adaptive Load Shedder (AIMD + Concurrency Limit)** за защита на Event Loop и микросървиса при претоварване, продукционни Node.js инструменти (**`rate-limiter-flexible`**, **`@fastify/rate-limit`**, **`ioredis` + Lua**) и изолирани **`node:test`** тестове.

---

## 1. Token Bucket Rate Limiter (с Burst и `retryAfterMs`)

Позволява кратки пикове до `capacity`, докато дългосрочната скорост е ограничена до `refillRatePerSec` жетона в секунда. При отхвърляне изчислява точното време за изчакване (`retryAfterMs`):

```typescript
export interface RateLimitDecision {
  allowed: boolean;
  remaining: number;
  retryAfterMs: number;
}

interface BucketState {
  tokens: number;
  lastRefillMs: number;
}

export class TokenBucketLimiter {
  private readonly capacity: number;
  private readonly refillRatePerSec: number;
  private readonly now: () => number;
  private readonly buckets = new Map<string, BucketState>();

  constructor(
    capacity: number,
    refillRatePerSec: number,
    now: () => number = () => Date.now()
  ) {
    if (capacity <= 0 || refillRatePerSec <= 0) {
      throw new RangeError("capacity и refillRatePerSec трябва да са > 0.");
    }
    this.capacity = capacity;
    this.refillRatePerSec = refillRatePerSec;
    this.now = now;
  }

  allow(key: string, cost = 1): RateLimitDecision {
    if (cost <= 0) {
      throw new RangeError("cost трябва да е > 0.");
    }

    const currentTime = this.now();
    const state = this.buckets.get(key) ?? {
      tokens: this.capacity,
      lastRefillMs: currentTime,
    };

    const elapsedSec = Math.max(0, (currentTime - state.lastRefillMs) / 1000);
    let tokens = Math.min(this.capacity, state.tokens + elapsedSec * this.refillRatePerSec);

    if (tokens >= cost) {
      tokens -= cost;
      this.buckets.set(key, { tokens, lastRefillMs: currentTime });
      return { allowed: true, remaining: tokens, retryAfterMs: 0 };
    }

    this.buckets.set(key, { tokens, lastRefillMs: currentTime });
    const deficit = cost - tokens;
    const retryAfterMs = Math.ceil((deficit / this.refillRatePerSec) * 1000);
    return { allowed: false, remaining: tokens, retryAfterMs };
  }
}
```

---

## 2. Sliding Window Counter ($O(1)$ Памет)

Избягва двойния пик на границата между два фиксирани прозореца (**Boundary Burst**), като претегля брояча на предишния прозорец спрямо изминалото време в текущия прозорец:

```typescript
interface WindowState {
  currentWindowId: number;
  currentCount: number;
  prevWindowId: number;
  prevCount: number;
}

export class SlidingWindowCounterLimiter {
  private readonly limit: number;
  private readonly windowMs: number;
  private readonly now: () => number;
  private readonly state = new Map<string, WindowState>();

  constructor(
    limit: number,
    windowMs: number,
    now: () => number = () => Date.now()
  ) {
    if (limit <= 0 || windowMs <= 0) {
      throw new RangeError("limit и windowMs трябва да са > 0.");
    }
    this.limit = limit;
    this.windowMs = windowMs;
    this.now = now;
  }

  allow(key: string): RateLimitDecision {
    const currentTime = this.now();
    const windowId = Math.floor(currentTime / this.windowMs);
    const elapsedInWindow = currentTime - windowId * this.windowMs;
    const prevWeight = 1 - elapsedInWindow / this.windowMs;

    let entry = this.state.get(key);
    if (entry === undefined) {
      entry = {
        currentWindowId: windowId,
        currentCount: 0,
        prevWindowId: windowId - 1,
        prevCount: 0,
      };
    } else if (entry.currentWindowId !== windowId) {
      entry = {
        prevCount: entry.currentWindowId === windowId - 1 ? entry.currentCount : 0,
        prevWindowId: windowId - 1,
        currentWindowId: windowId,
        currentCount: 0,
      };
    }

    const estimated = entry.prevCount * prevWeight + entry.currentCount;
    if (estimated + 1 <= this.limit) {
      entry.currentCount += 1;
      this.state.set(key, entry);
      const remaining = Math.max(0, this.limit - (estimated + 1));
      return { allowed: true, remaining, retryAfterMs: 0 };
    }

    this.state.set(key, entry);
    const retryAfterMs = Math.max(1, this.windowMs - elapsedInWindow);
    return { allowed: false, remaining: 0, retryAfterMs };
  }
}
```

---

## 3. Priority-Based Adaptive Load Shedder (Concurrency + AIMD)

Защитава Node.js услугата при пиков трафик чрез динамично регулиране на паралелно изпълняваните асинхронни операции (**AIMD**) и отхвърляне на нископриоритетния трафик (`LOW`, после `NORMAL`) при високо натоварване:

```typescript
export enum RequestPriority {
  Critical = 1, // Плащания, автентикация
  Normal = 2,   // Стандартен потребителски трафик
  Low = 3,      // Аналитика, фонови синхронизации
}

export class LoadSheddingError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "LoadSheddingError";
  }
}

export interface AdaptiveShedderOptions {
  initialLimit?: number;
  minLimit?: number;
  maxLimit?: number;
  targetLatencyMs?: number;
  now?: () => number;
}

export class AdaptiveLoadShedder {
  private limit: number;
  private readonly minLimit: number;
  private readonly maxLimit: number;
  private readonly targetLatencyMs: number;
  private readonly now: () => number;
  private activeCount = 0;

  constructor(options: AdaptiveShedderOptions = {}) {
    this.limit = options.initialLimit ?? 20;
    this.minLimit = options.minLimit ?? 4;
    this.maxLimit = options.maxLimit ?? 200;
    this.targetLatencyMs = options.targetLatencyMs ?? 150;
    this.now = options.now ?? (() => Date.now());
  }

  get currentLimit(): number {
    return Math.floor(this.limit);
  }

  get inFlight(): number {
    return this.activeCount;
  }

  private shouldShed(priority: RequestPriority): boolean {
    const limit = this.currentLimit;
    if (this.activeCount >= limit) {
      return true;
    }

    const utilization = this.activeCount / Math.max(1, limit);
    if (priority === RequestPriority.Low && utilization >= 0.7) {
      return true;
    }
    if (priority === RequestPriority.Normal && utilization >= 0.9) {
      return true;
    }
    return false;
  }

  async run<T>(
    action: () => Promise<T>,
    priority: RequestPriority = RequestPriority.Normal
  ): Promise<T> {
    if (this.shouldShed(priority)) {
      throw new LoadSheddingError(
        `Server overloaded (inFlight=${this.activeCount}, limit=${this.currentLimit}, priority=${RequestPriority[priority]})`
      );
    }

    this.activeCount += 1;
    const startMs = this.now();
    let failed = false;

    try {
      return await action();
    } catch (err) {
      failed = true;
      throw err;
    } finally {
      const durationMs = Math.max(0, this.now() - startMs);
      this.activeCount -= 1;
      this.adjustLimit(durationMs, failed);
    }
  }

  private adjustLimit(durationMs: number, failed: boolean): void {
    if (failed || durationMs > this.targetLatencyMs) {
      // Multiplicative Decrease
      this.limit = Math.max(this.minLimit, this.limit * 0.75);
    } else {
      // Additive Increase
      this.limit = Math.min(this.maxLimit, this.limit + 1);
    }
  }
}
```

---

## 4. Продукционни Инструменти в Node.js Екосистемата

* **`rate-limiter-flexible`:** Златният стандарт за разпределен Rate Limiting в Node.js с атомарни Lua скриптове за **Redis**, **Valkey**, **Memcached**, **PostgreSQL** и in-memory клъстери, включващ `insuranceLimiter` (автоматичен fallback при срив на Redis) и `blockDuration`.
* **`@fastify/rate-limit` & `express-rate-limit`:** Готови middleware интеграции за Fastify и Express с автоматично генериране на стандартните `Retry-After` и `RateLimit-*` HTTP заглавки.
* **`toobusy-js` / `under-pressure` (Fastify):** Специализирани библиотеки за **Load Shedding** в Node.js, които следят **Event Loop Lag** (забавяне на нишката), RSS памет и heap използване, и автоматично връщат **`503 Service Unavailable`** преди сървърът да замръзне.

---

## 5. Unit Тестове (`node:test` + `node:assert`)

```typescript
import test from "node:test";
import assert from "node:assert/strict";

test("TokenBucketLimiter позволява burst и изчислява retryAfterMs", () => {
  let fakeNow = 10_000;
  const limiter = new TokenBucketLimiter(5, 2, () => fakeNow);

  // 1. Изразходваме целия burst от 5 жетона
  for (let i = 0; i < 5; i++) {
    assert.equal(limiter.allow("client:42").allowed, true);
  }

  // 2. 6-тата заявка е отхвърлена; при 2 жетона/сек чакаме 500ms за 1 жетон
  const denied = limiter.allow("client:42");
  assert.equal(denied.allowed, false);
  assert.equal(denied.retryAfterMs, 500);

  // 3. След 1000ms се възстановяват 2 жетона
  fakeNow += 1000;
  assert.equal(limiter.allow("client:42").allowed, true);
  assert.equal(limiter.allow("client:42").allowed, true);
  assert.equal(limiter.allow("client:42").allowed, false);
});

test("SlidingWindowCounterLimiter предотвратява Boundary Burst", () => {
  let fakeNow = 0;
  const limiter = new SlidingWindowCounterLimiter(10, 10_000, () => fakeNow);

  // Изпращаме 10 заявки в края на първия прозорец (t = 9000ms)
  fakeNow = 9000;
  for (let i = 0; i < 10; i++) {
    assert.equal(limiter.allow("ip:1.2.3.4").allowed, true);
  }

  // Преминаваме в следващия прозорец (t = 11000ms -> 90% тегло от стария прозорец)
  // Оценен брой = 10 * 0.9 + 0 = 9.0 -> позволена е само 1 нова заявка вместо 10!
  fakeNow = 11_000;
  assert.equal(limiter.allow("ip:1.2.3.4").allowed, true);
  assert.equal(limiter.allow("ip:1.2.3.4").allowed, false);
});

test("AdaptiveLoadShedder приоритизира CRITICAL и адаптира лимита чрез AIMD", async () => {
  let fakeNow = 0;
  const shedder = new AdaptiveLoadShedder({
    initialLimit: 10,
    minLimit: 4,
    maxLimit: 50,
    targetLatencyMs: 100,
    now: () => fakeNow,
  });

  let releaseAll!: () => void;
  const gate = new Promise<void>((resolve) => {
    releaseAll = resolve;
  });

  // Стартираме 7 паралелни CRITICAL задачи (70% натоварване)
  const workers = Array.from({ length: 7 }, () =>
    shedder.run(() => gate, RequestPriority.Critical)
  );

  // При 70% натоварване LOW се отхвърля, но NORMAL минава
  await assert.rejects(
    () => shedder.run(async () => "low", RequestPriority.Low),
    LoadSheddingError
  );

  const normalResult = await shedder.run(async () => "ok", RequestPriority.Normal);
  assert.equal(normalResult, "ok");

  // Симулираме висока латентност (500ms > 100ms) -> AIMD намалява лимита (10 * 0.75 = 7)
  fakeNow += 500;
  releaseAll();
  await Promise.all(workers);

  assert.ok(shedder.currentLimit < 10, `Очакван намален лимит, получен: ${shedder.currentLimit}`);
});
```

---

[⬅️ Предишна](08-02-Rate-Limiting-And-Load-Shedding-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-04-Rate-Limiting-And-Load-Shedding-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
