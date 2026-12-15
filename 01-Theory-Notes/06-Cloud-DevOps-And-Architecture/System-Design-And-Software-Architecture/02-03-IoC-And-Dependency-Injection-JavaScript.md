[⬅️ Предишна](02-02-IoC-And-Dependency-Injection-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-04-IoC-And-Dependency-Injection-Java.md)

---

# 🟨 02-03. IoC & Dependency Injection — JavaScript & TypeScript

**Резюме:** Практически наръчник за прилагане на **Dependency Injection** в **Node.js, TypeScript и модерен JavaScript (ES6+)**. Разглежда особеността на TypeScript (изчезването на интерфейсите при компилация — *Type Erasure*), **Pure DI** с класове и фабрични функции, контейнерите **`TSyringe`** и **NestJS DI**, както и изолирано тестване с **Vitest / Jest**.

---

## 1. Особеност на TypeScript: Type Erasure и DI

В JavaScript няма вградени интерфейси, а в TypeScript `interface` съществува **само по време на компилация** и изчезва в генерирания `.js` код. Поради това има два основни модела за DI:

| Подход | Как работи в Runtime | Кога да го изберем |
| :--- | :--- | :--- |
| **Pure DI (Класове или Factory функции)** | Използва стандартни ES6 конструктори или затваряния (Closures) без декоратори. | **Препоръчителен за Node.js, Serverless (AWS Lambda / Azure Functions) и микросървиси** — нулев runtime overhead. |
| **Container DI (`TSyringe` / `InversifyJS` / `NestJS`)** | Използва символи/стрингови токени (`@inject("Token")`) или класове като токени. | Големи корпоративни бекенд приложения (особено в екосистемата на **NestJS**). |

---

## 2. Pure DI в TypeScript (Constructor Injection)

```typescript
// 1. Абстракции (Compile-time договори)
export interface OrderRepository {
  save(orderId: string, amount: number): Promise<void>;
}

export interface Notifier {
  notify(recipient: string, message: string): Promise<void>;
}

// 2. Инфраструктурни имплементации
export class PostgresOrderRepository implements OrderRepository {
  constructor(private readonly connectionString: string) {}

  async save(orderId: string, amount: number): Promise<void> {
    console.log(`[DB] Записана поръчка ${orderId}: ${amount.toFixed(2)} лв.`);
  }
}

export class EmailNotifier implements Notifier {
  async notify(recipient: string, message: string): Promise<void> {
    console.log(`[Email -> ${recipient}] ${message}`);
  }
}

// 3. Бизнес логика (Framework-agnostic)
export class CheckoutService {
  constructor(
    private readonly repo: OrderRepository,
    private readonly notifier: Notifier
  ) {}

  async processCheckout(orderId: string, amount: number, email: string): Promise<void> {
    if (amount <= 0) {
      throw new Error("Сумата трябва да е положителна.");
    }

    await this.repo.save(orderId, amount);
    await this.notifier.notify(email, `Поръчка ${orderId} е потвърдена.`);
  }
}

// 4. Composition Root (Входна точка)
async function bootstrap(): Promise<void> {
  const repo = new PostgresOrderRepository(process.env.DATABASE_URL ?? "postgres://localhost/app");
  const notifier = new EmailNotifier();
  const checkoutService = new CheckoutService(repo, notifier);

  await checkoutService.processCheckout("ORD-401", 180.00, "client@example.com");
}

bootstrap();
```

---

## 3. Функционален DI в JavaScript / TypeScript (Factory Functions)

В JavaScript екосистемата често се предпочита функционален стил без класове, при който зависимостите се подават като обект в **Higher-Order Factory** функция:

```javascript
// Създаване на сървис чрез фабрична функция и деструктуриране на зависимостите
export function createCheckoutService({ repo, notifier }) {
  if (!repo || !notifier) {
    throw new Error("Липсват задължителни зависимости (repo, notifier).");
  }

  return {
    async processCheckout(orderId, amount, email) {
      if (amount <= 0) {
        throw new Error("Сумата трябва да е положителна.");
      }

      await repo.save(orderId, amount);
      await notifier.notify(email, `Поръчка ${orderId} е потвърдена.`);
    },
  };
}

// Composition Root
const postgresRepo = {
  async save(orderId, amount) {
    console.log(`[DB] Запис: ${orderId} -> ${amount}`);
  },
};

const emailNotifier = {
  async notify(recipient, message) {
    console.log(`[Email -> ${recipient}] ${message}`);
  },
};

const service = createCheckoutService({
  repo: postgresRepo,
  notifier: emailNotifier,
});

await service.processCheckout("ORD-402", 95.50, "user@example.com");
```

