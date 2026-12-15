[⬅️ Предишна](01-00-SOLID-And-Clean-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-SOLID-And-Clean-Architecture-CSharp.md)

---

# 🐍 01-01. SOLID Principles & Clean / Hexagonal Architecture — Python

**Резюме:** Продукционна имплементация на **SOLID принципите** и **Clean / Hexagonal Architecture (Ports & Adapters)** в **Python 3.11+**. Покрива богат **Domain Layer** с неизменяем **`Money` Value Object** и **`Order` Entity** с капсулирани бизнес инварианти (**SRP**), отворени за разширение ценови стратегии (**OCP** & **LSP**), изолирани **Driven Ports** чрез `typing.Protocol` (**ISP** & **DIP**), чист **`PlaceOrderUseCase`** без зависимости към външни библиотеки, **Driven Adapters** за персистенция и плащания, продукционни Python инструменти (**FastAPI**, **SQLAlchemy**, **Pydantic**, **Dependency Injector**) и изолирани **`pytest`** тестове.

---

## 1. Domain Layer: Value Objects, Entities & Business Invariants (SRP)

Най-вътрешният кръг не импортира нищо извън стандартната библиотека на Python. Всички бизнес правила се валидират вътре в самите обекти (без *Anemic Domain Model*):

```python
from dataclasses import dataclass, field
from decimal import Decimal, ROUND_HALF_UP
from enum import Enum
from typing import Protocol
import uuid

class DomainError(Exception):
    """Базова грешка при нарушение на бизнес правило в домейна."""

@dataclass(frozen=True)
class Money:
    amount: Decimal
    currency: str = "EUR"

    def __post_init__(self) -> None:
        if not isinstance(self.amount, Decimal):
            object.__setattr__(self, "amount", Decimal(str(self.amount)))
        if self.amount < Decimal("0.00"):
            raise DomainError("Паричната сума не може да бъде отрицателна.")
        if not self.currency or len(self.currency.strip()) != 3:
            raise DomainError("Валутата трябва да е валиден 3-буквен ISO код (напр. EUR, USD).")
        normalized = self.amount.quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)
        object.__setattr__(self, "amount", normalized)
        object.__setattr__(self, "currency", self.currency.strip().upper())

    def add(self, other: "Money") -> "Money":
        self._ensure_same_currency(other)
        return Money(self.amount + other.amount, self.currency)

    def multiply(self, factor: Decimal | int) -> "Money":
        return Money(self.amount * Decimal(str(factor)), self.currency)

    def subtract(self, other: "Money") -> "Money":
        self._ensure_same_currency(other)
        if other.amount > self.amount:
            raise DomainError("Отстъпката не може да надвишава общата сума.")
        return Money(self.amount - other.amount, self.currency)

    def _ensure_same_currency(self, other: "Money") -> None:
        if self.currency != other.currency:
            raise DomainError(f"Несъвместими валути: {self.currency} и {other.currency}.")

class OrderStatus(str, Enum):
    DRAFT = "draft"
    PAID = "paid"
    CANCELLED = "cancelled"

@dataclass(frozen=True)
class OrderLine:
    sku: str
    quantity: int
    unit_price: Money

    def __post_init__(self) -> None:
        if not self.sku or not self.sku.strip():
            raise DomainError("SKU кодът на артикула не може да е празен.")
        if self.quantity <= 0:
            raise DomainError("Количеството трябва да е положително число.")

    @property
    def line_total(self) -> Money:
        return self.unit_price.multiply(self.quantity)

@dataclass
class Order:
    customer_id: str
    lines: list[OrderLine]
    order_id: str = field(default_factory=lambda: str(uuid.uuid4()))
    status: OrderStatus = OrderStatus.DRAFT
    discount_applied: Money = field(default_factory=lambda: Money(Decimal("0.00"), "EUR"))

    def __post_init__(self) -> None:
        if not self.customer_id or not self.customer_id.strip():
            raise DomainError("Поръчката изисква валиден customer_id.")
        if not self.lines:
            raise DomainError("Поръчката не може да бъде празна.")

    @property
    def subtotal(self) -> Money:
        currency = self.lines[0].unit_price.currency
        total = Money(Decimal("0.00"), currency)
        for line in self.lines:
            total = total.add(line.line_total)
        return total

    @property
    def total(self) -> Money:
        return self.subtotal.subtract(self.discount_applied)

    def apply_discount(self, discount: Money) -> None:
        if self.status != OrderStatus.DRAFT:
            raise DomainError("Отстъпка може да се прилага само към поръчки в статус DRAFT.")
        self.discount_applied = discount

    def mark_as_paid(self) -> None:
        if self.status != OrderStatus.DRAFT:
            raise DomainError(f"Невалиден преход към PAID от статус {self.status.value}.")
        self.status = OrderStatus.PAID
```

