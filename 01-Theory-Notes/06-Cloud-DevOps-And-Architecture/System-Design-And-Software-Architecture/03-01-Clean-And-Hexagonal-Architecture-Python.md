[⬅️ Предишна](03-00-Clean-And-Hexagonal-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-Clean-And-Hexagonal-Architecture-CSharp.md)

---

# 🐍 03-01. Clean & Hexagonal Architecture — Python

**Резюме:** Пълна практическа имплементация на **Hexagonal Architecture (Ports & Adapters)** в **Python 3.11+**. Показва организацията на директориите, богат **Domain Model** без външни библиотеки, **Use Case** с Command/Result DTOs, **Driven Ports** чрез `typing.Protocol`, **Driving Adapter** (FastAPI), **Driven Adapter** (In-Memory / SQL), **Composition Root** и изолирани `pytest` тестове.

---

## 1. Структура на проекта (Hexagonal Layout)

```text
orders_service/
├── domain/                  # 1. Ядро (Нулеви външни зависимости!)
│   ├── models.py            # Entities & Value Objects (Order, OrderItem)
│   └── exceptions.py        # Домейн грешки (DomainError)
├── application/             # 2. Use Cases & Ports
│   ├── ports.py             # Driven Ports (OrderRepository, PaymentGateway)
│   └── place_order.py       # Driving Use Case + Input/Output DTOs
├── adapters/                # 3. Външни адаптери
│   ├── driving/
│   │   └── http_api.py      # FastAPI рутер (Primary Adapter)
│   └── driven/
│       ├── postgres_repo.py # DB имплементация (Secondary Adapter)
│       └── stripe_pay.py    # Payment API адаптер (Secondary Adapter)
├── main.py                  # 4. Composition Root (Сглобяване чрез DI)
└── tests/
    └── test_place_order.py  # Изолирани Unit тестове без HTTP и без БД
```

---

## 2. Domain Layer (`domain/models.py` и `domain/exceptions.py`)

Домейн слоят съдържа **само чист Python** (без FastAPI, SQLAlchemy или Pydantic) и капсулира бизнес правилата вътре в обектите:

```python
# domain/exceptions.py
class DomainError(Exception):
    """Базова грешка за нарушени бизнес правила."""

# domain/models.py
from dataclasses import dataclass, field
from enum import Enum
import uuid

class OrderStatus(str, Enum):
    DRAFT = "DRAFT"
    PAID = "PAID"

@dataclass(frozen=True)
class OrderItem:
    sku: str
    quantity: int
    unit_price: float

    def __post_init__(self) -> None:
        if self.quantity <= 0:
            raise DomainError("Количеството трябва да е по-голямо от 0.")
        if self.unit_price < 0:
            raise DomainError("Единичната цена не може да е отрицателна.")

    @property
    def subtotal(self) -> float:
        return self.quantity * self.unit_price

@dataclass
class Order:
    customer_id: str
    items: list[OrderItem] = field(default_factory=list)
    id: str = field(default_factory=lambda: str(uuid.uuid4()))
    status: OrderStatus = OrderStatus.DRAFT

    @property
    def total_amount(self) -> float:
        return sum(item.subtotal for item in self.items)

    def mark_as_paid(self) -> None:
        if not self.items:
            raise DomainError("Не може да се плати празна поръчка.")
        if self.status == OrderStatus.PAID:
            raise DomainError("Поръчката вече е платена.")
        self.status = OrderStatus.PAID
```

---

## 3. Application Layer: Ports & Use Case (`application/`)

### 3.1. Driven Ports (`application/ports.py`)
```python
from typing import Protocol
from domain.models import Order

class OrderRepository(Protocol):
    def save(self, order: Order) -> None: ...
    def get_by_id(self, order_id: str) -> Order | None: ...

class PaymentGateway(Protocol):
    def charge(self, customer_id: str, amount: float) -> bool: ...
```

