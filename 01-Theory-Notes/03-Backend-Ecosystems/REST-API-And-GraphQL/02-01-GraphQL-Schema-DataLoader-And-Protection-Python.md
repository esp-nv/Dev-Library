[⬅️ Предишна](02-00-GraphQL-Schema-DataLoader-And-Protection.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-GraphQL-Schema-DataLoader-And-Protection-CSharp.md)

---

# 🐍 02-01. GraphQL Schema, Resolvers, Batching (DataLoader) & Query Protection — Python

**Резюме:** Продукционна имплементация на ключовите GraphQL механизми в **Python 3.11+**. Покрива асинхронен **`AsyncDataLoader`** с `asyncio.get_running_loop().call_soon` coalescing и per-request кеширане за елиминиране на **проблема N+1**, **Query Depth & Complexity Guard (`QueryProtectionGuard`)**, интеграция със **Strawberry GraphQL** и изолирани **`pytest`** тестове.

---

## 1. Асинхронен Batching `DataLoader` (`asyncio`)

Обединява всички конкурентни `.load(key)` повиквания в рамките на един цикъл на Event Loop-а в единично извикване на `batch_load_fn(keys)`, като пази кеш само за живота на текущата заявка:

```python
import asyncio
from dataclasses import dataclass, field
from typing import Awaitable, Callable, Generic, Hashable, TypeVar

K = TypeVar("K", bound=Hashable)
V = TypeVar("V")

class DataLoaderError(Exception):
    pass

@dataclass
class _BatchItem(Generic[K, V]):
    key: K
    future: asyncio.Future[V]

class AsyncDataLoader(Generic[K, V]):
    def __init__(
        self,
        batch_load_fn: Callable[[list[K]], Awaitable[list[V]]],
        max_batch_size: int = 100,
    ) -> None:
        if max_batch_size <= 0:
            raise ValueError("max_batch_size трябва да бъде положително число.")
        self._batch_load_fn = batch_load_fn
        self._max_batch_size = max_batch_size
        self._cache: dict[K, asyncio.Future[V]] = {}
        self._queue: list[_BatchItem[K, V]] = []
        self._dispatch_scheduled = False

    def load(self, key: K) -> asyncio.Future[V]:
        cached = self._cache.get(key)
        if cached is not None:
            return cached

        loop = asyncio.get_running_loop()
        future: asyncio.Future[V] = loop.create_future()
        self._cache[key] = future
        self._queue.append(_BatchItem(key=key, future=future))

        if not self._dispatch_scheduled:
            self._dispatch_scheduled = True
            loop.call_soon(self._schedule_dispatch)

        return future

    def clear(self, key: K | None = None) -> None:
        if key is None:
            self._cache.clear()
        else:
            self._cache.pop(key, None)

    def _schedule_dispatch(self) -> None:
        self._dispatch_scheduled = False
        if not self._queue:
            return

        batch = self._queue[:]
        self._queue.clear()

        for offset in range(0, len(batch), self._max_batch_size):
            chunk = batch[offset : offset + self._max_batch_size]
            asyncio.create_task(self._execute_chunk(chunk))

    async def _execute_chunk(self, chunk: list[_BatchItem[K, V]]) -> None:
        keys = [item.key for item in chunk]
        try:
            values = await self._batch_load_fn(keys)
            if len(values) != len(keys):
                raise DataLoaderError(
                    f"batch_load_fn върна {len(values)} елемента за {len(keys)} ключа."
                )
            for item, value in zip(chunk, values, strict=True):
                if not item.future.done():
                    item.future.set_result(value)
        except Exception as exc:
            for item in chunk:
                self._cache.pop(item.key, None)
                if not item.future.done():
                    item.future.set_exception(exc)
```

---

## 2. Защита от Дълбоки и Сложни Заявки (`QueryProtectionGuard`)

Анализира дървото от селектирани полета (AST / Selection Tree) **преди** изпълнение на резолвърите и блокира заявки, които надвишават максималната дълбочина (`max_depth`) или ценовия бюджет (`max_complexity`):

