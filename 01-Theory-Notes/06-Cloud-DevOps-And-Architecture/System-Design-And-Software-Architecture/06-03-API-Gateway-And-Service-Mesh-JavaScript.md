[⬅️ Предишна](06-02-API-Gateway-And-Service-Mesh-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-API-Gateway-And-Service-Mesh-Java.md)

---

# 🟨 06-03. API Gateway, BFF & Service Mesh — JavaScript / TypeScript

**Резюме:** Продукционна имплементация на шаблоните **API Gateway, BFF & Service Mesh** в **TypeScript / Node.js 20+**. Покрива **Token Bucket Rate Limiter** (с поддръжка на bursts и инжектиран часовник за детерминистично тестване), **API Gateway Router & Header Sanitizer** (HMAC верификация с `node:crypto` и защита от spoofing на `X-User-*` хедъри), асинхронен **Mobile BFF Response Aggregator** (`Promise.all`), продукционни Node.js инструменти (**Fastify / `@fastify/http-proxy`**, **Envoy / Kong**, **OpenTelemetry**) и вградени тестове с **`node:test`** и **`node:assert/strict`**.

---

## 1. Token Bucket Rate Limiter (Ограничаване на трафика)

Алгоритъмът **Token Bucket** позволява кратки пикове от заявки до размера на кофата (`capacity`) и попълва жетони с константна скорост (`refillRatePerSec`):

```typescript
interface BucketState {
  tokens: number;
  lastRefillMs: number;
}

export interface TokenBucketOptions {
  capacity: number;
  refillRatePerSec: number;
  now?: () => number;
}

export class TokenBucketRateLimiter {
  private readonly capacity: number;
  private readonly refillRatePerSec: number;
  private readonly now: () => number;
  private readonly buckets = new Map<string, BucketState>();

  constructor(options: TokenBucketOptions) {
    if (options.capacity <= 0 || options.refillRatePerSec <= 0) {
      throw new RangeError("capacity и refillRatePerSec трябва да са положителни числа.");
    }
    this.capacity = options.capacity;
    this.refillRatePerSec = options.refillRatePerSec;
    this.now = options.now ?? (() => Date.now());
  }

  allowRequest(clientKey: string, tokensCost = 1): boolean {
    const currentMs = this.now();
    let bucket = this.buckets.get(clientKey);

    if (!bucket) {
      bucket = { tokens: this.capacity, lastRefillMs: currentMs };
      this.buckets.set(clientKey, bucket);
    } else {
      const elapsedSec = Math.max(0, (currentMs - bucket.lastRefillMs) / 1000);
      bucket.tokens = Math.min(this.capacity, bucket.tokens + elapsedSec * this.refillRatePerSec);
      bucket.lastRefillMs = currentMs;
    }

    if (bucket.tokens >= tokensCost) {
      bucket.tokens -= tokensCost;
      return true;
    }

    return false;
  }
}
```

---

## 2. API Gateway Router & Auth Header Propagation

Маршрутизира заявките по най-дългия съвпадащ префикс, проверява `Bearer` токена с `crypto.timingSafeEqual` (защита от timing атаки), премахва недоверените клиентски `X-User-*` хедъри и инжектира проверени вътрешни хедъри към upstream услугата:

