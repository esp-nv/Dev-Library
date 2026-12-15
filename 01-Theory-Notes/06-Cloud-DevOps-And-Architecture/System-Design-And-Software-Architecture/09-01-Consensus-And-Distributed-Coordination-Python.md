[⬅️ Предишна](09-00-Consensus-And-Distributed-Coordination.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-02-Consensus-And-Distributed-Coordination-CSharp.md)

---

# 🐍 09-01. Consensus & Distributed Coordination — Python

**Резюме:** Пълна практическа имплементация на шаблоните за разпределена координация и консенсус в **Python 3.11+**. Покрива **Distributed Lock Manager с Fencing Tokens** и **Fenced Storage Guard** (защита срещу Split-Brain при GC паузи), **Vector Clock** с детекция на конкурентни конфликти ($V_A \parallel V_B$), асинхронен **Quorum Coordinator ($R + W > N$)** за репликирани възли, продукционни Python инструменти (**`etcd3`**, **`kazoo`**, **`tenacity`**, **`pysyncobj`**) и изолирани **`pytest`** тестове.

---

## 1. Distributed Lock с Fencing Tokens & Fenced Storage

Предотвратява загуба на данни при **GC паузи** или мрежови забавяния: координаторът издава монотонно нарастващ **Fencing Token** при всяко придобиване на Lease, а хранилището (`FencedKeyValueStore`) отхвърля всеки запис със стар токен (`token < last_seen_token`):

```python
from dataclasses import dataclass
import time
from typing import Any, Callable

@dataclass(frozen=True)
class Lease:
    resource: str
    owner: str
    fencing_token: int
    expires_at: float

class StaleFencingTokenError(RuntimeError):
    """Хвърля се, когато клиент със стар (изтекъл) токен опита да запише."""

class FencedLockCoordinator:
    def __init__(self, clock: Callable[[], float] = time.monotonic) -> None:
        self._clock = clock
        self._token_seq = 0
        self._leases: dict[str, Lease] = {}

    def try_acquire(self, resource: str, owner: str, ttl_sec: float) -> Lease | None:
        if ttl_sec <= 0:
            raise ValueError("ttl_sec трябва да е положително число.")

        now = self._clock()
        current = self._leases.get(resource)

        # Ако има активен lease на друг собственик -> отказ
        if current is not None and current.expires_at > now and current.owner != owner:
            return None

        self._token_seq += 1
        lease = Lease(
            resource=resource,
            owner=owner,
            fencing_token=self._token_seq,
            expires_at=now + ttl_sec,
        )
        self._leases[resource] = lease
        return lease

    def release(self, lease: Lease) -> bool:
        current = self._leases.get(lease.resource)
        if current is not None and current.fencing_token == lease.fencing_token:
            del self._leases[lease.resource]
            return True
        return False

class FencedKeyValueStore:
    def __init__(self) -> None:
        self._data: dict[str, Any] = {}
        self._highest_token: dict[str, int] = {}

    def write(self, key: str, value: Any, fencing_token: int) -> None:
        last_token = self._highest_token.get(key, 0)
        if fencing_token < last_token:
            raise StaleFencingTokenError(
                f"Отхвърлен запис за '{key}': token {fencing_token} < last_seen {last_token}"
            )
        self._highest_token[key] = fencing_token
        self._data[key] = value

    def read(self, key: str) -> Any:
        return self._data.get(key)
```

---

## 2. Vector Clock (Логически Часовник и Детекция на Конфликти)

Позволява точно определяне на причинно-следствената връзка (**Happens-Before**) или откриване на **конкурентни конфликтни записи** в разпределени хранилища без единен лидер:

```python
from enum import Enum

class CausalRelation(Enum):
    EQUAL = "equal"
    BEFORE = "before"          # self -> other
    AFTER = "after"            # other -> self
    CONCURRENT = "concurrent"  # Конфликт: нито един не доминира

class VectorClock:
    def __init__(self, versions: dict[str, int] | None = None) -> None:
        self._versions: dict[str, int] = dict(versions) if versions else {}

    def tick(self, node_id: str) -> "VectorClock":
        updated = dict(self._versions)
        updated[node_id] = updated.get(node_id, 0) + 1
        return VectorClock(updated)

    def merge(self, other: "VectorClock") -> "VectorClock":
        all_nodes = self._versions.keys() | other._versions.keys()
        merged = {
            node: max(self._versions.get(node, 0), other._versions.get(node, 0))
            for node in all_nodes
        }
        return VectorClock(merged)

    def compare(self, other: "VectorClock") -> CausalRelation:
        all_nodes = self._versions.keys() | other._versions.keys()
        less = False
        greater = False

        for node in all_nodes:
            v1 = self._versions.get(node, 0)
            v2 = other._versions.get(node, 0)
            if v1 < v2:
                less = True
            elif v1 > v2:
                greater = True

        if not less and not greater:
            return CausalRelation.EQUAL
        if less and not greater:
            return CausalRelation.BEFORE
        if greater and not less:
            return CausalRelation.AFTER
        return CausalRelation.CONCURRENT

    def as_dict(self) -> dict[str, int]:
        return dict(self._versions)
```

---

## 3. Асинхронен Quorum Coordinator ($R + W > N$)

Изпраща заявки паралелно към всички $N$ реплики и връща резултат веднага щом събере $W$ (за запис) или $R$ (за четене) успешни потвърждения, без да чака бавните или падналите възли:

```python
import asyncio
from dataclasses import dataclass
from typing import Any, Awaitable, Callable

@dataclass(frozen=True)
class VersionedValue:
    value: Any
    version: int

class QuorumError(RuntimeError):
    """Хвърля се, когато не може да се събере необходимият кворум."""

class QuorumCoordinator:
    def __init__(
        self,
        replicas: list[str],
        read_quorum: int,
        write_quorum: int,
    ) -> None:
        n = len(replicas)
        if n == 0 or read_quorum <= 0 or write_quorum <= 0:
            raise ValueError("Броят реплики и кворумите трябва да са > 0.")
        if read_quorum > n or write_quorum > n:
            raise ValueError("Кворумът не може да надвишава общия брой реплики N.")

        self._replicas = list(replicas)
        self._r = read_quorum
        self._w = write_quorum

    async def write(
        self,
        key: str,
        value: Any,
        version: int,
        write_fn: Callable[[str, str, VersionedValue], Awaitable[bool]],
    ) -> int:
        payload = VersionedValue(value=value, version=version)
        tasks = [
            asyncio.create_task(write_fn(replica, key, payload))
            for replica in self._replicas
        ]

        acks = 0
        try:
            for future in asyncio.as_completed(tasks):
                try:
                    if await future:
                        acks += 1
                        if acks >= self._w:
                            return acks
                except Exception:
                    continue
        finally:
            for task in tasks:
                if not task.done():
                    task.cancel()

        raise QuorumError(f"Неуспешен Write Quorum: получени {acks} от нужни {self._w}.")

    async def read(
        self,
        key: str,
        read_fn: Callable[[str, str], Awaitable[VersionedValue | None]],
    ) -> VersionedValue | None:
        tasks = [
            asyncio.create_task(read_fn(replica, key))
            for replica in self._replicas
        ]

        responses: list[VersionedValue | None] = []
        try:
            for future in asyncio.as_completed(tasks):
                try:
                    res = await future
                    responses.append(res)
                    if len(responses) >= self._r:
                        valid = [r for r in responses if r is not None]
                        if not valid:
                            return None
                        # Връщаме стойността с най-висока версия (Last-Write-Wins по логическа версия)
                        return max(valid, key=lambda item: item.version)
                except Exception:
                    continue
        finally:
            for task in tasks:
                if not task.done():
                    task.cancel()

        raise QuorumError(f"Неуспешен Read Quorum: получени {len(responses)} от нужни {self._r}.")
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`etcd3` / `aetcd`:** Python клиенти за **etcd** (Raft консенсус), предоставящи разпределени заключвания с **Leases (`lease.id` като Fencing Token)**, транзакции (`Txn` Compare-And-Swap) и `watch` известия при промяна на конфигурация или избор на лидер.
* **`kazoo`:** Официалният високонивов Python клиент за **Apache ZooKeeper** (ZAB протокол) с готови рецепти за **Leader Election (`Election`)**, **Distributed Locks (`Lock`)**, **Barriers** и ефимерни последователни възли (`EPHEMERAL_SEQUENTIAL`).
* **`redis.asyncio` (Lua CAS):** За олекотени разпределени заключвания (Efficiency locks) с атомарно освобождаване чрез сравняване на уникален owner token в Lua скрипт.

---

## 5. Unit Тестове (`pytest`)

```python
import asyncio
import pytest