```python
@dataclass(frozen=True)
class SelectionNode:
    name: str
    arguments: dict[str, int | str] = field(default_factory=dict)
    children: list["SelectionNode"] = field(default_factory=list)

class GraphQLSecurityError(Exception):
    def __init__(self, code: str, message: str) -> None:
        super().__init__(message)
        self.code = code
        self.message = message

class QueryProtectionGuard:
    def __init__(
        self,
        max_depth: int = 6,
        max_complexity: int = 1000,
        field_weights: dict[str, int] | None = None,
        list_multipliers: dict[str, str] | None = None,
    ) -> None:
        self.max_depth = max_depth
        self.max_complexity = max_complexity
        self.field_weights = field_weights or {}
        self.list_multipliers = list_multipliers or {}

    def validate(self, roots: list[SelectionNode]) -> tuple[int, int]:
        max_seen_depth = 0
        total_cost = 0

        for root in roots:
            depth, cost = self._inspect(root, current_depth=1)
            max_seen_depth = max(max_seen_depth, depth)
            total_cost += cost

        if max_seen_depth > self.max_depth:
            raise GraphQLSecurityError(
                code="QUERY_MAX_DEPTH_EXCEEDED",
                message=f"Дълбочината на заявката ({max_seen_depth}) надвишава лимита ({self.max_depth}).",
            )

        if total_cost > self.max_complexity:
            raise GraphQLSecurityError(
                code="QUERY_MAX_COMPLEXITY_EXCEEDED",
                message=f"Сложността на заявката ({total_cost}) надвишава бюджета ({self.max_complexity}).",
            )

        return max_seen_depth, total_cost

    def _inspect(self, node: SelectionNode, current_depth: int) -> tuple[int, int]:
        base_weight = self.field_weights.get(node.name, 1)
        multiplier = 1

        if node.name in self.list_multipliers:
            arg_name = self.list_multipliers[node.name]
            raw_arg = node.arguments.get(arg_name, 10)
            if isinstance(raw_arg, int) and raw_arg > 0:
                multiplier = raw_arg

        if not node.children:
            return current_depth, base_weight

        deepest_branch = current_depth
        children_cost = 0

        for child in node.children:
            child_depth, child_cost = self._inspect(child, current_depth + 1)
            deepest_branch = max(deepest_branch, child_depth)
            children_cost += child_cost

        node_cost = base_weight + (multiplier * children_cost)
        return deepest_branch, node_cost
```

---

## 3. Продукционна Интеграция със Strawberry GraphQL

В реална Python услуга Strawberry инжектира нов `Context` (съдържащ per-request `DataLoader` инстанции) при всяка HTTP заявка и използва Union типове за типизирани мутации:

```python
# Примерен скелет за Strawberry GraphQL (pip install strawberry-graphql)
from dataclasses import dataclass
from typing import Annotated, Union
import strawberry
from strawberry.extensions import QueryDepthLimiter
from strawberry.types import Info

@dataclass
class CustomerRecord:
    id: str
    email: str
    full_name: str

@dataclass
class OrderRecord:
    id: str
    customer_id: str
    total_amount: float
    currency: str

@strawberry.type
class CustomerType:
    id: strawberry.ID
    email: str
    full_name: str

@strawberry.type
class OrderType:
    id: strawberry.ID
    total_amount: float
    currency: str
    customer_id: strawberry.Private[str]

    @strawberry.field
    async def customer(self, info: Info["RequestContext", None]) -> CustomerType:
        record = await info.context.customer_loader.load(self.customer_id)
        if record is None:
            raise ValueError(f"Липсва клиент {self.customer_id}")
        return CustomerType(
            id=strawberry.ID(record.id),
            email=record.email,
            full_name=record.full_name,
        )

@strawberry.input
class CreateOrderInput:
    customer_id: strawberry.ID
    total_amount: float
    currency: str

@strawberry.type
class CreateOrderSuccess:
    order: OrderType

@strawberry.type
class CreateOrderFailure:
    code: str
    message: str

CreateOrderPayload = Annotated[
    Union[CreateOrderSuccess, CreateOrderFailure],
    strawberry.union("CreateOrderPayload"),
]

class RequestContext:
    def __init__(self, customer_loader: AsyncDataLoader[str, CustomerRecord | None]) -> None:
        self.customer_loader = customer_loader

@strawberry.type
class Query:
    @strawberry.field
    async def orders(self) -> list[OrderType]:
        return [
            OrderType(id=strawberry.ID("ord-1"), total_amount=49.90, currency="EUR", customer_id="cust-10"),
            OrderType(id=strawberry.ID("ord-2"), total_amount=89.00, currency="EUR", customer_id="cust-20"),
            OrderType(id=strawberry.ID("ord-3"), total_amount=15.50, currency="EUR", customer_id="cust-10"),
        ]

@strawberry.type
class Mutation:
    @strawberry.mutation
    async def create_order(self, input: CreateOrderInput) -> CreateOrderPayload:
        if input.total_amount <= 0:
            return CreateOrderFailure(
                code="INVALID_AMOUNT",
                message="Сумата на поръчката трябва да бъде положителна.",
            )
        order = OrderType(
            id=strawberry.ID("ord-100"),
            total_amount=input.total_amount,
            currency=input.currency,
            customer_id=str(input.customer_id),
        )
        return CreateOrderSuccess(order=order)

schema = strawberry.Schema(
    query=Query,
    mutation=Mutation,
    extensions=[QueryDepthLimiter(max_depth=6)],
)
```

