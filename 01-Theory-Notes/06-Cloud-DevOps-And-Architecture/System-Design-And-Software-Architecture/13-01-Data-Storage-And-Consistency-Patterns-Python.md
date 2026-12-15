[⬅️ Предишна](13-00-Data-Storage-And-Consistency-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-02-Data-Storage-And-Consistency-Patterns-CSharp.md)

---

# 🐍 13-01. Data Storage & Consistency Patterns — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за съхранение на данни, мащабиране и консистентност в **Python 3.11+**. Покрива **Optimistic Concurrency Control (OCC)** с версиониране и автоматичен retry при конфликт, **Consistent Hashing Ring с Virtual Nodes** (минимално преразпределение на ключове при добавяне/премахване на шард), **Orchestration Saga Engine с Compensating Actions** (устойчиви разпределени транзакции с обратно възстановяване при отказ), **Read-Your-Writes Replica Router** (базиран на LSN — Log Sequence Number), продукционни Python инструменти (**SQLAlchemy 2.0**, **asyncpg**, **Temporal Python SDK**, **Redis Cluster**) и изолирани **`pytest`** тестове.

---

## 1. Optimistic Locking Store & Automatic Retry

Предотвратява загубени обновявания (**Lost Updates**) при паралелни модификации без тежки заключвания в базата данни, като проверява монотонно нарастващ `version` номер:

```python
from dataclasses import dataclass
import threading
from typing import Callable

class OptimisticLockError(Exception):
    """Възниква, когато друг процес е обновил записа между прочитането и записа."""

@dataclass(frozen=True)
class AccountRecord:
    account_id: str
    balance_cents: int
    version: int

class OptimisticAccountStore:
    def __init__(self) -> None:
        self._records: dict[str, AccountRecord] = {}
        self._lock = threading.Lock()

    def create_account(self, account_id: str, initial_balance_cents: int) -> AccountRecord:
        with self._lock:
            if account_id in self._records:
                raise ValueError(f"Сметка {account_id} вече съществува.")
            record = AccountRecord(account_id=account_id, balance_cents=initial_balance_cents, version=1)
            self._records[account_id] = record
            return record

    def get(self, account_id: str) -> AccountRecord:
        with self._lock:
            if account_id not in self._records:
                raise KeyError(f"Сметка {account_id} не е намерена.")
            return self._records[account_id]

    def compare_and_swap_balance(
        self,
        account_id: str,
        expected_version: int,
        new_balance_cents: int,
    ) -> AccountRecord:
        with self._lock:
            current = self._records.get(account_id)
            if current is None:
                raise KeyError(f"Сметка {account_id} не е намерена.")
            if current.version != expected_version:
                raise OptimisticLockError(
                    f"Конфликт на версии за {account_id}: очаквана {expected_version}, текуща {current.version}."
                )
            updated = AccountRecord(
                account_id=account_id,
                balance_cents=new_balance_cents,
                version=current.version + 1,
            )
            self._records[account_id] = updated
            return updated

    def withdraw_with_retry(
        self,
        account_id: str,
        amount_cents: int,
        max_retries: int = 5,
        on_conflict_hook: Callable[[int], None] | None = None,
    ) -> AccountRecord:
        if amount_cents <= 0:
            raise ValueError("Сумата трябва да е положителна.")

        for attempt in range(1, max_retries + 1):
            snapshot = self.get(account_id)
            if snapshot.balance_cents < amount_cents:
                raise ValueError("Недостатъчна наличност.")
            try:
                return self.compare_and_swap_balance(
                    account_id=account_id,
                    expected_version=snapshot.version,
                    new_balance_cents=snapshot.balance_cents - amount_cents,
                )
            except OptimisticLockError:
                if on_conflict_hook:
                    on_conflict_hook(attempt)
                if attempt == max_retries:
                    raise
        raise OptimisticLockError("Превишен максимален брой опити при Optimistic Locking.")
```

---

## 2. Consistent Hashing Ring с Virtual Nodes

Разпределя ключовете върху $2^{32}$ пръстен с виртуални възли (`vnodes`), гарантирайки равномерно натоварване и минимално преместване на данни при скалиране на шардовете:

