[⬅️ Предишна](04-03-CQRS-And-Event-Sourcing-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 04-04. CQRS & Event Sourcing — Java (17+ / 21+)

**Резюме:** Пълна практическа имплементация на **CQRS и Event Sourcing** в **Java 17+ / 21+**. Разглежда моделирането на неизменяеми **Domain Events** чрез `sealed interface` и Java `record`, **Event-Sourced Aggregate (`BankAccount`)** с Pattern Matching `switch` за **Rehydration**, **Event Store** с проверка за **Optimistic Concurrency**, денормализирани **Read Models (Projections)**, популярни Java инструменти (**Axon Framework**, **EventStoreDB**, **Marten/Spring Modulith**) и JUnit 5 тестове.

---

## 1. Domain Events чрез `sealed interface` и `record`

В модерна Java комбинацията от `sealed interface` и `record` гарантира неизменяемост (**Immutability**) на събитията и изчерпателна проверка при компилация (Exhaustive Pattern Matching):

```java
package com.devlibrary.architecture.cqrses;

import java.math.BigDecimal;
import java.time.Instant;
import java.util.UUID;

public sealed interface BankAccountEvent
        permits AccountOpened, MoneyDeposited, MoneyWithdrawn {

    UUID eventId();
    String aggregateId();
    Instant occurredAt();
}

public record AccountOpened(
        UUID eventId,
        String aggregateId,
        Instant occurredAt,
        String ownerName,
        BigDecimal initialDeposit
) implements BankAccountEvent {
    public AccountOpened(String aggregateId, String ownerName, BigDecimal initialDeposit) {
        this(UUID.randomUUID(), aggregateId, Instant.now(), ownerName, initialDeposit);
    }
}

public record MoneyDeposited(
        UUID eventId,
        String aggregateId,
        Instant occurredAt,
        BigDecimal amount
) implements BankAccountEvent {
    public MoneyDeposited(String aggregateId, BigDecimal amount) {
        this(UUID.randomUUID(), aggregateId, Instant.now(), amount);
    }
}

public record MoneyWithdrawn(
        UUID eventId,
        String aggregateId,
        Instant occurredAt,
        BigDecimal amount
) implements BankAccountEvent {
    public MoneyWithdrawn(String aggregateId, BigDecimal amount) {
        this(UUID.randomUUID(), aggregateId, Instant.now(), amount);
    }
}
```

---

## 2. Event-Sourced Aggregate (`BankAccount` + Rehydration)

Агрегатът валидира бизнес правилата в командните методи и възстановява състоянието си в `apply()`, използвайки изчерпателен `switch` върху `sealed interface`:

```java
package com.devlibrary.architecture.cqrses;

import java.math.BigDecimal;
import java.util.ArrayList;
import java.util.List;

public final class DomainException extends RuntimeException {
    public DomainException(String message) { super(message); }
}

public final class ConcurrencyException extends RuntimeException {
    public ConcurrencyException(String message) { super(message); }
}

public final class BankAccount {
    private final List<BankAccountEvent> uncommittedEvents = new ArrayList<>();

    private String id = "";
    private String ownerName = "";
    private BigDecimal balance = BigDecimal.ZERO;
    private boolean open = false;
    private int version = 0;

    private BankAccount() {}

    // --- Command Методи (Валидация + Генериране на събития) ---
    public static BankAccount open(String accountId, String ownerName, BigDecimal initialDeposit) {
        if (ownerName == null || ownerName.isBlank()) {
            throw new DomainException("Името на титуляря е задължително.");
        }
        if (initialDeposit.compareTo(BigDecimal.ZERO) < 0) {
            throw new DomainException("Началният депозит не може да е отрицателен.");
        }

        BankAccount account = new BankAccount();
        account.raiseEvent(new AccountOpened(accountId, ownerName, initialDeposit));
        return account;
    }

    public void deposit(BigDecimal amount) {
        if (!open) throw new DomainException("Сметката не е отворена.");
        if (amount.compareTo(BigDecimal.ZERO) <= 0) {
            throw new DomainException("Сумата за депозит трябва да е положителна.");
        }

        raiseEvent(new MoneyDeposited(id, amount));
    }

    public void withdraw(BigDecimal amount) {
        if (!open) throw new DomainException("Сметката не е отворена.");
        if (amount.compareTo(BigDecimal.ZERO) <= 0) {
            throw new DomainException("Сумата за теглене трябва да е положителна.");
        }
        if (balance.compareTo(amount) < 0) {
            throw new DomainException("Недостатъчна наличност по сметката.");
        }

        raiseEvent(new MoneyWithdrawn(id, amount));
    }

    // --- Прилагане и възстановяване на състояние (Rehydration) ---
    private void raiseEvent(BankAccountEvent event) {
        apply(event);
        uncommittedEvents.add(event);
    }

    private void apply(BankAccountEvent event) {
        switch (event) {
            case AccountOpened e -> {
                this.id = e.aggregateId();
                this.ownerName = e.ownerName();
                this.balance = e.initialDeposit();
                this.open = true;
            }
            case MoneyDeposited e -> this.balance = this.balance.add(e.amount());
            case MoneyWithdrawn e -> this.balance = this.balance.subtract(e.amount());
        }
        this.version++;
    }

    public static BankAccount rehydrate(String accountId, List<BankAccountEvent> history) {
        BankAccount account = new BankAccount();
        account.id = accountId;
        for (BankAccountEvent event : history) {
            account.apply(event);
        }
        return account;
    }

    public List<BankAccountEvent> pullUncommittedEvents() {
        List<BankAccountEvent> copy = List.copyOf(uncommittedEvents);
        uncommittedEvents.clear();
        return copy;
    }

    public String getId() { return id; }
    public String getOwnerName() { return ownerName; }
    public BigDecimal getBalance() { return balance; }
    public int getVersion() { return version; }
}
```

---

## 3. Event Store с Optimistic Concurrency и Event Publisher

```java
package com.devlibrary.architecture.cqrses;

import java.util.*;
import java.util.function.Consumer;

public interface EventStore<E> {
    void appendToStream(String aggregateId, List<E> events, int expectedVersion);
    List<E> loadStream(String aggregateId);
}

public final class InMemoryEventStore<E> implements EventStore<E> {
    private final Map<String, List<E>> streams = new HashMap<>();
    private final List<Consumer<E>> subscribers = new ArrayList<>();

    public void subscribe(Consumer<E> handler) {
        subscribers.add(handler);
    }

    @Override
    public List<E> loadStream(String aggregateId) {
        return List.copyOf(streams.getOrDefault(aggregateId, List.of()));
    }

    @Override
    public void appendToStream(String aggregateId, List<E> events, int expectedVersion) {
        List<E> stream = streams.computeIfAbsent(aggregateId, k -> new ArrayList<>());

        if (stream.size() != expectedVersion) {
            throw new ConcurrencyException(
                    "Конфликт за " + aggregateId + ": очаквана версия " + expectedVersion +
                    ", текуща " + stream.size() + ".");
        }

        stream.addAll(events);

        // Изпращане към Projections (Read Side)
        for (E event : events) {
            for (Consumer<E> subscriber : subscribers) {
                subscriber.accept(event);
            }
        }
    }
}
```

---
## 4. CQRS: Command Handlers (Write Side) & Projections (Read Side)

### 4.1. Read Model и Projection (Query Side)
```java
package com.devlibrary.architecture.cqrses;

import java.math.BigDecimal;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;

public final class AccountSummaryReadModel {
    private final String accountId;
    private final String ownerName;
    private BigDecimal currentBalance;
    private int transactionsCount;

    public AccountSummaryReadModel(String accountId, String ownerName, BigDecimal balance, int txCount) {
        this.accountId = accountId;
        this.ownerName = ownerName;
        this.currentBalance = balance;
        this.transactionsCount = txCount;
    }

    public String getAccountId() { return accountId; }
    public String getOwnerName() { return ownerName; }
    public BigDecimal getCurrentBalance() { return currentBalance; }
    public int getTransactionsCount() { return transactionsCount; }

    void applyDeposit(BigDecimal amount) {
        this.currentBalance = this.currentBalance.add(amount);
        this.transactionsCount++;
    }

    void applyWithdrawal(BigDecimal amount) {
        this.currentBalance = this.currentBalance.subtract(amount);
        this.transactionsCount++;
    }
}

public final class AccountSummaryProjection {
    private final Map<String, AccountSummaryReadModel> views = new HashMap<>();

    public void onEvent(BankAccountEvent event) {
        switch (event) {
            case AccountOpened e -> {
                int initialTx = e.initialDeposit().compareTo(BigDecimal.ZERO) > 0 ? 1 : 0;
                views.put(e.aggregateId(), new AccountSummaryReadModel(
                        e.aggregateId(), e.ownerName(), e.initialDeposit(), initialTx));
            }
            case MoneyDeposited e -> {
                AccountSummaryReadModel view = views.get(e.aggregateId());
                if (view != null) view.applyDeposit(e.amount());
            }
            case MoneyWithdrawn e -> {
                AccountSummaryReadModel view = views.get(e.aggregateId());
                if (view != null) view.applyWithdrawal(e.amount());
            }
        }
    }

    // Query Handler метод (Side-effect free)
    public Optional<AccountSummaryReadModel> getSummary(String accountId) {
        return Optional.ofNullable(views.get(accountId));
    }
}
```

### 4.2. Commands и Command Handlers (Write Side)
```java
package com.devlibrary.architecture.cqrses;

import java.math.BigDecimal;
import java.util.List;

public record OpenAccountCommand(String accountId, String ownerName, BigDecimal initialDeposit) {}
public record DepositMoneyCommand(String accountId, BigDecimal amount) {}

public final class BankAccountCommandHandlers {
    private final EventStore<BankAccountEvent> eventStore;

    public BankAccountCommandHandlers(EventStore<BankAccountEvent> eventStore) {
        this.eventStore = eventStore;
    }

    public void handleOpen(OpenAccountCommand cmd) {
        BankAccount account = BankAccount.open(cmd.accountId(), cmd.ownerName(), cmd.initialDeposit());
        eventStore.appendToStream(account.getId(), account.pullUncommittedEvents(), 0);
    }

    public void handleDeposit(DepositMoneyCommand cmd) {
        List<BankAccountEvent> history = eventStore.loadStream(cmd.accountId());
        BankAccount account = BankAccount.rehydrate(cmd.accountId(), history);
        int expectedVersion = account.getVersion();

        account.deposit(cmd.amount());
        eventStore.appendToStream(account.getId(), account.pullUncommittedEvents(), expectedVersion);
    }
}
```

---

## 5. Продукционни Java Инструменти и JUnit 5 Тестове

### Популярни инструменти в Java екосистемата:
* **Axon Framework / Axon Server:** Най-популярният цялостен framework в Java за DDD, CQRS и Event Sourcing с вграден Event Store, Sagas и Projections.
* **EventStoreDB Java Client (`com.eventstore:db-client-java`):** Официалният gRPC клиент за EventStoreDB.
* **Spring Modulith:** Осигурява вграден транзакционен Event Publication Registry за събитийно-ориентирани модули в Spring Boot.

### Unit Тестове (JUnit 5):
```java
package com.devlibrary.architecture.cqrses;

import org.junit.jupiter.api.Test;
import java.math.BigDecimal;
import java.util.List;
import static org.junit.jupiter.api.Assertions.*;

class CqrsEventSourcingTest {

    @Test
    void commands_updateEventStoreAndReadModelProjection() {
        var store = new InMemoryEventStore<BankAccountEvent>();
        var projection = new AccountSummaryProjection();
        store.subscribe(projection::onEvent);

        var handlers = new BankAccountCommandHandlers(store);

        handlers.handleOpen(new OpenAccountCommand("ACC-100", "Александър Тодоров", new BigDecimal("600.00")));
        handlers.handleDeposit(new DepositMoneyCommand("ACC-100", new BigDecimal("250.00")));

        var summary = projection.getSummary("ACC-100").orElseThrow();
        assertEquals("Александър Тодоров", summary.getOwnerName());
        assertEquals(new BigDecimal("850.00"), summary.getCurrentBalance());
        assertEquals(2, summary.getTransactionsCount());

        List<BankAccountEvent> stream = store.loadStream("ACC-100");
        BankAccount rehydrated = BankAccount.rehydrate("ACC-100", stream);
        assertEquals(2, rehydrated.getVersion());
        assertEquals(new BigDecimal("850.00"), rehydrated.getBalance());
    }

    @Test
    void concurrentModification_throwsConcurrencyException() {
        var store = new InMemoryEventStore<BankAccountEvent>();
        var handlers = new BankAccountCommandHandlers(store);

        handlers.handleOpen(new OpenAccountCommand("ACC-200", "Виктория Колева", new BigDecimal("100.00")));

        List<BankAccountEvent> history = store.loadStream("ACC-200");
        BankAccount userA = BankAccount.rehydrate("ACC-200", history);
        BankAccount userB = BankAccount.rehydrate("ACC-200", history);

        userA.withdraw(new BigDecimal("80.00"));
        userB.withdraw(new BigDecimal("80.00"));

        store.appendToStream("ACC-200", userA.pullUncommittedEvents(), 1);

        List<BankAccountEvent> conflictingEvents = userB.pullUncommittedEvents();
        assertThrows(ConcurrencyException.class,
                () -> store.appendToStream("ACC-200", conflictingEvents, 1));
    }
}
```

---

[⬅️ Предишна](04-03-CQRS-And-Event-Sourcing-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