---

## 4. Unit Тестове (`pytest`)

```python
import asyncio
import pytest

@pytest.mark.asyncio
async def test_async_dataloader_batches_and_caches_per_request() -> None:
    batch_calls: list[list[str]] = []

    async def batch_fetch_customers(ids: list[str]) -> list[dict[str, str] | None]:
        batch_calls.append(ids)
        db = {
            "c1": {"id": "c1", "name": "Иван Петров"},
            "c2": {"id": "c2", "name": "Мария Георгиева"},
        }
        return [db.get(cid) for cid in ids]

    loader = AsyncDataLoader(batch_fetch_customers)

    # Симулираме 4 резолвъра, изпълняващи се конкурентно в един tick (N=4, но 3 уникални ключа)
    r1, r2, r3, r4 = await asyncio.gather(
        loader.load("c1"),
        loader.load("c2"),
        loader.load("c1"),  # дубликат -> обслужва се от кеша без добавяне в batch опашката
        loader.load("missing"),
    )

    assert len(batch_calls) == 1
    assert batch_calls[0] == ["c1", "c2", "missing"]
    assert r1 == {"id": "c1", "name": "Иван Петров"}
    assert r2 == {"id": "c2", "name": "Мария Георгиева"}
    assert r3 == r1
    assert r4 is None

def test_query_protection_guard_blocks_excessive_depth_and_complexity() -> None:
    guard = QueryProtectionGuard(
        max_depth=3,
        max_complexity=50,
        field_weights={"orders": 5, "customer": 2},
        list_multipliers={"orders": "first"},
    )

    # 1. Валидна заявка: дълбочина 3, цена = 5 + 5 * (1 + (2 + 1)) = 25 <= 50
    valid_tree = [
        SelectionNode(
            name="orders",
            arguments={"first": 5},
            children=[
                SelectionNode(name="id"),
                SelectionNode(name="customer", children=[SelectionNode(name="email")]),
            ],
        )
    ]
    depth, cost = guard.validate(valid_tree)
    assert depth == 3
    assert cost == 25

    # 2. Превишена дълбочина (4 > 3)
    too_deep = [
        SelectionNode(
            name="orders",
            children=[
                SelectionNode(
                    name="customer",
                    children=[
                        SelectionNode(
                            name="orders",
                            children=[SelectionNode(name="id")],
                        )
                    ],
                )
            ],
        )
    ]
    with pytest.raises(GraphQLSecurityError) as depth_exc:
        guard.validate(too_deep)
    assert depth_exc.value.code == "QUERY_MAX_DEPTH_EXCEEDED"

    # 3. Превишена сложност: orders(first: 40) -> 5 + 40 * (1 + 2) = 125 > 50
    too_expensive = [
        SelectionNode(
            name="orders",
            arguments={"first": 40},
            children=[
                SelectionNode(name="id"),
                SelectionNode(name="customer"),
            ],
        )
    ]
    with pytest.raises(GraphQLSecurityError) as cost_exc:
        guard.validate(too_expensive)
    assert cost_exc.value.code == "QUERY_MAX_COMPLEXITY_EXCEEDED"
```

---

[⬅️ Предишна](02-00-GraphQL-Schema-DataLoader-And-Protection.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-GraphQL-Schema-DataLoader-And-Protection-CSharp.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL

