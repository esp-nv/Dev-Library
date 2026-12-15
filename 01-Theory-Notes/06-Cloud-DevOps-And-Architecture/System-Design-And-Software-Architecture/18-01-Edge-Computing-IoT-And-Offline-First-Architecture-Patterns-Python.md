[⬅️ Предишна](18-00-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-02-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-CSharp.md)

---

# 🐍 18-01. Edge Computing, IoT & Offline-First Architecture Patterns — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за **Edge Computing, IoT и Offline-First системи** в **Python 3.11+**. Покрива **Hybrid Logical Clock (HLC)** за причинно-следствена наредба без зависимост от синхронизирани часовници, **State-Based CRDTs (G-Counter, LWW-Register и Add-Wins OR-Set)** за автоматично сливане на офлайн промени без конфликти, **Bounded Edge Store-and-Forward Outbox Buffer** с приоритетно запазване при запълване и **Device Shadow (Digital Twin) Delta Engine**, продукционни Python инструменти (**`paho-mqtt` / `aiomqtt`**, **`pycrdt`**, **SQLite WAL Mode**, **AWS IoT Device SDK / Azure IoT SDK**) и изолирани **`pytest`** тестове.

---

## 1. Hybrid Logical Clock (HLC) & State-Based CRDTs

Комбинира **Hybrid Logical Clock** `(physical_ms, logical, node_id)` за детерминистично подреждане на събития между офлайн възли и три фундаментални CRDT структури (**G-Counter**, **LWW-Register**, **OR-Set**):

```python
from __future__ import annotations

from dataclasses import dataclass, field
from typing import Generic, TypeVar
import uuid

T = TypeVar("T")

@dataclass(frozen=True, order=True)
class HlcTimestamp:
    """Хибриден логически времеви печат с гарантирана пълна наредба (Total Order)."""

    physical_ms: int
    logical: int
    node_id: str

class HybridLogicalClock:
    """Генерира монотонни HLC печати при локални събития и при получаване на отдалечени."""

    def __init__(self, node_id: str) -> None:
        if not node_id:
            raise ValueError("node_id не може да е празен.")
        self._node_id = node_id
        self._last_physical_ms = 0
        self._logical = 0

    def now(self, current_wall_ms: int) -> HlcTimestamp:
        if current_wall_ms > self._last_physical_ms:
            self._last_physical_ms = current_wall_ms
            self._logical = 0
        else:
            self._logical += 1
        return HlcTimestamp(self._last_physical_ms, self._logical, self._node_id)

    def update(self, remote: HlcTimestamp, current_wall_ms: int) -> HlcTimestamp:
        max_pt = max(self._last_physical_ms, remote.physical_ms, current_wall_ms)
        if max_pt == self._last_physical_ms == remote.physical_ms:
            self._logical = max(self._logical, remote.logical) + 1
        elif max_pt == self._last_physical_ms:
            self._logical += 1
        elif max_pt == remote.physical_ms:
            self._logical = remote.logical + 1
        else:
            self._logical = 0

        self._last_physical_ms = max_pt
        return HlcTimestamp(self._last_physical_ms, self._logical, self._node_id)

class GCounter:
    """Grow-Only Counter CRDT (комутативно, асоциативно и идемпотентно сливане)."""

    def __init__(self, counts: dict[str, int] | None = None) -> None:
        self._counts: dict[str, int] = dict(counts) if counts else {}

    def increment(self, node_id: str, amount: int = 1) -> None:
        if amount < 0:
            raise ValueError("G-Counter поддържа само неотрицателно нарастване.")
        self._counts[node_id] = self._counts.get(node_id, 0) + amount

    @property
    def value(self) -> int:
        return sum(self._counts.values())

    def merge(self, other: GCounter) -> GCounter:
        all_nodes = set(self._counts) | set(other._counts)
        merged = {
            node: max(self._counts.get(node, 0), other._counts.get(node, 0))
            for node in all_nodes
        }
        return GCounter(merged)

@dataclass(frozen=True)
class LwwRegister(Generic[T]):
    """Last-Write-Wins Register CRDT, управляван от HybridLogicalClock."""

    value: T
    timestamp: HlcTimestamp

    def write(self, new_value: T, new_timestamp: HlcTimestamp) -> LwwRegister[T]:
        if new_timestamp > self.timestamp:
            return LwwRegister(value=new_value, timestamp=new_timestamp)
        return self

    def merge(self, other: LwwRegister[T]) -> LwwRegister[T]:
        return other if other.timestamp > self.timestamp else self

@dataclass
class OrSet(Generic[T]):
    """Observed-Removed Set CRDT с Add-Wins семантика при едновременно добавяне и триене."""

    adds: dict[T, set[str]] = field(default_factory=dict)
    removes: set[str] = field(default_factory=set)

    def add(self, element: T) -> str:
        tag = str(uuid.uuid4())
        self.adds.setdefault(element, set()).add(tag)
        return tag

    def remove(self, element: T) -> None:
        observed_tags = self.adds.get(element, set())
        self.removes.update(observed_tags)

    def elements(self) -> set[T]:
        result: set[T] = set()
        for element, tags in self.adds.items():
            if tags - self.removes:
                result.add(element)
        return result

    def merge(self, other: OrSet[T]) -> OrSet[T]:
        merged_removes = self.removes | other.removes
        merged_adds: dict[T, set[str]] = {}
        for element in set(self.adds) | set(other.adds):
            combined_tags = (self.adds.get(element, set()) | other.adds.get(element, set())) - merged_removes
            if combined_tags:
                merged_adds[element] = combined_tags
        return OrSet(adds=merged_adds, removes=merged_removes)
```

---

## 2. Bounded Edge Store-and-Forward Outbox Buffer

Осигурява локално буфериране на телеметрия и команди при загуба на мрежова свързаност с фиксиран капацитет (`max_items`), приоритетно изхвърляне на най-старите нископриоритетни съобщения и идемпотентно източване (drain) при възстановяване на връзката:

```python
from collections import deque
from dataclasses import dataclass
from typing import Any

@dataclass(frozen=True)
class EdgeOutboxMessage:
    message_id: str
    topic: str
    payload: dict[str, Any]
    priority: int = 1  # 0 = нормална телеметрия, 1 = критична аларма / бизнес мутация

class BoundedStoreAndForwardBuffer:
    """Локален Store-and-Forward буфер с защита на критични съобщения при препълване."""

    def __init__(self, max_items: int) -> None:
        if max_items <= 0:
            raise ValueError("max_items трябва да е положително число.")
        self._max_items = max_items
        self._queue: deque[EdgeOutboxMessage] = deque()
        self._dropped_count = 0

    def enqueue(self, message: EdgeOutboxMessage) -> None:
        if len(self._queue) >= self._max_items:
            # Опитваме първо да освободим място от най-старото нископриоритетно съобщение (priority == 0)
            evicted = False
            for idx, existing in enumerate(self._queue):
                if existing.priority == 0:
                    del self._queue[idx]
                    evicted = True
                    break
            if not evicted:
                # Всички са с висок приоритет -> изхвърляме най-старото (FIFO ring-buffer поведение)
                self._queue.popleft()
            self._dropped_count += 1

        self._queue.append(message)

    def peek_batch(self, batch_size: int) -> list[EdgeOutboxMessage]:
        return list(self._queue)[:batch_size]

    def ack_batch(self, acked_ids: set[str]) -> int:
        before = len(self._queue)
        self._queue = deque(m for m in self._queue if m.message_id not in acked_ids)
        return before - len(self._queue)

    @property
    def size(self) -> int:
        return len(self._queue)

    @property
    def dropped_count(self) -> int:
        return self._dropped_count
```

---

## 3. Device Shadow (Digital Twin) Delta Engine

Синхронизира желаното състояние от облака (`desired`) и докладваното състояние от устройството (`reported`), като изчислява минималния `delta` пакет при повторно свързване:

```python
from dataclasses import dataclass, field
from typing import Any

@dataclass
class DeviceShadow:
    """Digital Twin модел (desired vs reported) с автоматично изчисляване на delta."""

    device_id: str
    desired: dict[str, Any] = field(default_factory=dict)
    reported: dict[str, Any] = field(default_factory=dict)
    version: int = 0

    def update_desired(self, patch: dict[str, Any]) -> dict[str, Any]:
        self.desired.update(patch)
        self.version += 1
        return self.compute_delta()

    def update_reported(self, patch: dict[str, Any]) -> dict[str, Any]:
        self.reported.update(patch)
        self.version += 1
        return self.compute_delta()

    def compute_delta(self) -> dict[str, Any]:
        """Връща само ключовете, в които desired се различава от reported."""
        return {
            key: desired_val
            for key, desired_val in self.desired.items()
            if key not in self.reported or self.reported[key] != desired_val
        }
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`aiomqtt` / `paho-mqtt`:** Стандартни клиенти за MQTT 3.1.1 и MQTT 5.0 с поддръжка за QoS 0/1/2, Persistent Sessions (`clean_session=False`), Last Will and Testament (LWT) и TLS клиентски сертификати.
* **`pycrdt`:** Високопроизводителни Rust-базирани CRDT структури (Yrs/Yjs съвместими) за Python при локална синхронизация и колаборативни офлайн състояния.
* **SQLite с `PRAGMA journal_mode=WAL` и `synchronous=FULL`:** Индустриалният стандарт за локално персистентно съхранение на Edge шлюзове и мобилни устройства с ACID гаранции при внезапно спиране на захранването.
* **AWS IoT Device SDK for Python (`awsiotsdk`) & Azure IoT Device SDK:** Нативна интеграция с облачни MQTT брокери, Device Shadows / Device Twins, X.509 Fleet Provisioning и OTA Jobs.

---

## 5. Unit Тестове (`pytest`)

```python
import pytest

