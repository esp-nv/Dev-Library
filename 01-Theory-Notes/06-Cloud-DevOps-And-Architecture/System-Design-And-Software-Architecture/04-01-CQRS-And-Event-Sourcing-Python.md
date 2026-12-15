[⬅️ Предишна](04-00-CQRS-And-Event-Sourcing.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-CQRS-And-Event-Sourcing-CSharp.md)

---

# 🐍 04-01. CQRS & Event Sourcing — Python

**Резюме:** Пълна практическа имплементация на **CQRS и Event Sourcing** в **Python 3.11+**. Разглежда неизменяеми **Domain Events** чрез `@dataclass(frozen=True)`, **Event-Sourced Aggregate (`BankAccount`)** с Rehydration (`apply`), **Event Store** с проверка за **Optimistic Concurrency**, **Projection** към денормализиран **Read Model** и изолирани `pytest` тестове.

---

## 1. Domain Events (Неизменяеми факти от миналото)

Всички събития са неизменяеми (`frozen=True`) и описват действие, което вече се е случило:

```python
from dataclasses import dataclass, field
from datetime import datetime, timezone
from uuid import uuid4

@dataclass(frozen=True)
class DomainEvent:
    aggregate_id: str
    event_id: str = field(default_factory=lambda: str(uuid4()))
    occurred_at: datetime = field(default_factory=lambda: datetime.now(timezone.utc))

@dataclass(frozen=True)
class AccountOpened(DomainEvent):
    owner_name: str = ""
    initial_deposit: float = 0.0

@dataclass(frozen=True)
class MoneyDeposited(DomainEvent):
    amount: float = 0.0

@dataclass(frozen=True)
class MoneyWithdrawn(DomainEvent):
    amount: float = 0.0
```

---

## 2. Event-Sourced Aggregate (`BankAccount` + Rehydration)

Агрегатът разделя логиката на две части:
1. **Command методи** (`open`, `deposit`, `withdraw`) — валидират бизнес правилата и записват нови събития в `_uncommitted_events`.
2. **`_apply(event)`** — променя вътрешното състояние без валидации (използва се и при нови събития, и при **Rehydration** от Event Store).

```python
class DomainError(Exception):
    """Грешка при нарушение на бизнес правило."""

class ConcurrencyError(Exception):
    """Грешка при конфликт на версии (Optimistic Concurrency)."""

class BankAccount:
    def __init__(self, account_id: str) -> None:
        self.id = account_id
        self.owner_name: str = ""
        self.balance: float = 0.0
        self.is_open: bool = False
        self.version: int = 0
        self._uncommitted_events: list[DomainEvent] = []

    # --- Command Методи (Валидация + Генериране на събития) ---
    @classmethod
    def open(cls, account_id: str, owner_name: str, initial_deposit: float) -> "BankAccount":
        if initial_deposit < 0:
            raise DomainError("Началният депозит не може да е отрицателен.")
        account = cls(account_id)
        account._raise_event(
            AccountOpened(
                aggregate_id=account_id,
                owner_name=owner_name,
                initial_deposit=initial_deposit,
            )
        )
        return account

    def deposit(self, amount: float) -> None:
        if not self.is_open:
            raise DomainError("Сметката не е отворена.")
        if amount <= 0:
            raise DomainError("Сумата за депозит трябва да е положителна.")
        self._raise_event(MoneyDeposited(aggregate_id=self.id, amount=amount))

    def withdraw(self, amount: float) -> None:
        if not self.is_open:
            raise DomainError("Сметката не е отворена.")
        if amount <= 0:
            raise DomainError("Сумата за теглене трябва да е положителна.")
        if self.balance < amount:
            raise DomainError("Недостатъчна наличност по сметката.")
        self._raise_event(MoneyWithdrawn(aggregate_id=self.id, amount=amount))

    # --- Вътрешна механика: Прилагане и възстановяване на състояние ---
    def _raise_event(self, event: DomainEvent) -> None:
        self._apply(event)
        self._uncommitted_events.append(event)

    def _apply(self, event: DomainEvent) -> None:
        match event:
            case AccountOpened(owner_name=owner, initial_deposit=deposit):
                self.owner_name = owner
                self.balance = deposit
                self.is_open = True
            case MoneyDeposited(amount=amount):
                self.balance += amount
            case MoneyWithdrawn(amount=amount):
                self.balance -= amount
        self.version += 1

    @classmethod
    def rehydrate(cls, account_id: str, history: list[DomainEvent]) -> "BankAccount":
        account = cls(account_id)
        for event in history:
            account._apply(event)
        return account

    def pull_uncommitted_events(self) -> list[DomainEvent]:
        events = list(self._uncommitted_events)
        self._uncommitted_events.clear()
        return events
```

---

## 3. Event Store с Optimistic Concurrency и Event Bus

```python
from collections import defaultdict
from typing import Callable

EventSubscriber = Callable[[DomainEvent], None]

class InMemoryEventStore:
    def __init__(self) -> None:
        self._streams: dict[str, list[DomainEvent]] = defaultdict(list)
        self._subscribers: list[EventSubscriber] = []

    def subscribe(self, handler: EventSubscriber) -> None:
        self._subscribers.append(handler)

    def load_stream(self, aggregate_id: str) -> list[DomainEvent]:
        return list(self._streams.get(aggregate_id, []))

    def append_to_stream(
        self,
        aggregate_id: str,
        events: list[DomainEvent],
        expected_version: int,
    ) -> None:
        current_stream = self._streams[aggregate_id]
        if len(current_stream) != expected_version:
            raise ConcurrencyError(
                f"Конфликт за {aggregate_id}: очаквана версия {expected_version}, "
                f"текуща {len(current_stream)}."
            )

        current_stream.extend(events)

        # Публикуване към Projections (Read Models)
        for event in events:
            for subscriber in self._subscribers:
                subscriber(event)
```

---

## 4. CQRS: Write Side (Command Handlers) & Read Side (Projections + Query Handlers)

### 4.1. Read Model и Projection (Абониран за събитията)
```python
@dataclass
class AccountSummaryReadModel:
    account_id: str
    owner_name: str
    current_balance: float
    transactions_count: int

class AccountSummaryProjection:
    """Поддържа денормализирана таблица в паметта за мигновени справки."""

    def __init__(self) -> None:
        self._views: dict[str, AccountSummaryReadModel] = {}

    def on_event(self, event: DomainEvent) -> None:
        match event:
            case AccountOpened(aggregate_id=acc_id, owner_name=owner, initial_deposit=dep):
                self._views[acc_id] = AccountSummaryReadModel(
                    account_id=acc_id,
                    owner_name=owner,
                    current_balance=dep,
                    transactions_count=1 if dep > 0 else 0,
                )
            case MoneyDeposited(aggregate_id=acc_id, amount=amount):
                view = self._views[acc_id]
                view.current_balance += amount
                view.transactions_count += 1
            case MoneyWithdrawn(aggregate_id=acc_id, amount=amount):
                view = self._views[acc_id]
                view.current_balance -= amount
                view.transactions_count += 1

    # Query Method (Read Side)
    def get_summary(self, account_id: str) -> AccountSummaryReadModel | None:
        return self._views.get(account_id)
```

### 4.2. Command Handlers (Write Side)
```python
@dataclass(frozen=True)
class OpenAccountCommand:
    account_id: str
    owner_name: str
    initial_deposit: float

@dataclass(frozen=True)
class DepositMoneyCommand:
    account_id: str
    amount: float

class BankAccountCommandHandlers:
    def __init__(self, event_store: InMemoryEventStore) -> None:
        self._store = event_store

    def handle_open(self, cmd: OpenAccountCommand) -> None:
        account = BankAccount.open(cmd.account_id, cmd.owner_name, cmd.initial_deposit)
        self._store.append_to_stream(
            aggregate_id=account.id,
            events=account.pull_uncommitted_events(),
            expected_version=0,
        )

    def handle_deposit(self, cmd: DepositMoneyCommand) -> None:
        history = self._store.load_stream(cmd.account_id)
        account = BankAccount.rehydrate(cmd.account_id, history)
        expected_version = account.version

        account.deposit(cmd.amount)
        self._store.append_to_stream(
            aggregate_id=account.id,
            events=account.pull_uncommitted_events(),
            expected_version=expected_version,
        )
```

---

## 5. Пълен сценарий и Unit Тестове (`pytest`)

```python
import pytest

def test_cqrs_and_event_sourcing_end_to_end() -> None:
    store = InMemoryEventStore()
    projection = AccountSummaryProjection()
    store.subscribe(projection.on_event)

    commands = BankAccountCommandHandlers(store)

    # 1. Изпълнение на команди (Write Side)
    commands.handle_open(OpenAccountCommand("ACC-1", "Иван Петров", 500.0))
    commands.handle_deposit(DepositMoneyCommand("ACC-1", 250.0))

    # 2. Проверка на Read Model (Query Side)
    summary = projection.get_summary("ACC-1")
    assert summary is not None
    assert summary.owner_name == "Иван Петров"
    assert summary.current_balance == 750.0
    assert summary.transactions_count == 2

    # 3. Проверка на Event Stream и Rehydration
    events = store.load_stream("ACC-1")
    assert len(events) == 2
    rehydrated = BankAccount.rehydrate("ACC-1", events)
    assert rehydrated.balance == 750.0
    assert rehydrated.version == 2

def test_optimistic_concurrency_conflict() -> None:
    store = InMemoryEventStore()
    commands = BankAccountCommandHandlers(store)

    commands.handle_open(OpenAccountCommand("ACC-2", "Мария Георгиева", 100.0))

    # Двама потребители зареждат версия 1 едновременно
    acc_user_a = BankAccount.rehydrate("ACC-2", store.load_stream("ACC-2"))
    acc_user_b = BankAccount.rehydrate("ACC-2", store.load_stream("ACC-2"))

    acc_user_a.withdraw(80.0)
    acc_user_b.withdraw(80.0)

    # Първият успява
    store.append_to_stream("ACC-2", acc_user_a.pull_uncommitted_events(), expected_version=1)

    # Вторият получава ConcurrencyError (защита от двойно теглене!)
    with pytest.raises(ConcurrencyError):
        store.append_to_stream("ACC-2", acc_user_b.pull_uncommitted_events(), expected_version=1)
```

---

[⬅️ Предишна](04-00-CQRS-And-Event-Sourcing.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-CQRS-And-Event-Sourcing-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