```typescript
import { createHmac, timingSafeEqual } from "node:crypto";

export interface GatewayRequest {
  method: string;
  path: string;
  headers: Record<string, string>;
}

export interface RoutedUpstreamRequest {
  upstreamService: string;
  targetPath: string;
  headers: Record<string, string>;
}

export class UnauthorizedGatewayError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "UnauthorizedGatewayError";
  }
}

export class RouteNotFoundError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "RouteNotFoundError";
  }
}

export type TokenVerifier = (token: string) => { userId: string; roles: string[] };

export class ApiGatewayRouter {
  private readonly orderedRoutes: Array<[string, string]>;

  constructor(
    routes: Record<string, string>,
    private readonly verifyToken: TokenVerifier
  ) {
    this.orderedRoutes = Object.entries(routes).sort(
      ([prefixA], [prefixB]) => prefixB.length - prefixA.length
    );
  }

  route(request: GatewayRequest): RoutedUpstreamRequest {
    const authHeader =
      Object.entries(request.headers).find(
        ([k]) => k.toLowerCase() === "authorization"
      )?.[1] ?? "";

    if (!authHeader.startsWith("Bearer ")) {
      throw new UnauthorizedGatewayError("Липсва валиден Bearer токен.");
    }

    const rawToken = authHeader.slice("Bearer ".length).trim();
    const { userId, roles } = this.verifyToken(rawToken);

    for (const [prefix, upstreamService] of this.orderedRoutes) {
      if (request.path === prefix || request.path.startsWith(prefix + "/")) {
        const strippedPath = request.path.slice(prefix.length) || "/";

        // Изчистваме външни X-User-* хедъри и оригиналния Authorization
        const cleanHeaders: Record<string, string> = {};
        for (const [key, value] of Object.entries(request.headers)) {
          const lower = key.toLowerCase();
          if (!lower.startsWith("x-user-") && lower !== "authorization") {
            cleanHeaders[key] = value;
          }
        }

        cleanHeaders["X-User-Id"] = userId;
        cleanHeaders["X-User-Roles"] = roles.join(",");

        return {
          upstreamService,
          targetPath: strippedPath,
          headers: cleanHeaders,
        };
      }
    }

    throw new RouteNotFoundError(`Няма конфигуриран маршрут за ${request.path}`);
  }
}

export function signDemoToken(userId: string, roles: string[], secret: Buffer): string {
  const payload = `${userId}:${roles.join(",")}`;
  const sig = createHmac("sha256", secret).update(payload).digest("hex");
  return `${payload}.${sig}`;
}

export function verifyDemoToken(
  token: string,
  secret: Buffer
): { userId: string; roles: string[] } {
  const dotIndex = token.lastIndexOf(".");
  if (dotIndex <= 0) {
    throw new UnauthorizedGatewayError("Невалиден формат на токена.");
  }

  const payload = token.slice(0, dotIndex);
  const providedSig = Buffer.from(token.slice(dotIndex + 1), "utf8");
  const expectedSig = Buffer.from(
    createHmac("sha256", secret).update(payload).digest("hex"),
    "utf8"
  );

  if (
    providedSig.length !== expectedSig.length ||
    !timingSafeEqual(providedSig, expectedSig)
  ) {
    throw new UnauthorizedGatewayError("Невалиден криптографски подпис.");
  }

  const [userId, rolesRaw = ""] = payload.split(":", 2);
  const roles = rolesRaw.split(",").filter(Boolean);
  return { userId, roles };
}
```

---

## 3. Backend for Frontend (BFF) — Паралелен Агрегатор

Използва `Promise.all`, за да извика едновременно три вътрешни микроуслуги и да трансформира данните в лек, оптимизиран за мобилни екрани JSON модел:

```typescript
export interface UserProfileDto {
  id: string;
  displayName: string;
}

export interface OrderSummaryDto {
  orderId: string;
  status: string;
}

export interface LoyaltyDto {
  points: number;
}

export interface MobileDashboardView {
  userName: string;
  activeOrdersCount: number;
  loyaltyPoints: number;
}

export class MobileBffAggregator {
  constructor(
    private readonly fetchProfile: (userId: string) => Promise<UserProfileDto>,
    private readonly fetchOrders: (userId: string) => Promise<OrderSummaryDto[]>,
    private readonly fetchLoyalty: (userId: string) => Promise<LoyaltyDto>
  ) {}

  async getDashboard(userId: string): Promise<MobileDashboardView> {
    const [profile, orders, loyalty] = await Promise.all([
      this.fetchProfile(userId),
      this.fetchOrders(userId),
      this.fetchLoyalty(userId),
    ]);

    const activeOrdersCount = orders.filter(
      (o) => o.status.toUpperCase() !== "DELIVERED"
    ).length;

    return {
      userName: profile.displayName,
      activeOrdersCount,
      loyaltyPoints: loyalty.points,
    };
  }
}
```

