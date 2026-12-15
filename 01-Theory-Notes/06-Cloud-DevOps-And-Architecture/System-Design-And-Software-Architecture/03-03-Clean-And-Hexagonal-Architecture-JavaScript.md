[⬅️ Предишна](03-02-Clean-And-Hexagonal-Architecture-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-Clean-And-Hexagonal-Architecture-Java.md)

---

# 🟨 03-03. Clean & Hexagonal Architecture — JavaScript & TypeScript

**Резюме:** Пълна практическа имплементация на **Hexagonal Architecture (Ports & Adapters)** в **TypeScript и Node.js**. Покрива чиста структура на папките, неизменяеми **Value Objects (`Money`)** и капсулирани **Domain Entities (`Order`)**, **Inbound & Outbound Ports** чрез TypeScript интерфейси, **Express / Fastify Driving Adapter**, **Driven Adapters** и изолирани тестове с **Vitest / Jest**.

---

## 1. Структура на проекта (Hexagonal Layout)

```text
orders-service/
├── src/
│   ├── domain/                  # 1. ЯДРО: Нулеви външни npm пакети!
│   │   ├── errors.ts            # DomainError, InvalidOrderError
│   │   └── order.ts             # Money (Value Object) & Order (Entity)
│   ├── application/             # 2. USE CASES & PORTS: Зависи само от domain/
│   │   ├── ports/
│   │   │   ├── inbound.ts       # Driving Port (PlaceOrderUseCase)
│   │   │   └── outbound.ts      # Driven Ports (OrderRepository, PaymentGateway)
│   │   └── place-order.service.ts
│   ├── adapters/                # 3. АДАПТЕРИ: Зависи от application/ и domain/
│   │   ├── inbound/
│   │   │   └── http-router.ts   # Driving Adapter (Express Router)
│   │   └── outbound/
│   │       ├── postgres-repo.ts # Driven Adapter (DB имплементация)
│   │       └── stripe-client.ts # Driven Adapter (Външен платежен API)
│   └── main.ts                  # 4. COMPOSITION ROOT: Pure DI сглобяване
└── tests/
    └── place-order.test.ts      # Бързи Unit тестове без HTTP сървър и БД
```

---

## 2. Domain Layer (`src/domain/errors.ts` & `src/domain/order.ts`)

Домейн слоят съдържа само чист TypeScript без Express, Prisma или Axios. Конструкторите валидират инвариантите, така че невалиден обект не може да съществува:

```typescript
// src/domain/errors.ts
export class DomainError extends Error {
  constructor(message: string) {
    super(message);
    this.name = new.target.name;
  }
}

export class InvalidOrderError extends DomainError {}


// src/domain/order.ts
import { randomUUID } from "node:crypto";
import { InvalidOrderError } from "./errors.js";

export type OrderStatus = "PENDING" | "PAID";

export class Money {
  public readonly amount: number;
  public readonly currency: string;

  constructor(amount: number, currency = "EUR") {
    if (!Number.isFinite(amount) || amount <= 0) {
      throw new InvalidOrderError("Сумата трябва да бъде положително число.");
    }
    if (!currency.trim()) {
      throw new InvalidOrderError("Валутата е задължителна.");
    }
    this.amount = amount;
    this.currency = currency.toUpperCase();
  }
}

export class Order {
  public readonly id: string;
  public readonly customerEmail: string;
  public readonly total: Money;
  private _status: OrderStatus;

  constructor(customerEmail: string, total: Money, id?: string, status: OrderStatus = "PENDING") {
    if (!customerEmail.includes("@")) {
      throw new InvalidOrderError("Невалиден имейл адрес.");
    }
    this.id = id ?? `ORD-${randomUUID().slice(0, 8).toUpperCase()}`;
    this.customerEmail = customerEmail;
    this.total = total;
    this._status = status;
  }

  get status(): OrderStatus {
    return this._status;
  }

  markAsPaid(): void {
    if (this._status === "PAID") {
      throw new InvalidOrderError(`Поръчка ${this.id} вече е платена.`);
    }
    this._status = "PAID";
  }
}
```

---

## 3. Application Layer: Ports & Use Case (`src/application/`)

### 3.1. Outbound & Inbound Ports (`src/application/ports/`)
```typescript
// src/application/ports/outbound.ts
import { Money, Order } from "../../domain/order.js";

export interface OrderRepository {
  save(order: Order): Promise<void>;
  findById(orderId: string): Promise<Order | null>;
}

export interface PaymentGateway {
  charge(orderId: string, amount: Money): Promise<boolean>;
}


// src/application/ports/inbound.ts
export interface PlaceOrderCommand {
  readonly customerEmail: string;
  readonly amount: number;
  readonly currency?: string;
}

export interface PlaceOrderResult {
  readonly orderId: string;
  readonly status: string;
}

export interface PlaceOrderUseCase {
  execute(command: PlaceOrderCommand): Promise<PlaceOrderResult>;
}
```