---

## 2. Open/Closed Principle (OCP) & Liskov Substitution (LSP): Ценови Политики

Нови видове отстъпки се добавят чрез нови класове, имплементиращи `DiscountPolicy`, без да се променя логиката на `PlaceOrderUseCase`:

```python
class DiscountPolicy(Protocol):
    def calculate_discount(self, order: Order) -> Money:
        ...

class NoDiscountPolicy:
    def calculate_discount(self, order: Order) -> Money:
        return Money(Decimal("0.00"), order.subtotal.currency)

class PercentageDiscountPolicy:
    def __init__(self, percent: Decimal) -> None:
        if percent < Decimal("0") or percent > Decimal("100"):
            raise DomainError("Процентът отстъпка трябва да е между 0 и 100.")
        self._percent = percent

    def calculate_discount(self, order: Order) -> Money:
        raw_discount = (order.subtotal.amount * self._percent) / Decimal("100")
        return Money(raw_discount, order.subtotal.currency)

class ThresholdFixedDiscountPolicy:
    def __init__(self, min_subtotal: Money, fixed_discount: Money) -> None:
        self._min_subtotal = min_subtotal
        self._fixed_discount = fixed_discount

    def calculate_discount(self, order: Order) -> Money:
        if order.subtotal.currency != self._min_subtotal.currency:
            return Money(Decimal("0.00"), order.subtotal.currency)
        if order.subtotal.amount >= self._min_subtotal.amount:
            return self._fixed_discount
        return Money(Decimal("0.00"), order.subtotal.currency)
```

---

## 3. Application Layer: Ports (ISP & DIP) & `PlaceOrderUseCase`

Дефинираме малки, специализирани интерфейси (**ISP**), от които Use Case-ът зависи (**DIP**). Той не знае дали данните се записват в PostgreSQL, MongoDB или в паметта:

```python
class OrderRepositoryPort(Protocol):
    def save(self, order: Order) -> None:
        ...

    def get_by_id(self, order_id: str) -> Order | None:
        ...

class PaymentGatewayPort(Protocol):
    def charge(self, customer_id: str, amount: Money, reference_id: str) -> str:
        ...

class OrderNotificationPort(Protocol):
    def send_order_confirmed(self, customer_id: str, order_id: str, total: Money) -> None:
        ...

@dataclass(frozen=True)
class PlaceOrderCommand:
    customer_id: str
    items: list[tuple[str, int, Decimal, str]]  # (sku, quantity, unit_price, currency)

@dataclass(frozen=True)
class PlaceOrderResult:
    order_id: str
    total_paid: Money
    transaction_id: str

class PlaceOrderUseCase:
    def __init__(
        self,
        repository: OrderRepositoryPort,
        payment_gateway: PaymentGatewayPort,
        notifier: OrderNotificationPort,
        discount_policy: DiscountPolicy | None = None,
    ) -> None:
        self._repository = repository
        self._payment_gateway = payment_gateway
        self._notifier = notifier
        self._discount_policy = discount_policy or NoDiscountPolicy()

    def execute(self, command: PlaceOrderCommand) -> PlaceOrderResult:
        lines = [
            OrderLine(sku=sku, quantity=qty, unit_price=Money(price, currency))
            for sku, qty, price, currency in command.items
        ]
        order = Order(customer_id=command.customer_id, lines=lines)

        discount = self._discount_policy.calculate_discount(order)
        order.apply_discount(discount)

        tx_id = self._payment_gateway.charge(
            customer_id=order.customer_id,
            amount=order.total,
            reference_id=order.order_id,
        )
        order.mark_as_paid()

        self._repository.save(order)
        self._notifier.send_order_confirmed(order.customer_id, order.order_id, order.total)

        return PlaceOrderResult(
            order_id=order.order_id,
            total_paid=order.total,
            transaction_id=tx_id,
        )
```