---

## 4. Продукционни Инструменти & Service Mesh в Node.js

* **Fastify + `@fastify/http-proxy` / `@fastify/rate-limit`:** Най-бързият стек в Node.js екосистемата за изграждане на **API Gateway** и **BFF** услуги (с вграден Redis store за разпределен Rate Limiting).
* **Undici (`fetch` / `Pool`):** Вграденият модерен HTTP клиент в Node.js 20+, който поддържа HTTP/1.1 Keep-Alive connection pooling и ниска латентност при комуникация с вътрешни микроуслуги.
* **Service Mesh (Istio / Linkerd) с Node.js:**
  * При работа зад Envoy Sidecar делегирайте mTLS, балансирането и мрежовите Retry политики на Service Mesh слоя, за да избегнете дублиране на логиката в Node.js процесите.
  * Използвайте `@opentelemetry/auto-instrumentations-node`, за да пропагирате автоматично W3C `traceparent` хедърите между входящите HTTP заявки и изходящите `undici`/`fetch` повиквания.

---

## 5. Unit Тестове (`node:test` + `node:assert/strict`)

```typescript
import test from "node:test";
import assert from "node:assert/strict";

test("TokenBucketRateLimiter allows burst and refills over time", () => {
  let currentMs = 10_000;
  const limiter = new TokenBucketRateLimiter({
    capacity: 3,
    refillRatePerSec: 1,
    now: () => currentMs,
  });

  // Позволява burst от 3 заявки
  assert.equal(limiter.allowRequest("client-1"), true);
  assert.equal(limiter.allowRequest("client-1"), true);
  assert.equal(limiter.allowRequest("client-1"), true);
  assert.equal(limiter.allowRequest("client-1"), false);

  // След 2 секунди се възстановяват 2 жетона
  currentMs += 2_000;
  assert.equal(limiter.allowRequest("client-1"), true);
  assert.equal(limiter.allowRequest("client-1"), true);
  assert.equal(limiter.allowRequest("client-1"), false);
});

test("ApiGatewayRouter strips spoofed headers and routes upstream", () => {
  const secret = Buffer.from("super-secret-signing-key", "utf8");
  const token = signDemoToken("usr-42", ["CUSTOMER", "VIP"], secret);

  const router = new ApiGatewayRouter(
    { "/api/orders": "http://orders-service:8080" },
    (t) => verifyDemoToken(t, secret)
  );

  const routed = router.route({
    method: "GET",
    path: "/api/orders/123",
    headers: {
      Authorization: `Bearer ${token}`,
      "X-User-Id": "attacker-admin-spoof",
      Accept: "application/json",
    },
  });

  assert.equal(routed.upstreamService, "http://orders-service:8080");
  assert.equal(routed.targetPath, "/123");
  assert.equal(routed.headers["X-User-Id"], "usr-42");
  assert.equal(routed.headers["X-User-Roles"], "CUSTOMER,VIP");
  assert.equal("Authorization" in routed.headers, false);
});

test("MobileBffAggregator aggregates microservices concurrently", async () => {
  const bff = new MobileBffAggregator(
    async (uid) => ({ id: uid, displayName: "Elena" }),
    async () => [
      { orderId: "O1", status: "SHIPPED" },
      { orderId: "O2", status: "DELIVERED" },
    ],
    async () => ({ points: 450 })
  );

  const dashboard = await bff.getDashboard("usr-42");

  assert.deepEqual(dashboard, {
    userName: "Elena",
    activeOrdersCount: 1,
    loyaltyPoints: 450,
  });
});
```

---

[⬅️ Предишна](06-02-API-Gateway-And-Service-Mesh-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-API-Gateway-And-Service-Mesh-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

    },
  });