def test_hlc_and_crdts_merge_concurrent_offline_updates() -> None:
    clock_edge_1 = HybridLogicalClock("edge-1")
    clock_edge_2 = HybridLogicalClock("edge-2")

    # 1. LWW-Register: edge-2 записва по-късно (по HLC), сливането е комутативно
    ts1 = clock_edge_1.now(current_wall_ms=1_000)
    ts2 = clock_edge_2.now(current_wall_ms=1_005)

    reg_a = LwwRegister(value="STANDBY", timestamp=ts1)
    reg_b = LwwRegister(value="ACTIVE", timestamp=ts2)

    assert reg_a.merge(reg_b).value == "ACTIVE"
    assert reg_b.merge(reg_a).value == "ACTIVE"

    # 2. G-Counter: независимо броене на две офлайн устройства
    c1 = GCounter()
    c1.increment("edge-1", 4)
    c2 = GCounter()
    c2.increment("edge-2", 7)

    merged_counter = c1.merge(c2)
    assert merged_counter.value == 11
    # Идемпотентност при повторно сливане
    assert merged_counter.merge(c2).value == 11

    # 3. OR-Set (Add-Wins): edge-1 трие стария елемент, edge-2 го добавя наново офлайн
    set1: OrSet[str] = OrSet()
    set1.add("sensor-temp-01")
    set2 = set1.merge(OrSet())  # Синхронизирано начално състояние

    set1.remove("sensor-temp-01")  # Офлайн изтриване на edge-1
    set2.add("sensor-temp-01")     # Офлайн повторно добавяне на edge-2 (нов уникален таг)

    final_set = set1.merge(set2)
    assert "sensor-temp-01" in final_set.elements()

def test_bounded_store_and_forward_buffer_prioritizes_critical_messages() -> None:
    buf = BoundedStoreAndForwardBuffer(max_items=3)

    buf.enqueue(EdgeOutboxMessage("m-1", "telemetry/temp", {"c": 22.1}, priority=0))
    buf.enqueue(EdgeOutboxMessage("m-2", "alarms/overheat", {"c": 95.0}, priority=1))
    buf.enqueue(EdgeOutboxMessage("m-3", "telemetry/temp", {"c": 22.3}, priority=0))

    # При 4-то съобщение буферът е пълен -> изхвърля най-старото с priority=0 ("m-1"), запазвайки алармата "m-2"
    buf.enqueue(EdgeOutboxMessage("m-4", "telemetry/temp", {"c": 22.5}, priority=0))

    assert buf.size == 3
    assert buf.dropped_count == 1
    queued_ids = [m.message_id for m in buf.peek_batch(10)]
    assert queued_ids == ["m-2", "m-3", "m-4"]

    # Потвърждаване (ACK) след възстановяване на връзката
    acked = buf.ack_batch({"m-2", "m-3"})
    assert acked == 2
    assert [m.message_id for m in buf.peek_batch(10)] == ["m-4"]

def test_device_shadow_computes_and_clears_delta() -> None:
    shadow = DeviceShadow(device_id="hvac-room-101")

    # Облакът задава желана температура, докато устройството е офлайн
    delta = shadow.update_desired({"targetTemp": 21.5, "fanMode": "AUTO"})
    assert delta == {"targetTemp": 21.5, "fanMode": "AUTO"}

    # Устройството се свързва, прилага промяната и докладва текущото си състояние
    remaining_delta = shadow.update_reported({"targetTemp": 21.5, "fanMode": "AUTO"})
    assert remaining_delta == {}
```

---

[⬅️ Предишна](18-00-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-02-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
