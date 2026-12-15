[⬅️ Предишна](01-02-SOLID-And-Clean-Architecture-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-SOLID-And-Clean-Architecture-Java.md)

---

# 🟨 01-03. SOLID Principles & Clean / Hexagonal Architecture — JavaScript / Node.js

**Резюме:** Продукционна имплементация на **SOLID принципите** и **Clean / Hexagonal Architecture (Ports & Adapters)** в **JavaScript / Node.js 20+ (ESM)**. Покрива богат **Domain Layer** с неизменяем **`Money` Value Object** (работещ в цели стотинки/центове за избягване на IEEE-754 грешки) и **`Order` Entity** с капсулирани бизнес инварианти (**SRP**), отворени за разширение ценови стратегии (**OCP** & **LSP**), изолирани **Driven Ports** чрез Duck Typing / JSDoc контракти (**ISP** & **DIP**), чист **`PlaceOrderUseCase`** без зависимости към външни библиотеки, **Driven Adapters**, продукционни Node.js инструменти (**Fastify / Express**, **Prisma / Drizzle**, **Zod**) и изолирани **`node:test`** тестове.

---

## 1. Domain Layer: Value Objects, Entities & Business Invariants (SRP)

Най-вътрешният слой не импортира нищо извън вградения `node:crypto` модул. Всички парични сметки използват цели минорни единици (`cents`), за да се избегнат грешки от типа `0.1 + 0.2 === 0.30000000000000004`:

```javascript
import { randomUUID } from "node:crypto";

export class DomainError extends Error {
  constructor(message) {
    super(message);
    this.name = "DomainError";
  }
}

export class Money {
  constructor(amount, currency = "EUR") {
    if (typeof amount !== "number" || !Number.isFinite(amount) || amount < 0) {
      throw new DomainError("Паричната сума не може да бъде отрицателна или невалидна.");
    }
    if (typeof currency !== "string" || currency.trim().length !== 3) {
      throw new DomainError("Валутата трябва да е валиден 3-буквен ISO код (напр. EUR, USD).");
    }

    this.cents = Math.round(amount * 100);
    this.currency = currency.trim().toUpperCase();
    Object.freeze(this);
  }

  static fromCents(cents, currency = "EUR") {
    if (!Number.isInteger(cents) || cents < 0) {
      throw new DomainError("Стойността в центове трябва да е неотрицателно цяло число.");
    }
    return new Money(cents / 100, currency);
  }

  get amount() {
    return this.cents / 100;
  }

  equals(other) {
    return other instanceof Money && this.cents === other.cents && this.currency === other.currency;
  }

  add(other) {
    this._ensureSameCurrency(other);
    return Money.fromCents(this.cents + other.cents, this.currency);
  }

  multiply(quantity) {
    if (!Number.isInteger(quantity) || quantity < 0) {
      throw new DomainError("Множителят трябва да е неотрицателно цяло число.");
    }
    return Money.fromCents(this.cents * quantity, this.currency);
  }

  subtract(other) {
    this._ensureSameCurrency(other);
    if (other.cents > this.cents) {
      throw new DomainError("Отстъпката не може да надвишава общата сума.");
    }
    return Money.fromCents(this.cents - other.cents, this.currency);
  }

  _ensureSameCurrency(other) {
    if (!(other instanceof Money) || this.currency !== other.currency) {
      throw new DomainError(`Несъвместими валути: ${this.currency} и ${other?.currency}.`);
    }
  }
}

export const OrderStatus = Object.freeze({
  DRAFT: "draft",
  PAID: "paid",
  CANCELLED: "cancelled",
});

export class OrderLine {
  constructor(sku, quantity, unitPrice) {
    if (typeof sku !== "string" || !sku.trim()) {
      throw new DomainError("SKU кодът на артикула не може да е празен.");
    }
    if (!Number.isInteger(quantity) || quantity <= 0) {
      throw new DomainError("Количеството трябва да е положително цяло число.");
    }
    if (!(unitPrice instanceof Money)) {
      throw new DomainError("unitPrice трябва да е инстанция на Money.");
    }

    this.sku = sku.trim();
    this.quantity = quantity;
    this.unitPrice = unitPrice;
    Object.freeze(this);
  }

  get lineTotal() {
    return this.unitPrice.multiply(this.quantity);
  }
}

export class Order {
  constructor(customerId, lines, orderId = randomUUID()) {
    if (typeof customerId !== "string" || !customerId.trim()) {
      throw new DomainError("Поръчката изисква валиден customerId.");
    }
    if (!Array.isArray(lines) || lines.length === 0) {
      throw new DomainError("Поръчката не може да бъде празна.");
    }

    this.orderId = orderId;
    this.customerId = customerId.trim();
    this._lines = Object.freeze([...lines]);
    this.status = OrderStatus.DRAFT;
    this.discountApplied = Money.fromCents(0, this._lines[0].unitPrice.currency);
  }

  get lines() {
    return this._lines;
  }

  get subtotal() {
    const currency = this._lines[0].unitPrice.currency;
    return this._lines.reduce(
      (acc, line) => acc.add(line.lineTotal),
      Money.fromCents(0, currency)
    );
  }

  get total() {
    return this.subtotal.subtract(this.discountApplied);
  }

  applyDiscount(discount) {
    if (this.status !== OrderStatus.DRAFT) {
      throw new DomainError("Отстъпка може да се прилага само към поръчки в статус draft.");
    }
    this.discountApplied = discount;
  }

  markAsPaid() {
    if (this.status !== OrderStatus.DRAFT) {
      throw new DomainError(`Невалиден преход към paid от статус ${this.status}.`);
    }
    this.status = OrderStatus.PAID;
  }
}
```