class FakeClock:
    def __init__(self, now: float = 0.0) -> None:
        self.now = now

    def __call__(self) -> float:
        return self.now

    def advance(self, seconds: float) -> None:
        self.now += seconds

def test_fencing_token_prevents_split_brain_after_gc_pause() -> None:
    clock = FakeClock(100.0)
    coordinator = FencedLockCoordinator(clock=clock)
    storage = FencedKeyValueStore()

    # 1. Клиент А придобива lease за 10s и получава fencing_token = 1
    lease_a = coordinator.try_acquire("account:99", owner="worker-A", ttl_sec=10.0)
    assert lease_a is not None
    assert lease_a.fencing_token == 1

    # 2. Клиент А попада в 15s GC пауза -> lease изтича
    clock.advance(15.0)

    # 3. Клиент Б придобива нов lease и получава fencing_token = 2
    lease_b = coordinator.try_acquire("account:99", owner="worker-B", ttl_sec=10.0)
    assert lease_b is not None
    assert lease_b.fencing_token == 2

    # 4. Клиент Б записва успешно с token = 2
    storage.write("account:99", "balance=500", fencing_token=lease_b.fencing_token)
    assert storage.read("account:99") == "balance=500"

    # 5. Клиент А се събужда и опитва да презапише със стария token = 1 -> отхвърлен!
    with pytest.raises(StaleFencingTokenError):
        storage.write("account:99", "balance=0", fencing_token=lease_a.fencing_token)

    assert storage.read("account:99") == "balance=500"

def test_vector_clock_detects_causality_and_concurrent_conflicts() -> None:
    vc_a = VectorClock().tick("node-1")           # {"node-1": 1}
    vc_b = vc_a.tick("node-2")                    # {"node-1": 1, "node-2": 1}

    assert vc_a.compare(vc_b) == CausalRelation.BEFORE
    assert vc_b.compare(vc_a) == CausalRelation.AFTER

    # Два независими записа от vc_a -> конкурентен конфликт!
    branch_1 = vc_a.tick("node-1")                # {"node-1": 2}
    branch_2 = vc_a.tick("node-3")                # {"node-1": 1, "node-3": 1}

    assert branch_1.compare(branch_2) == CausalRelation.CONCURRENT
    merged = branch_1.merge(branch_2).tick("node-1")
    assert merged.as_dict() == {"node-1": 3, "node-3": 1}

def test_quorum_coordinator_succeeds_despite_slow_or_failed_replica() -> None:
    async def run_test() -> None:
        replicas = ["replica-1", "replica-2", "replica-3"]
        # N=3, R=2, W=2 (R + W = 4 > 3)
        quorum = QuorumCoordinator(replicas=replicas, read_quorum=2, write_quorum=2)
        replica_data: dict[str, dict[str, VersionedValue]] = {r: {} for r in replicas}

        async def mock_write(replica: str, key: str, val: VersionedValue) -> bool:
            if replica == "replica-3":
                raise ConnectionError("Replica 3 е недостъпна")
            replica_data[replica][key] = val
            return True

        acks = await quorum.write("order:1", "PAID", version=5, write_fn=mock_write)
        assert acks == 2

        # Симулираме, че replica-1 има стара версия (v=3), а replica-2 има новата (v=5)
        replica_data["replica-1"]["order:1"] = VersionedValue("PENDING", version=3)

        async def mock_read(replica: str, key: str) -> VersionedValue | None:
            if replica == "replica-3":
                await asyncio.sleep(5.0)  # Бавна реплика, не трябва да я чакаме
            return replica_data[replica].get(key)

        result = await quorum.read("order:1", read_fn=mock_read)
        assert result == VersionedValue("PAID", version=5)

    asyncio.run(run_test())
```

---

[⬅️ Предишна](09-00-Consensus-And-Distributed-Coordination.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-02-Consensus-And-Distributed-Coordination-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
e и получава fencing_token = 2