```python
import bisect
import hashlib

class ConsistentHashRing:
    def __init__(self, virtual_nodes_per_shard: int = 100) -> None:
        if virtual_nodes_per_shard <= 0:
            raise ValueError("Броят виртуални възли трябва да е > 0.")
        self._vnodes = virtual_nodes_per_shard
        self._ring_hashes: list[int] = []
        self._hash_to_shard: dict[int, str] = {}
        self._shards: set[str] = set()

    @staticmethod
    def _hash32(value: str) -> int:
        digest = hashlib.sha256(value.encode("utf-8")).digest()
        return int.from_bytes(digest[:4], "big")

    def add_shard(self, shard_id: str) -> None:
        if shard_id in self._shards:
            return
        self._shards.add(shard_id)
        for v in range(self._vnodes):
            h = self._hash32(f"{shard_id}#vnode-{v}")
            if h not in self._hash_to_shard:
                self._hash_to_shard[h] = shard_id
                bisect.insort(self._ring_hashes, h)

    def remove_shard(self, shard_id: str) -> None:
        if shard_id not in self._shards:
            return
        self._shards.remove(shard_id)
        for v in range(self._vnodes):
            h = self._hash32(f"{shard_id}#vnode-{v}")
            if self._hash_to_shard.get(h) == shard_id:
                del self._hash_to_shard[h]
                idx = bisect.bisect_left(self._ring_hashes, h)
                if idx < len(self._ring_hashes) and self._ring_hashes[idx] == h:
                    self._ring_hashes.pop(idx)

    def get_shard(self, key: str) -> str:
        if not self._ring_hashes:
            raise RuntimeError("Hash Ring е празен — няма регистрирани шардове.")
        h = self._hash32(key)
        idx = bisect.bisect_left(self._ring_hashes, h)
        if idx == len(self._ring_hashes):
            idx = 0
        return self._hash_to_shard[self._ring_hashes[idx]]
```

---

## 3. Orchestration Saga Engine & Read-Your-Writes Replica Router

### 3.1. Orchestration Saga с Compensating Actions
Изпълнява поредица от локални стъпки; при отказ на стъпка $k$ автоматично стартира компенсиращите действия $k-1 \dots 1$ в обратен ред:

```python
from dataclasses import dataclass, field
from typing import Any

@dataclass(frozen=True)
class SagaStep:
    name: str
    action: Callable[[dict[str, Any]], None]
    compensate: Callable[[dict[str, Any]], None]

@dataclass
class SagaExecutionResult:
    succeeded: bool
    failed_step: str | None = None
    error_message: str | None = None
    compensated_steps: list[str] = field(default_factory=list)

class SagaOrchestrator:
    def __init__(self, steps: list[SagaStep]) -> None:
        self._steps = list(steps)

    def execute(self, context: dict[str, Any]) -> SagaExecutionResult:
        completed: list[SagaStep] = []
        for step in self._steps:
            try:
                step.action(context)
                completed.append(step)
            except Exception as exc:
                compensated: list[str] = []
                for done_step in reversed(completed):
                    done_step.compensate(context)
                    compensated.append(done_step.name)
                return SagaExecutionResult(
                    succeeded=False,
                    failed_step=step.name,
                    error_message=str(exc),
                    compensated_steps=compensated,
                )
        return SagaExecutionResult(succeeded=True)
```

### 3.2. Read-Your-Writes Replica Router (LSN Tracking)
Избира само реплики, чийто `replay_lsn >= client_min_lsn`, а при изоставане на всички реплики пада обратно (fallback) към Primary:

```python
@dataclass
class DatabaseNode:
    node_id: str
    is_primary: bool
    replay_lsn: int

class ReadYourWritesRouter:
    def __init__(self, primary: DatabaseNode, replicas: list[DatabaseNode]) -> None:
        self._primary = primary
        self._replicas = list(replicas)
        self._rr_index = 0

    def route_read(self, min_required_lsn: int) -> DatabaseNode:
        eligible = [r for r in self._replicas if r.replay_lsn >= min_required_lsn]
        if not eligible:
            return self._primary
        chosen = eligible[self._rr_index % len(eligible)]
        self._rr_index += 1
        return chosen
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **SQLAlchemy 2.0 (`version_id_col`):** Вградена декларативна поддръжка на **Optimistic Locking** директно на ниво ORM модел (`__mapper_args__ = {"version_id_col": version}`), автоматично хвърляща `StaleDataError` при конкурентен запис.
* **Temporal Python SDK (`temporalio`):** Индустриален стандарт за **Durable Execution & Saga Orchestration** с автоматично персистиране на състоянието, таймери и компенсиращи транзакции.
* **`asyncpg` + PgBouncer / Pgpool-II:** Високопроизводителен драйвер за PostgreSQL с директна поддръжка на `pg_current_wal_lsn()` и `pg_last_wal_replay_lsn()` за изграждане на **Read-Your-Writes** рутери.

---

## 5. Unit Тестове (`pytest`)

```python
import pytest