---

## 2. Open/Closed Principle (OCP) & Liskov Substitution (LSP): Ценови Политики

Нови правила за отстъпки се добавят чрез нови стратегии със споделен интерфейс `calculateDiscount(order)`, без да се пипа кодът на `PlaceOrderUseCase`:

```javascript
export class NoDiscountPolicy {
  calculateDiscount(order) {
    return Money.fromCents(0, order.subtotal.currency);
  }
}

export class PercentageDiscountPolicy {
  constructor(percent) {
    if (typeof percent !== "number" || percent < 0 || percent > 100) {
      throw new DomainError("Процентът отстъпка трябва да е между 0 и 100.");
    }
    this._percent = percent;
  }

  calculateDiscount(order) {
    const discountCents = Math.round((order.subtotal.cents * this._percent) / 100);
    return Money.fromCents(discountCents, order.subtotal.currency);
  }
}

export class ThresholdFixedDiscountPolicy {
  constructor(minSubtotal, fixedDiscount) {
    this._minSubtotal = minSubtotal;
    this._fixedDiscount = fixedDiscount;
  }

  calculateDiscount(order) {
    if (order.subtotal.currency !== this._minSubtotal.currency) {
      return Money.fromCents(0, order.subtotal.currency);
    }
    return order.subtotal.cents >= this._minSubtotal.cents
      ? this._fixedDiscount
      : Money.fromCents(0, order.subtotal.currency);
  }
}
```

---

## 3. Application Layer: Ports (ISP & DIP) & `PlaceOrderUseCase`

Use Case-ът получава своите зависимости (Driven Ports) чрез **Constructor Dependency Injection**, оставайки напълно изолиран от HTTP, SQL и външни SDK-та:

```javascript
export class PlaceOrderUseCase {
  constructor({ repository, paymentGateway, notifier, discountPolicy = new NoDiscountPolicy() }) {
    this._repository = repository;
    this._paymentGateway = paymentGateway;
    this._notifier = notifier;
    this._discountPolicy = discountPolicy;
  }

  async execute(command) {
    const lines = command.items.map(
      (item) => new OrderLine(item.sku, item.quantity, new Money(item.unitPrice, item.currency))
    );
    const order = new Order(command.customerId, lines);

    const discount = this._discountPolicy.calculateDiscount(order);
    order.applyDiscount(discount);

    const transactionId = await this._paymentGateway.charge({
      customerId: order.customerId,
      amount: order.total,
      referenceId: order.orderId,
    });

    order.markAsPaid();

    await this._repository.save(order);
    await this._notifier.sendOrderConfirmed({
      customerId: order.customerId,
      orderId: order.orderId,
      total: order.total,
    });

    return Object.freeze({
      orderId: order.orderId,
      totalPaid: order.total,
      transactionId,
    });
  }
}
```

---

## 4. Driven Adapters & Продукционни Инструменти в Node.js