---

## 4. Контейнер базирано DI (`TSyringe` с Tokens и Lifetimes)

При използване на IoC контейнер като **TSyringe** (изисква `reflect-metadata` и `experimentalDecorators: true` в `tsconfig.json`), интерфейсите се свързват чрез уникални токени (`Symbol` или `string`):

```typescript
import "reflect-metadata";
import { container, injectable, inject, Lifecycle } from "tsyringe";

// Дефиниране на уникални токени за runtime резолюция
export const TOKENS = {
  OrderRepository: Symbol.for("OrderRepository"),
  Notifier: Symbol.for("Notifier"),
} as const;

@injectable()
export class ManagedCheckoutService {
  constructor(
    @inject(TOKENS.OrderRepository) private readonly repo: OrderRepository,
    @inject(TOKENS.Notifier) private readonly notifier: Notifier
  ) {}

  async processCheckout(orderId: string, amount: number, email: string): Promise<void> {
    await this.repo.save(orderId, amount);
    await this.notifier.notify(email, `Поръчка ${orderId} е потвърдена.`);
  }
}

// Composition Root: регистрация на Lifetimes
container.register<Notifier>(
  TOKENS.Notifier,
  { useClass: EmailNotifier },
  { lifecycle: Lifecycle.Singleton } // Една инстанция за целия процес
);

container.register<OrderRepository>(
  TOKENS.OrderRepository,
  { useFactory: () => new PostgresOrderRepository("postgres://prod/orders") },
  { lifecycle: Lifecycle.ContainerScoped } // Една инстанция на child container / scope
);

// Създаване на Scoped child container (напр. за една HTTP заявка)
const requestScope = container.createChildContainer();
const service = requestScope.resolve(ManagedCheckoutService);
await service.processCheckout("ORD-403", 310.00, "vip@example.com");
```

---

## 5. Unit тестване с Vitest / Jest (Без `vi.mock` / `jest.mock`)

```typescript
import { describe, it, expect } from "vitest";
import { CheckoutService, OrderRepository, Notifier } from "./checkout-service";

class FakeOrderRepository implements OrderRepository {
  public readonly savedOrders: Array<{ orderId: string; amount: number }> = [];

  async save(orderId: string, amount: number): Promise<void> {
    this.savedOrders.push({ orderId, amount });
  }
}

class SpyNotifier implements Notifier {
  public readonly sentMessages: Array<{ recipient: string; message: string }> = [];

  async notify(recipient: string, message: string): Promise<void> {
    this.sentMessages.push({ recipient, message });
  }
}

describe("CheckoutService", () => {
  it("записва поръчката и изпраща потвърждение", async () => {
    const fakeRepo = new FakeOrderRepository();
    const spyNotifier = new SpyNotifier();
    const service = new CheckoutService(fakeRepo, spyNotifier);

    await service.processCheckout("ORD-888", 200, "test@example.com");

    expect(fakeRepo.savedOrders).toEqual([{ orderId: "ORD-888", amount: 200 }]);
    expect(spyNotifier.sentMessages).toHaveLength(1);
    expect(spyNotifier.sentMessages[0].recipient).toBe("test@example.com");
  });
});
```

---

## 6. Капани в JavaScript / TypeScript при работа с DI
* **Скрити зависимости чрез модулни сингълтони (`export const db = new Pool()`):** В Node.js модулите се кешират при първия `import`. Ако импортирате директно `db` вътре в бизнес файл, тестовете стават трудни и изискват крехко пренаписване на модули (`jest.mock`).
* **Кръгови зависимости при `import` (Circular Dependencies):** Ако `ServiceA` импортира `ServiceB` и обратно, в runtime единият клас може да се окаже `undefined`. Разкъсайте цикъла чрез общ интерфейс или изнасяне на споделената логика в трети сървис.

---

[⬅️ Предишна](02-02-IoC-And-Dependency-Injection-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-04-IoC-And-Dependency-Injection-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
