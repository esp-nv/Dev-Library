[⬅️ Предишна](02-02-GraphQL-Schema-DataLoader-And-Protection-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-04-GraphQL-Schema-DataLoader-And-Protection-Java.md)

---

# 🟨 02-03. GraphQL Schema, Resolvers, Batching (DataLoader) & Query Protection — JavaScript / Node.js

**Резюме:** Продукционна имплементация на ключовите GraphQL механизми в **JavaScript / Node.js 20+ (ESM)**. Покрива асинхронен **`AsyncDataLoader`** с `queueMicrotask` coalescing и per-request кеширане за елиминиране на **проблема N+1**, **Query Depth & Complexity Guard (`QueryProtectionGuard`)**, интеграция с **Apollo Server 4** и изолирани **`node:test`** тестове.

---

## 1. Асинхронен Batching `DataLoader` (`queueMicrotask`)

Обединява всички конкурентни `.load(key)` повиквания в рамките на текущата microtask вълна в единично извикване на `batchLoadFn(keys)`, като пази кеш само за живота на текущата HTTP заявка:

```javascript
export class DataLoaderError extends Error {
  constructor(message) {
    super(message);
    this.name = "DataLoaderError";
  }
}

export class AsyncDataLoader {
  constructor(batchLoadFn, { maxBatchSize = 100 } = {}) {
    if (typeof batchLoadFn !== "function") {
      throw new TypeError("batchLoadFn трябва да бъде функция.");
    }
    if (!Number.isInteger(maxBatchSize) || maxBatchSize <= 0) {
      throw new RangeError("maxBatchSize трябва да бъде положително цяло число.");
    }
    this.batchLoadFn = batchLoadFn;
    this.maxBatchSize = maxBatchSize;
    this.cache = new Map();
    this.queue = [];
    this.dispatchScheduled = false;
  }

  load(key) {
    const cached = this.cache.get(key);
    if (cached !== undefined) {
      return cached;
    }

    let resolveFn;
    let rejectFn;
    const promise = new Promise((resolve, reject) => {
      resolveFn = resolve;
      rejectFn = reject;
    });

    this.cache.set(key, promise);
    this.queue.push({ key, resolve: resolveFn, reject: rejectFn });

    if (!this.dispatchScheduled) {
      this.dispatchScheduled = true;
      queueMicrotask(() => this.#dispatch());
    }

    return promise;
  }

  clear(key = undefined) {
    if (key === undefined) {
      this.cache.clear();
    } else {
      this.cache.delete(key);
    }
  }

  #dispatch() {
    this.dispatchScheduled = false;
    if (this.queue.length === 0) {
      return;
    }

    const batch = this.queue.splice(0, this.queue.length);
    for (let offset = 0; offset < batch.length; offset += this.maxBatchSize) {
      const chunk = batch.slice(offset, offset + this.maxBatchSize);
      void this.#executeChunk(chunk);
    }
  }

  async #executeChunk(chunk) {
    const keys = chunk.map((item) => item.key);
    try {
      const values = await this.batchLoadFn(keys);
      if (!Array.isArray(values) || values.length !== keys.length) {
        throw new DataLoaderError(
          `batchLoadFn върна ${Array.isArray(values) ? values.length : "невалиден"} елемента за ${keys.length} ключа.`
        );
      }

      for (let i = 0; i < chunk.length; i += 1) {
        chunk[i].resolve(values[i]);
      }
    } catch (error) {
      for (const item of chunk) {
        this.cache.delete(item.key);
        item.reject(error);
      }
    }
  }
}
```

---

## 2. Защита от Дълбоки и Сложни Заявки (`QueryProtectionGuard`)

Анализира селекционното дърво на заявката **преди** изпълнение на резолвърите и отхвърля заявки, които надвишават максималната дълбочина (`maxDepth`) или ценовия бюджет (`maxComplexity`):

```javascript
export class GraphQLSecurityError extends Error {
  constructor(code, message) {
    super(message);
    this.name = "GraphQLSecurityError";
    this.code = code;
  }
}

export class QueryProtectionGuard {
  constructor({
    maxDepth = 6,
    maxComplexity = 1000,
    fieldWeights = {},
    listMultipliers = {},
  } = {}) {
    this.maxDepth = maxDepth;
    this.maxComplexity = maxComplexity;
    this.fieldWeights = fieldWeights;
    this.listMultipliers = listMultipliers;
  }

  validate(roots) {
    let maxSeenDepth = 0;
    let totalCost = 0;

    for (const root of roots) {
      const { depth, cost } = this.#inspect(root, 1);
      maxSeenDepth = Math.max(maxSeenDepth, depth);
      totalCost += cost;
    }

    if (maxSeenDepth > this.maxDepth) {
      throw new GraphQLSecurityError(
        "QUERY_MAX_DEPTH_EXCEEDED",
        `Дълбочината на заявката (${maxSeenDepth}) надвишава лимита (${this.maxDepth}).`
      );
    }

    if (totalCost > this.maxComplexity) {
      throw new GraphQLSecurityError(
        "QUERY_MAX_COMPLEXITY_EXCEEDED",
        `Сложността на заявката (${totalCost}) надвишава бюджета (${this.maxComplexity}).`
      );
    }

    return { depth: maxSeenDepth, complexity: totalCost };
  }

  #inspect(node, currentDepth) {
    const baseWeight = this.fieldWeights[node.name] ?? 1;
    let multiplier = 1;

    const argName = this.listMultipliers[node.name];
    if (argName !== undefined && node.arguments) {
      const rawArg = node.arguments[argName] ?? 10;
      if (Number.isInteger(rawArg) && rawArg > 0) {
        multiplier = rawArg;
      }
    }

    const children = node.children ?? [];
    if (children.length === 0) {
      return { depth: currentDepth, cost: baseWeight };
    }

    let deepestBranch = currentDepth;
    let childrenCost = 0;

    for (const child of children) {
      const result = this.#inspect(child, currentDepth + 1);
      deepestBranch = Math.max(deepestBranch, result.depth);
      childrenCost += result.cost;
    }

    return {
      depth: deepestBranch,
      cost: baseWeight + multiplier * childrenCost,
    };
  }
}
```

---

## 3. Продукционна Интеграция с Apollo Server 4

В **Apollo Server 4** контекстната фабрика (`context: async () => ...`) създава чисто нови `DataLoader` инстанции за всяка HTTP заявка, а `introspection` се изключва в продукция:

```javascript
// Примерен скелет за Apollo Server 4 (npm install @apollo/server graphql)
import { ApolloServer } from "@apollo/server";
import { startStandaloneServer } from "@apollo/server/standalone";

const typeDefs = `#graphql
  type Customer {
    id: ID!
    email: String!
    fullName: String!
  }

  type Order {
    id: ID!
    totalAmount: Float!
    currency: String!
    customer: Customer!
  }

  input CreateOrderInput {
    customerId: ID!
    totalAmount: Float!
    currency: String!
  }

  type CreateOrderSuccess {
    order: Order!
  }

  type CreateOrderFailure {
    code: String!
    message: String!
  }

  union CreateOrderPayload = CreateOrderSuccess | CreateOrderFailure

  type Query {
    orders: [Order!]!
  }

  type Mutation {
    createOrder(input: CreateOrderInput!): CreateOrderPayload!
  }
`;

const resolvers = {
  CreateOrderPayload: {
    __resolveType(obj) {
      return obj.order ? "CreateOrderSuccess" : "CreateOrderFailure";
    },
  },
  Order: {
    customer(parent, _args, context) {
      return context.loaders.customerLoader.load(parent.customerId);
    },
  },
  Query: {
    orders() {
      return [
        { id: "ord-1", customerId: "cust-10", totalAmount: 49.9, currency: "EUR" },
        { id: "ord-2", customerId: "cust-20", totalAmount: 89.0, currency: "EUR" },
        { id: "ord-3", customerId: "cust-10", totalAmount: 15.5, currency: "EUR" },
      ];
    },
  },
  Mutation: {
    createOrder(_parent, { input }) {
      if (input.totalAmount <= 0) {
        return {
          code: "INVALID_AMOUNT",
          message: "Сумата на поръчката трябва да бъде положителна.",
        };
      }
      return {
        order: {
          id: "ord-100",
          customerId: input.customerId,
          totalAmount: input.totalAmount,
          currency: input.currency,
        },
      };
    },
  },
};

const server = new ApolloServer({
  typeDefs,
  resolvers,
  introspection: process.env.NODE_ENV !== "production",
});

// Per-request DataLoader инициализация:
// await startStandaloneServer(server, {
//   context: async () => ({
//     loaders: {
//       customerLoader: new AsyncDataLoader(async (ids) =>
//         ids.map((id) => ({ id, email: `${id}@example.com`, fullName: `Client ${id}` }))
//       ),
//     },
//   }),
// });
```

---

## 4. Unit Тестове (`node:test`)

```javascript
import { describe, it } from "node:test";
import assert from "node:assert/strict";

describe("GraphQL Primitives", () => {
  it("AsyncDataLoader batches microtask calls and caches per request", async () => {
    const batchCalls = [];

    const loader = new AsyncDataLoader(async (ids) => {
      batchCalls.push(ids);
      const db = new Map([
        ["c1", { id: "c1", name: "Иван Петров" }],
        ["c2", { id: "c2", name: "Мария Георгиева" }],
      ]);
      return ids.map((id) => db.get(id) ?? null);
    });

    // 4 паралелни повиквания в един tick (2 уникални + 1 дубликат + 1 липсващ)
    const [r1, r2, r3, r4] = await Promise.all([
      loader.load("c1"),
      loader.load("c2"),
      loader.load("c1"),
      loader.load("missing"),
    ]);

    assert.equal(batchCalls.length, 1);
    assert.deepEqual(batchCalls[0], ["c1", "c2", "missing"]);
    assert.deepEqual(r1, { id: "c1", name: "Иван Петров" });
    assert.deepEqual(r2, { id: "c2", name: "Мария Георгиева" });
    assert.strictEqual(r3, r1);
    assert.equal(r4, null);
  });

  it("QueryProtectionGuard rejects excessive depth and complexity", () => {
    const guard = new QueryProtectionGuard({
      maxDepth: 3,
      maxComplexity: 50,
      fieldWeights: { orders: 5, customer: 2 },
      listMultipliers: { orders: "first" },
    });

    // 1. Валидна заявка: дълбочина 3, цена = 5 + 5 * (1 + (2 + 1)) = 25 <= 50
    const validTree = [
      {
        name: "orders",
        arguments: { first: 5 },
        children: [
          { name: "id" },
          { name: "customer", children: [{ name: "email" }] },
        ],
      },
    ];

    assert.deepEqual(guard.validate(validTree), { depth: 3, complexity: 25 });

    // 2. Превишена дълбочина (4 > 3)
    const tooDeep = [
      {
        name: "orders",
        children: [
          {
            name: "customer",
            children: [
              {
                name: "orders",
                children: [{ name: "id" }],
              },
            ],
          },
        ],
      },
    ];
    assert.throws(
      () => guard.validate(tooDeep),
      (err) => err instanceof GraphQLSecurityError && err.code === "QUERY_MAX_DEPTH_EXCEEDED"
    );

    // 3. Превишена сложност: orders(first: 40) -> 5 + 40 * (1 + 2) = 125 > 50
    const tooExpensive = [
      {
        name: "orders",
        arguments: { first: 40 },
        children: [{ name: "id" }, { name: "customer" }],
      },
    ];
    assert.throws(
      () => guard.validate(tooExpensive),
      (err) => err instanceof GraphQLSecurityError && err.code === "QUERY_MAX_COMPLEXITY_EXCEEDED"
    );
  });
});
```

---

[⬅️ Предишна](02-02-GraphQL-Schema-DataLoader-And-Protection-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-04-GraphQL-Schema-DataLoader-And-Protection-Java.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