def test_optimistic_locking_detects_stale_version_and_retries() -> None:
    store = OptimisticAccountStore()
    store.create_account("acc-1", initial_balance_cents=10_000)

    # Директен CAS с грешна версия -> OptimisticLockError
    with pytest.raises(OptimisticLockError):
        store.compare_and_swap_balance("acc-1", expected_version=99, new_balance_cents=5_000)

    # Симулираме конкурентна промяна по време на първия опит на withdraw_with_retry
    conflicts_seen: list[int] =
    injected_race = False
    original_get = store.get

    def racing_get(account_id: str) -> AccountRecord:
        nonlocal injected_race
        snap = original_get(account_id)
        if not injected_race:
            injected_race = True
            # Друг процес тегли 1000 цента точно след прочитането
            store.compare_and_swap_balance(account_id, snap.version, snap.balance_cents - 1_000)
        return snap

    store.get = racing_get  # type: ignore[method-assign]
    final_record = store.withdraw_with_retry(
        "acc-1", amount_cents=2_500, on_conflict_hook=conflicts_seen.append
    )

    assert conflicts_seen ==
    assert final_record.balance_cents == 6_500
    assert final_record.version == 3

def test_consistent_hash_ring_minimizes_key_movement_on_scale_out() -> None:
    ring = ConsistentHashRing(virtual_nodes_per_shard=150)
    for shard in ["shard-a", "shard-b", "shard-c"]:
        ring.add_shard(shard)

    keys = [f"user:{i}" for i in range(1_000)]
    before_mapping = {k: ring.get_shard(k) for k in keys}

    # Добавяме 4-ти шард -> очакваме да се преместят ~25% от ключовете (а не ~75% като при modulo)
    ring.add_shard("shard-d")
    after_mapping = {k: ring.get_shard(k) for k in keys}

    moved_count = sum(1 for k in keys if before_mapping[k] != after_mapping[k])
    assert 150 <= moved_count <= 350

def test_saga_orchestrator_compensates_in_reverse_order_on_failure() -> None:
    log: list[str] =

    steps = [
        SagaStep(
            name="CreateOrder",
            action=lambda ctx: log.append("T1:CreateOrder"),
            compensate=lambda ctx: log.append("C1:CancelOrder"),
        ),
        SagaStep(
            name="ReserveInventory",
            action=lambda ctx: log.append("T2:ReserveInventory"),
            compensate=lambda ctx: log.append("C2:ReleaseInventory"),
        ),
        SagaStep(
            name="ChargePayment",
            action=lambda ctx: (_ for _ in ()).throw(RuntimeError("Insufficient funds")),
            compensate=lambda ctx: log.append("C3:RefundPayment"),
        ),
    ]

    result = SagaOrchestrator(steps).execute(context={})
    assert result.succeeded is False
    assert result.failed_step == "ChargePayment"
    assert result.compensated_steps == ["ReserveInventory", "CreateOrder"]
    assert log == ["T1:CreateOrder", "T2:ReserveInventory", "C2:ReleaseInventory", "C1:CancelOrder"]

def test_read_your_writes_router_falls_back_to_primary_when_replicas_lag() -> None:
    primary = DatabaseNode("pg-primary", is_primary=True, replay_lsn=500)
    replica1 = DatabaseNode("pg-rep-1", is_primary=False, replay_lsn=480)
    replica2 = DatabaseNode("pg-rep-2", is_primary=False, replay_lsn=500)

    router = ReadYourWritesRouter(primary, [replica1, replica2])

    # Клиент с LSN 495 -> само replica2 е актуална
    assert router.route_read(min_required_lsn=495).node_id == "pg-rep-2"
    # Клиент с LSN 505 след току-що извършен запис -> нито една реплика не е на 505 -> Primary
    assert router.route_read(min_required_lsn=505).node_id == "pg-primary"
```

---

[⬅️ Предишна](13-00-Data-Storage-And-Consistency-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-02-Data-Storage-And-Consistency-Patterns-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