### 3.2. Use Case (`application/place_order.py`)
```python
from dataclasses import dataclass
from domain.exceptions import DomainError
from domain.models import Order, OrderItem
from application.ports import OrderRepository, PaymentGateway

@dataclass(frozen=True)
class OrderItemInput:
    sku: str
    quantity: int
    unit_price: float

@dataclass(frozen=True)
class PlaceOrderCommand:
    customer_id: str
    items: list[OrderItemInput]

@dataclass(frozen=True)
class PlaceOrderResult:
    order_id: str
    total_amount: float
    status: str

class PlaceOrderUseCase:
    def __init__(self, repo: OrderRepository, payments: PaymentGateway) -> None:
        self._repo = repo
        self._payments = payments

    def execute(self, cmd: PlaceOrderCommand) -> PlaceOrderResult:
        domain_items = [
            OrderItem(sku=i.sku, quantity=i.quantity, unit_price=i.unit_price)
            for i in cmd.items
        ]
        order = Order(customer_id=cmd.customer_id, items=domain_items)

        if not self._payments.charge(order.customer_id, order.total_amount):
            raise DomainError("Плащането беше отказано от платежния оператор.")

        order.mark_as_paid()
        self._repo.save(order)

        return PlaceOrderResult(
            order_id=order.id,
            total_amount=order.total_amount,
            status=order.status.value,
        )
```

---

## 4. Adapters & Composition Root (`adapters/` и `main.py`)

```python
# adapters/driven/in_memory_adapters.py
from domain.models import Order

class InMemoryOrderRepository:
    def __init__(self) -> None:
        self._storage: dict[str, Order] = {}

    def save(self, order: Order) -> None:
        self._storage[order.id] = order

    def get_by_id(self, order_id: str) -> Order | None:
        return self._storage.get(order_id)

class FakeStripeGateway:
    def charge(self, customer_id: str, amount: float) -> bool:
        print(f"[Stripe] Таксуван клиент {customer_id} с {amount:.2f} лв.")
        return True

# adapters/driving/http_api.py (FastAPI Driving Adapter)
from fastapi import APIRouter, HTTPException
from pydantic import BaseModel
from domain.exceptions import DomainError
from application.place_order import PlaceOrderCommand, OrderItemInput, PlaceOrderUseCase

class ItemPayload(BaseModel):
    sku: str
    quantity: int
    unit_price: float

class CreateOrderRequest(BaseModel):
    customer_id: str
    items: list[ItemPayload]

def create_orders_router(use_case: PlaceOrderUseCase) -> APIRouter:
    router = APIRouter()

    @router.post("/orders")
    def post_order(body: CreateOrderRequest):
        try:
            cmd = PlaceOrderCommand(
                customer_id=body.customer_id,
                items=[OrderItemInput(**i.model_dump()) for i in body.items],
            )
            result = use_case.execute(cmd)
            return {"order_id": result.order_id, "total": result.total_amount, "status": result.status}
        except DomainError as exc:
            raise HTTPException(status_code=400, detail=str(exc)) from exc

    return router

# main.py (Composition Root)
from fastapi import FastAPI

def create_app() -> FastAPI:
    repo = InMemoryOrderRepository()
    payments = FakeStripeGateway()
    place_order_uc = PlaceOrderUseCase(repo=repo, payments=payments)

    app = FastAPI()
    app.include_router(create_orders_router(place_order_uc))
    return app
```

---

## 5. Изолиран Unit тест (`tests/test_place_order.py`)

```python
import pytest
from domain.exceptions import DomainError
from application.place_order import PlaceOrderUseCase, PlaceOrderCommand, OrderItemInput
from adapters.driven.in_memory_adapters import InMemoryOrderRepository

class DecliningPaymentGateway:
    def charge(self, customer_id: str, amount: float) -> bool:
        return False

def test_place_order_succeeds_and_persists_paid_order() -> None:
    repo = InMemoryOrderRepository()
    payments = type("OkGateway", (), {"charge": lambda self, c, a: True})()
    use_case = PlaceOrderUseCase(repo=repo, payments=payments)

    cmd = PlaceOrderCommand(
        customer_id="CUST-1",
        items=[OrderItemInput(sku="LAPTOP-01", quantity=2, unit_price=1000.0)],
    )
    result = use_case.execute(cmd)

    assert result.total_amount == 2000.0
    assert result.status == "PAID"
    saved = repo.get_by_id(result.order_id)
    assert saved is not None and saved.status.value == "PAID"

def test_place_order_declined_payment_does_not_save() -> None:
    repo = InMemoryOrderRepository()
    use_case = PlaceOrderUseCase(repo=repo, payments=DecliningPaymentGateway())

    cmd = PlaceOrderCommand(
        customer_id="CUST-1",
        items=[OrderItemInput(sku="MOUSE-01", quantity=1, unit_price=50.0)],
    )

    with pytest.raises(DomainError, match="отказано"):
        use_case.execute(cmd)
```

---

[⬅️ Предишна](03-00-Clean-And-Hexagonal-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-Clean-And-Hexagonal-Architecture-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