---

## 4. Driven Adapters & Продукционни Инструменти в Python

Примери за чисти адаптери (подходящи и за бързи unit тестове) и как те се заменят в продукция:

```python
class InMemoryOrderRepository:
    def __init__(self) -> None:
        self._storage: dict[str, Order] = {}

    def save(self, order: Order) -> None:
        self._storage[order.order_id] = order

    def get_by_id(self, order_id: str) -> Order | None:
        return self._storage.get(order_id)


class FakePaymentGateway:
    def __init__(self, should_fail: bool = False) -> None:
        self.should_fail = should_fail
        self.charged_calls: list[tuple[str, Money, str]] = []

    def charge(self, customer_id: str, amount: Money, reference_id: str) -> str:
        if self.should_fail:
            raise RuntimeError("Плащането е отказано от външния доставчик.")
        self.charged_calls.append((customer_id, amount, reference_id))
        return f"tx_{reference_id[:8]}"


class SpyNotificationAdapter:
    def __init__(self) -> None:
        self.sent_messages: list[tuple[str, str, Money]] = []

    def send_order_confirmed(self, customer_id: str, order_id: str, total: Money) -> None:
        self.sent_messages.append((customer_id, order_id, total))
```

* **FastAPI + Pydantic (Driving Adapter):** Входните HTTP JSON заявки се валидират от Pydantic схеми и се преобразуват в `PlaceOrderCommand`, без `Order` или `Money` да знаят за FastAPI.
* **SQLAlchemy 2.0 Imperative Mapping (Driven Adapter):** Позволява мапване на чистите `@dataclass` Domain модели към PostgreSQL таблици, без Domain класовете да наследяват `DeclarativeBase`.
* **Structural Subtyping (`typing.Protocol`):** В Python адаптерите не е нужно дори да наследяват базови класове от домейна — достатъчно е да отговарят на сигнатурата на `Protocol` интерфейса.

---

## 5. Unit Тестове (`pytest`)

```python
import pytest


def test_money_and_order_enforce_domain_invariants() -> None:
    with pytest.raises(DomainError):
        Money(Decimal("-10.00"), "EUR")

    with pytest.raises(DomainError):
        Money(Decimal("10.00"), "EUR").add(Money(Decimal("5.00"), "USD"))

    with pytest.raises(DomainError):
        Order(customer_id="cust-1", lines=[])


def test_place_order_use_case_with_ocp_discount_and_adapters() -> None:
    repo = InMemoryOrderRepository()
    payments = FakePaymentGateway()
    notifier = SpyNotificationAdapter()
    discount = PercentageDiscountPolicy(Decimal("10"))  # 10% отстъпка

    use_case = PlaceOrderUseCase(
        repository=repo,
        payment_gateway=payments,
        notifier=notifier,
        discount_policy=discount,
    )

    command = PlaceOrderCommand(
        customer_id="cust-42",
        items=[
            ("LAPTOP-PRO", 1, Decimal("1000.00"), "EUR"),
            ("MOUSE-WL", 2, Decimal("50.00"), "EUR"),
        ],
    )

    result = use_case.execute(command)

    # Общо: 1100.00 EUR - 10% (110.00 EUR) = 990.00 EUR
    assert result.total_paid == Money(Decimal("990.00"), "EUR")
    assert result.transaction_id.startswith("tx_")

    saved_order = repo.get_by_id(result.order_id)
    assert saved_order is not None
    assert saved_order.status == OrderStatus.PAID
    assert len(payments.charged_calls) == 1
    assert len(notifier.sent_messages) == 1


def test_order_is_not_saved_when_payment_fails() -> None:
    repo = InMemoryOrderRepository()
    payments = FakePaymentGateway(should_fail=True)
    notifier = SpyNotificationAdapter()

    use_case = PlaceOrderUseCase(repo, payments, notifier)
    command = PlaceOrderCommand(
        customer_id="cust-99",
        items=[("BOOK-ARCH", 1, Decimal("45.00"), "EUR")],
    )

    with pytest.raises(RuntimeError, match="отказано"):
        use_case.execute(command)

    assert len(notifier.sent_messages) == 0
```

---

[⬅️ Предишна](01-00-SOLID-And-Clean-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-SOLID-And-Clean-Architecture-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