### 3.2. Use Case Implementation (`src/application/place-order.service.ts`)
```typescript
import { InvalidOrderError } from "../domain/errors.js";
import { Money, Order } from "../domain/order.js";
import { PlaceOrderCommand, PlaceOrderResult, PlaceOrderUseCase } from "./ports/inbound.js";
import { OrderRepository, PaymentGateway } from "./ports/outbound.js";

export class PlaceOrderService implements PlaceOrderUseCase {
  constructor(
    private readonly repo: OrderRepository,
    private readonly paymentGateway: PaymentGateway
  ) {}

  async execute(command: PlaceOrderCommand): Promise<PlaceOrderResult> {
    const order = new Order(
      command.customerEmail,
      new Money(command.amount, command.currency ?? "EUR")
    );

    const charged = await this.paymentGateway.charge(order.id, order.total);
    if (!charged) {
      throw new InvalidOrderError("Плащането беше отказано от доставчика.");
    }

    order.markAsPaid();
    await this.repo.save(order);

    return {
      orderId: order.id,
      status: order.status,
    };
  }
}
```

---

## 4. Adapters & Composition Root (`src/adapters/` & `src/main.ts`)

```typescript
// src/adapters/outbound/postgres-repo.ts
import { OrderRepository } from "../../application/ports/outbound.js";
import { Order } from "../../domain/order.js";

export class PostgresOrderRepository implements OrderRepository {
  async save(order: Order): Promise<void> {
    console.log(`[Postgres] Запис на поръчка ${order.id} (${order.status})`);
  }

  async findById(_orderId: string): Promise<Order | null> {
    return null;
  }
}


// src/adapters/outbound/stripe-client.ts
import { PaymentGateway } from "../../application/ports/outbound.js";
import { Money } from "../../domain/order.js";

export class StripePaymentAdapter implements PaymentGateway {
  async charge(orderId: string, amount: Money): Promise<boolean> {
    console.log(`[Stripe] Таксуване на ${amount.amount} ${amount.currency} за ${orderId}`);
    return true;
  }
}


// src/adapters/inbound/http-router.ts (Driving Adapter)
import { Router, Request, Response } from "express";
import { PlaceOrderUseCase } from "../../application/ports/inbound.js";
import { DomainError } from "../../domain/errors.js";

export function createOrdersRouter(placeOrderUseCase: PlaceOrderUseCase): Router {
  const router = Router();

  router.post("/orders", async (req: Request, res: Response) => {
    try {
      const result = await placeOrderUseCase.execute({
        customerEmail: String(req.body.customerEmail ?? ""),
        amount: Number(req.body.amount),
        currency: req.body.currency,
      });
      res.status(201).json(result);
    } catch (error) {
      if (error instanceof DomainError) {
        res.status(400).json({ error: error.message });
        return;
      }
      res.status(500).json({ error: "Вътрешна грешка на сървъра." });
    }
  });

  return router;
}


// src/main.ts (Composition Root)
import express from "express";
import { PlaceOrderService } from "./application/place-order.service.js";
import { PostgresOrderRepository } from "./adapters/outbound/postgres-repo.js";
import { StripePaymentAdapter } from "./adapters/outbound/stripe-client.js";
import { createOrdersRouter } from "./adapters/inbound/http-router.js";

const repo = new PostgresOrderRepository();
const paymentGateway = new StripePaymentAdapter();
const placeOrderUseCase = new PlaceOrderService(repo, paymentGateway);

const app = express();
app.use(express.json());
app.use(createOrdersRouter(placeOrderUseCase));

app.listen(3000, () => console.log("Orders Hexagonal API слуша на порт 3000"));
```

---

## 5. Изолиран Unit Тест (`tests/place-order.test.ts`)

```typescript
import { describe, it, expect } from "vitest";
import { PlaceOrderService } from "../src/application/place-order.service.js";
import { OrderRepository, PaymentGateway } from "../src/application/ports/outbound.js";
import { Money, Order } from "../src/domain/order.js";
import { InvalidOrderError } from "../src/domain/errors.js";

class InMemoryOrderRepo implements OrderRepository {
  private readonly store = new Map<string, Order>();

  async save(order: Order): Promise<void> {
    this.store.set(order.id, order);
  }

  async findById(orderId: string): Promise<Order | null> {
    return this.store.get(orderId) ?? null;
  }
}

describe("PlaceOrderService", () => {
  it("потвърждава и запазва поръчка при успешно плащане", async () => {
    const repo = new InMemoryOrderRepo();
    const okGateway: PaymentGateway = { charge: async () => true };
    const useCase = new PlaceOrderService(repo, okGateway);

    const result = await useCase.execute({ customerEmail: "dev@test.bg", amount: 75 });

    expect(result.status).toBe("PAID");
    const saved = await repo.findById(result.orderId);
    expect(saved?.total).toEqual(new Money(75, "EUR"));
  });

  it("хвърля InvalidOrderError при отказано плащане", async () => {
    const repo = new InMemoryOrderRepo();
    const declinedGateway: PaymentGateway = { charge: async () => false };
    const useCase = new PlaceOrderService(repo, declinedGateway);

    await expect(
       useCase.execute({ customerEmail: "dev@test.bg", amount: 75 })
        ).rejects.toThrow(InvalidOrderError);
    });
});
```
---

[⬅️ Предишна](03-02-Clean-And-Hexagonal-Architecture-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-Clean-And-Hexagonal-Architecture-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns