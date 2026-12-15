[⬅️ Предишна](04-02-CQRS-And-Event-Sourcing-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-CQRS-And-Event-Sourcing-Java.md)

---

# 🟨 04-03. CQRS & Event Sourcing — JavaScript & TypeScript

**Резюме:** Пълна практическа имплементация на **CQRS и Event Sourcing** в **TypeScript и Node.js**. Разглежда моделирането на **Domain Events** чрез **Discriminated Unions**, изчерпателна проверка на събитията (Exhaustiveness Checking) с `never`, **Event-Sourced Aggregate (`BankAccount`)** с Rehydration, **Event Store** с Optimistic Concurrency, денормализирани **Projections (Read Models)** и Vitest тестове.

---

## 1. Domain Events чрез Discriminated Unions (TypeScript)

В TypeScript **Discriminated Unions** (чрез общо поле `type`) позволяват на компилатора да гарантира, че всяко събитие се обработва правилно и неизменяемо (`readonly`):

```typescript
import { randomUUID } from "node:crypto";

export interface BaseEvent {
  readonly eventId: string;
  readonly aggregateId: string;
  readonly occurredAt: string;
}

export interface AccountOpenedEvent extends BaseEvent {
  readonly type: "AccountOpened";
  readonly ownerName: string;
  readonly initialDeposit: number;
}

export interface MoneyDepositedEvent extends BaseEvent {
  readonly type: "MoneyDeposited";
  readonly amount: number;
}

export interface MoneyWithdrawnEvent extends BaseEvent {
  readonly type: "MoneyWithdrawn";
  readonly amount: number;
}

export type BankAccountEvent =
  | AccountOpenedEvent
  | MoneyDepositedEvent
  | MoneyWithdrawnEvent;

export function createEventMetadata(aggregateId: string): BaseEvent {
  return {
    eventId: randomUUID(),
    aggregateId,
    occurredAt: new Date().toISOString(),
  };
}
```

---

## 2. Event-Sourced Aggregate (`BankAccount` + Rehydration)

Агрегатът валидира бизнес правилата в командните методи и прилага събитията в `apply()`, използвайки изчерпателна проверка с `never`:

```typescript
export class DomainError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "DomainError";
  }
}

export class ConcurrencyError extends Error {
  constructor(message: string) {
    super(message);
    this.name = "ConcurrencyError";
  }
}

export class BankAccount {
  private readonly uncommittedEvents: BankAccountEvent[] = [];

  public id = "";
  public ownerName = "";
  public balance = 0;
  public isOpen = false;
  public version = 0;

  private constructor() {}

  // --- Command Методи (Валидация + Генериране на събития) ---
  public static open(
    accountId: string,
    ownerName: string,
    initialDeposit: number
  ): BankAccount {
    if (!ownerName.trim()) {
      throw new DomainError("Името на титуляря е задължително.");
    }
    if (initialDeposit < 0) {
      throw new DomainError("Началният депозит не може да е отрицателен.");
    }

    const account = new BankAccount();
    account.raiseEvent({
      ...createEventMetadata(accountId),
      type: "AccountOpened",
      ownerName,
      initialDeposit,
    });
    return account;
  }

  public deposit(amount: number): void {
    if (!this.isOpen) throw new DomainError("Сметката не е отворена.");
    if (amount <= 0) throw new DomainError("Сумата за депозит трябва да е положителна.");

    this.raiseEvent({
      ...createEventMetadata(this.id),
      type: "MoneyDeposited",
      amount,
    });
  }

  public withdraw(amount: number): void {
    if (!this.isOpen) throw new DomainError("Сметката не е отворена.");
    if (amount <= 0) throw new DomainError("Сумата за теглене трябва да е положителна.");
    if (this.balance < amount) throw new DomainError("Недостатъчна наличност по сметката.");

    this.raiseEvent({
      ...createEventMetadata(this.id),
      type: "MoneyWithdrawn",
      amount,
    });
  }

  // --- Прилагане и възстановяване на състояние (Rehydration) ---
  private raiseEvent(event: BankAccountEvent): void {
    this.apply(event);
    this.uncommittedEvents.push(event);
  }

  private apply(event: BankAccountEvent): void {
    switch (event.type) {
      case "AccountOpened":
        this.id = event.aggregateId;
        this.ownerName = event.ownerName;
        this.balance = event.initialDeposit;
        this.isOpen = true;
        break;

      case "MoneyDeposited":
        this.balance += event.amount;
        break;

      case "MoneyWithdrawn":
        this.balance -= event.amount;
        break;

      default: {
        // Гарантира при компилация, че всички видове събития са обработени
        const _exhaustiveCheck: never = event;
        throw new Error(`Неподдържано събитие: ${JSON.stringify(_exhaustiveCheck)}`);
      }
    }

    this.version += 1;
  }

  public static rehydrate(
    accountId: string,
    history: readonly BankAccountEvent[]
  ): BankAccount {
    const account = new BankAccount();
    account.id = accountId;
    for (const event of history) {
      account.apply(event);
    }
    return account;
  }

  public pullUncommittedEvents(): BankAccountEvent[] {
    const copy = [...this.uncommittedEvents];
    this.uncommittedEvents.length = 0;
    return copy;
  }
}
```

---

## 3. Event Store с Optimistic Concurrency и Event Bus

```typescript
export type EventSubscriber<TEvent> = (event: TEvent) => Promise<void> | void;

export interface EventStore<TEvent> {
  appendToStream(
    aggregateId: string,
    events: readonly TEvent[],
    expectedVersion: number
  ): Promise<void>;

  loadStream(aggregateId: string): Promise<readonly TEvent[]>;
}

export class InMemoryEventStore<TEvent> implements EventStore<TEvent> {
  private readonly streams = new Map<string, TEvent[]>();
  private readonly subscribers: EventSubscriber<TEvent>[] = [];

  public subscribe(handler: EventSubscriber<TEvent>): void {
    this.subscribers.push(handler);
  }

  public async loadStream(aggregateId: string): Promise<readonly TEvent[]> {
    return [...(this.streams.get(aggregateId) ?? [])];
  }

  public async appendToStream(
    aggregateId: string,
    events: readonly TEvent[],
    expectedVersion: number
  ): Promise<void> {
    const stream = this.streams.get(aggregateId) ?? [];

    if (stream.length !== expectedVersion) {
      throw new ConcurrencyError(
        `Конфликт за ${aggregateId}: очаквана версия ${expectedVersion}, текуща ${stream.length}.`
      );
    }

    stream.push(...events);
    this.streams.set(aggregateId, stream);

    // Изпращане към Projections (Read Side)
    for (const event of events) {
      for (const subscriber of this.subscribers) {
        await subscriber(event);
      }
    }
  }
}
```

---

## 4. CQRS: Command Handlers (Write Side) & Projections (Read Side)

### 4.1. Read Model и Projection (Query Side)
```typescript
export interface AccountSummaryReadModel {
  readonly accountId: string;
  ownerName: string;
  currentBalance: number;
  transactionsCount: number;
}

export class AccountSummaryProjection {
  private readonly views = new Map<string, AccountSummaryReadModel>();

  public onEvent(event: BankAccountEvent): void {
    switch (event.type) {
      case "AccountOpened":
        this.views.set(event.aggregateId, {
          accountId: event.aggregateId,
          ownerName: event.ownerName,
          currentBalance: event.initialDeposit,
          transactionsCount: event.initialDeposit > 0 ? 1 : 0,
        });
        break;

      case "MoneyDeposited": {
        const view = this.views.get(event.aggregateId);
        if (view) {
          view.currentBalance += event.amount;
          view.transactionsCount += 1;
        }
        break;
      }

      case "MoneyWithdrawn": {
        const view = this.views.get(event.aggregateId);
        if (view) {
          view.currentBalance -= event.amount;
          view.transactionsCount += 1;
        }
        break;
      }
    }
  }

  // Query Handler метод (Side-effect free)
  public getSummary(accountId: string): AccountSummaryReadModel | undefined {
    return this.views.get(accountId);
  }
}
```

### 4.2. Commands и Command Handlers (Write Side)
```typescript
export interface OpenAccountCommand {
  readonly accountId: string;
  readonly ownerName: string;
  readonly initialDeposit: number;
}

export interface DepositMoneyCommand {
  readonly accountId: string;
  readonly amount: number;
}

export class BankAccountCommandHandlers {
  constructor(private readonly eventStore: EventStore<BankAccountEvent>) {}

  public async handleOpen(cmd: OpenAccountCommand): Promise<void> {
    const account = BankAccount.open(cmd.accountId, cmd.ownerName, cmd.initialDeposit);
    await this.eventStore.appendToStream(
      account.id,
      account.pullUncommittedEvents(),
      0
    );
  }

  public async handleDeposit(cmd: DepositMoneyCommand): Promise<void> {
    const history = await this.eventStore.loadStream(cmd.accountId);
    const account = BankAccount.rehydrate(cmd.accountId, history);
    const expectedVersion = account.version;

    account.deposit(cmd.amount);
    await this.eventStore.appendToStream(
      account.id,
      account.pullUncommittedEvents(),
      expectedVersion
    );
  }
}
```

---


## 5. Пълен сценарий и Unit Тестове (Vitest)

### Популярни инструменти в Node.js / TypeScript екосистемата:
* **@eventstore/db-client:** Официалният Node.js клиент за EventStoreDB.
* **NestJS CQRS (`@nestjs/cqrs`):** Модул за разделяне на `CommandBus`, `QueryBus` и `EventBus`.
* **Emmett:** Модерен TypeScript framework за Event Sourcing върху PostgreSQL / EventStoreDB.

### Unit Тестове (Vitest):
```typescript
import { describe, it, expect } from "vitest";
import {
  BankAccount,
  BankAccountCommandHandlers,
  BankAccountEvent,
  AccountSummaryProjection,
  ConcurrencyError,
  InMemoryEventStore,
} from "./cqrs-event-sourcing.js";

describe("CQRS & Event Sourcing (BankAccount)", () => {
  it("записва събития в Event Store и обновява Read Model проекцията", async () => {
    const store = new InMemoryEventStore<BankAccountEvent>();
    const projection = new AccountSummaryProjection();
    store.subscribe((event) => projection.onEvent(event));

    const handlers = new BankAccountCommandHandlers(store);

    await handlers.handleOpen({
      accountId: "ACC-100",
      ownerName: "Десислава Иванова",
      initialDeposit: 400,
    });
    await handlers.handleDeposit({ accountId: "ACC-100", amount: 150 });

    const summary = projection.getSummary("ACC-100");
    expect(summary).toEqual({
      accountId: "ACC-100",
      ownerName: "Десислава Иванова",
      currentBalance: 550,
      transactionsCount: 2,
    });

    const stream = await store.loadStream("ACC-100");
    const rehydrated = BankAccount.rehydrate("ACC-100", stream);
    expect(rehydrated.version).toBe(2);
    expect(rehydrated.balance).toBe(550);
  });

  it("хвърля ConcurrencyError при паралелен запис с остаряла версия", async () => {
    const store = new InMemoryEventStore<BankAccountEvent>();
    const handlers = new BankAccountCommandHandlers(store);

    await handlers.handleOpen({
      accountId: "ACC-200",
      ownerName: "Николай Димитров",
      initialDeposit: 100,
    });

    const history = await store.loadStream("ACC-200");
    const userA = BankAccount.rehydrate("ACC-200", history);
    const userB = BankAccount.rehydrate("ACC-200", history);

    userA.withdraw(80);
    userB.withdraw(80);

    await store.appendToStream("ACC-200", userA.pullUncommittedEvents(), 1);

    await expect(
      store.appendToStream("ACC-200", userB.pullUncommittedEvents(), 1)
    ).rejects.toThrow(ConcurrencyError);
  });
});
```

---

[⬅️ Предишна](04-02-CQRS-And-Event-Sourcing-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-CQRS-And-Event-Sourcing-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