Примери за чисти адаптери и как те се свързват в продукционния **Composition Root** (`src/bootstrap.js`):

```javascript
export class InMemoryOrderRepository {
  constructor() {
    this._storage = new Map();
  }

  async save(order) {
    this._storage.set(order.orderId, order);
  }

  async getById(orderId) {
    return this._storage.get(orderId) ?? null;
  }
}

export class FakePaymentGateway {
  constructor({ shouldFail = false } = {}) {
    this.shouldFail = shouldFail;
    this.chargedCalls = [];
  }

  async charge({ customerId, amount, referenceId }) {
    if (this.shouldFail) {
      throw new Error("Плащането е отказано от външния доставчик.");
    }
    this.chargedCalls.push({ customerId, amount, referenceId });
    return `tx_${referenceId.slice(0, 8)}`;
  }
}

export class SpyNotificationAdapter {
  constructor() {
    this.sentMessages = [];
  }

  async sendOrderConfirmed(payload) {
    this.sentMessages.push(payload);
  }
}
```

* **Fastify / Express + Zod (Driving Adapter):** HTTP маршрутите валидират тялото на заявката с `zod`, трансформират го в чист command обект и викат `placeOrderUseCase.execute(command)`.
* **Prisma / Drizzle ORM (Driven Adapter):** Имплементират `save(order)` и `getById(orderId)`, като мапват между `Money.cents` и целочислените колони в PostgreSQL без Domain обектите да познават Prisma типовете.
* **Composition Root (`src/main.js`):** Единичен модул при стартиране на процеса, който сглобява конкретните адаптери и ги подава на Use Case фабриките (или чрез lightweight DI контейнер като `awilix` / `tsyringe`).

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from "node:test";
import assert from "node:assert/strict";

describe("SOLID Principles & Clean / Hexagonal Architecture", () => {
  it("защитава бизнес инвариантите в Money и Order", () => {
    assert.throws(() => new Money(-10, "EUR"), DomainError);
    assert.throws(() => new Money(10, "EUR").add(new Money(5, "USD")), DomainError);
    assert.throws(() => new Order("cust-1", []), DomainError);
  });

  it("изпълнява PlaceOrderUseCase с OCP отстъпка и оркестрира портовете", async () => {
    const repository = new InMemoryOrderRepository();
    const paymentGateway = new FakePaymentGateway();
    const notifier = new SpyNotificationAdapter();
    const discountPolicy = new PercentageDiscountPolicy(10); // 10% отстъпка

    const useCase = new PlaceOrderUseCase({
      repository,
      paymentGateway,
      notifier,
      discountPolicy,
    });

    const result = await useCase.execute({
      customerId: "cust-42",
      items: [
        { sku: "LAPTOP-PRO", quantity: 1, unitPrice: 1000, currency: "EUR" },
        { sku: "MOUSE-WL", quantity: 2, unitPrice: 50, currency: "EUR" },
      ],
    });

    // Общо: 1100.00 EUR - 10% (110.00 EUR) = 990.00 EUR
    assert.equal(result.totalPaid.equals(new Money(990, "EUR")), true);
    assert.ok(result.transactionId.startsWith("tx_"));

    const savedOrder = await repository.getById(result.orderId);
    assert.ok(savedOrder);
    assert.equal(savedOrder.status, OrderStatus.PAID);
    assert.equal(paymentGateway.chargedCalls.length, 1);
    assert.equal(notifier.sentMessages.length, 1);
  });

  it("не записва поръчката и не изпраща известие при неуспешно плащане", async () => {
    const repository = new InMemoryOrderRepository();
    const paymentGateway = new FakePaymentGateway({ shouldFail: true });
    const notifier = new SpyNotificationAdapter();

    const useCase = new PlaceOrderUseCase({ repository, paymentGateway, notifier });

    await assert.rejects(
      () =>
        useCase.execute({
          customerId: "cust-99",
          items: [{ sku: "BOOK-ARCH", quantity: 1, unitPrice: 45, currency: "EUR" }],
        }),
      /отказано/
    );

    assert.equal(notifier.sentMessages.length, 0);
  });
});
```

---

[⬅️ Предишна](01-02-SOLID-And-Clean-Architecture-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-SOLID-And-Clean-Architecture-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
