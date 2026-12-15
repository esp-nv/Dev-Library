[⬅️ Предишна](07-00-Distributed-Caching-And-Consistency.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-02-Distributed-Caching-And-Consistency-CSharp.md)

---

# 🐍 07-01. Distributed Caching & Consistency — Python

**Резюме:** Пълна практическа имплементация на шаблоните за разпределено кеширане и съгласуваност в **Python 3.11+**. Покрива **Cache-Aside с TTL Jitter** (защита от Cache Avalanche) и **Negative Caching** (защита от Cache Penetration), асинхронен **Singleflight / Request Coalescing** (защита от Cache Stampede при паралелни заявки), **Consistent Hashing Ring с Virtual Nodes** за шардиране на кеш сървъри, продукционни Python инструменти (**`redis.asyncio`**, **`aiocache`**, **`cachetools`**) и изолирани **`pytest`** тестове.

---

## 1. Cache-Aside с TTL Jitter & Negative Caching

За да предотвратим **Cache Avalanche** (едновременно изтичане на хиляди ключове) и **Cache Penetration** (заявки за несъществуващи ID-та, които удрят директно БД), добавяме случаен **TTL Jitter** и специален sentinel маркер `_NULL_SENTINEL` с кратък TTL:

```python
from dataclasses import dataclass
import random
import time
from typing import Any, Callable, Generic, TypeVar

T = TypeVar("T")

_NULL_SENTINEL = object()

@dataclass
class _CacheEntry:
    value: Any
    expires_at: float

class ResilientCacheAside(Generic[T]):
    def __init__(
        self,
        base_ttl_sec: float = 60.0,
        jitter_sec: float = 10.0,
        null_ttl_sec: float = 15.0,
        clock: Callable[[], float] = time.monotonic,
        rng: Callable[[float, float], float] = random.uniform,
    ) -> None:
        self._base_ttl = base_ttl_sec
        self._jitter = jitter_sec
        self._null_ttl = null_ttl_sec
        self._clock = clock
        self._rng = rng
        self._store: dict[str, _CacheEntry] = {}

    def get_or_load(self, key: str, loader: Callable[[str], T | None]) -> T | None:
        now = self._clock()
        entry = self._store.get(key)

        if entry is not None and entry.expires_at > now:
            return None if entry.value is _NULL_SENTINEL else entry.value

        # Cache Miss или изтекъл TTL -> зареждаме от източника (БД)
        loaded = loader(key)
        if loaded is None:
            # Negative Caching: предпазва БД от повторни заявки за липсващ ключ
            self._store[key] = _CacheEntry(
                value=_NULL_SENTINEL,
                expires_at=now + self._null_ttl,
            )
            return None

        ttl = self._base_ttl + self._rng(0.0, self._jitter)
        self._store[key] = _CacheEntry(value=loaded, expires_at=now + ttl)
        return loaded

    def invalidate(self, key: str) -> None:
        """Изтрива ключа при запис/промяна в БД (Cache Invalidation)."""
        self._store.pop(key, None)
```

---

## 2. Singleflight / Request Coalescing (Защита от Cache Stampede)

Когато горещ ключ изтече и 500 паралелни `asyncio` корутини го поискат едновременно, **Singleflight** гарантира, че функцията `loader` ще се изпълни **само веднъж**, а останалите 499 корутини ще изчакат същия `asyncio.Future`:

```python
import asyncio
from typing import Awaitable, Callable, Generic, TypeVar

T = TypeVar("T")

class AsyncSingleflight(Generic[T]):
    def __init__(self) -> None:
        self._in_flight: dict[str, asyncio.Future[T]] = {}

    async def do(self, key: str, loader: Callable[[], Awaitable[T]]) -> T:
        existing_future = self._in_flight.get(key)
        if existing_future is not None:
            return await existing_future

        loop = asyncio.get_running_loop()
        future: asyncio.Future[T] = loop.create_future()
        self._in_flight[key] = future

        try:
            result = await loader()
            future.set_result(result)
            return result
        except BaseException as exc:
            future.set_exception(exc)
            raise
        finally:
            self._in_flight.pop(key, None)
```

---

## 3. Consistent Hashing Ring с Virtual Nodes

Разпределя ключовете върху пръстен \([0, 2^{32}-1]\). При добавяне или премахване на кеш възел се преместват само ключовете от съседния сегмент, без да се инвалидира целият клъстер:

```python
from bisect import bisect_right
import hashlib

class ConsistentHashRing:
    def __init__(self, virtual_nodes: int = 100) -> None:
        if virtual_nodes <= 0:
            raise ValueError("virtual_nodes трябва да е положително число.")
        self._virtual_nodes = virtual_nodes
        self._ring: dict[int, str] = {}
        self._sorted_hashes: list[int] = []

    @staticmethod
    def _hash(value: str) -> int:
        digest = hashlib.md5(value.encode("utf-8"), usedforsecurity=False).digest()
        return int.from_bytes(digest[:4], byteorder="big")

    def add_node(self, node: str) -> None:
        for i in range(self._virtual_nodes):
            vnode_hash = self._hash(f"{node}#vn{i}")
            if vnode_hash not in self._ring:
                self._ring[vnode_hash] = node
                self._sorted_hashes.append(vnode_hash)
        self._sorted_hashes.sort()

    def remove_node(self, node: str) -> None:
        to_remove = {h for h, n in self._ring.items() if n == node}
        for h in to_remove:
            del self._ring[h]
        self._sorted_hashes = [h for h in self._sorted_hashes if h not in to_remove]

    def get_node(self, key: str) -> str:
        if not self._sorted_hashes:
            raise LookupError("Няма налични възли в пръстена.")

        key_hash = self._hash(key)
        idx = bisect_right(self._sorted_hashes, key_hash)
        if idx == len(self._sorted_hashes):
            idx = 0
        return self._ring[self._sorted_hashes[idx]]
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`redis.asyncio` (redis-py):** Официалният асинхронен клиент за Redis/Valkey с вградена поддръжка на **Redis Cluster**, **Redis Sentinel**, **Lua скриптове** (за атомарно четене + удължаване на TTL) и **Client-Side Caching (RESP3)**.
* **`cachetools`:** Лека библиотека за локален L1 in-memory кеш с готови политики `LRUCache`, `LFUCache` и `TTLCache`.
* **`aiocache` / `cashews`:** Високонивови декоратори за асинхронно кеширане с вграден **Stampede protection (Early Expiration / Locking)** и **Hit/Miss метрики**.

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

def test_cache_aside_applies_jitter_and_negative_caching() -> None:
    clock = FakeClock(100.0)
    db_calls = 0

    def fake_db(key: str) -> str | None:
        nonlocal db_calls
        db_calls += 1
        return "user-profile-data" if key == "user:1" else None

    cache = ResilientCacheAside[str](
        base_ttl_sec=60.0,
        jitter_sec=10.0,
        null_ttl_sec=15.0,
        clock=clock,
        rng=lambda low, high: 5.0,  # Детерминистичен jitter +5s -> общ TTL = 65s
    )

    # 1. Съществуващ ключ -> зарежда се веднъж и важи 65 секунди
    assert cache.get_or_load("user:1", fake_db) == "user-profile-data"
    assert cache.get_or_load("user:1", fake_db) == "user-profile-data"
    assert db_calls == 1

    clock.advance(61.0)  # Все още е валиден заради +5s jitter
    assert cache.get_or_load("user:1", fake_db) == "user-profile-data"
    assert db_calls == 1

    clock.advance(5.0)  # Вече е изтекъл (66s > 65s)
    assert cache.get_or_load("user:1", fake_db) == "user-profile-data"
    assert db_calls == 2

    # 2. Несъществуващ ключ -> Negative Caching за 15 секунди
    assert cache.get_or_load("user:999", fake_db) is None
    assert cache.get_or_load("user:999", fake_db) is None
    assert db_calls == 3

def test_singleflight_coalesces_concurrent_requests() -> None:
    async def run_test() -> None:
        sf = AsyncSingleflight[str]()
        db_loads = 0

        async def slow_db_query() -> str:
            nonlocal db_loads
            db_loads += 1
            await asyncio.sleep(0.02)
            return "computed-value"

        results = await asyncio.gather(*(sf.do("hot-key", slow_db_query) for _ in range(20)))

        assert db_loads == 1
        assert all(r == "computed-value" for r in results)

    asyncio.run(run_test())

def test_consistent_hashing_minimizes_key_remapping() -> None:
    ring = ConsistentHashRing(virtual_nodes=150)
    ring.add_node("redis-node-1")
    ring.add_node("redis-node-2")
    ring.add_node("redis-node-3")

    keys = [f"session:{i}" for i in range(1000)]
    before = {k: ring.get_node(k) for k in keys}

    # Добавяме 4-ти възел -> очакваме ~25% преразпределени ключове (а не ~75% при % N)
    ring.add_node("redis-node-4")
    after = {k: ring.get_node(k) for k in keys}

    moved = sum(1 for k in keys if before[k] != after[k])
    assert 150 <= moved <= 350
```

---

[⬅️ Предишна](07-00-Distributed-Caching-And-Consistency.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-02-Distributed-Caching-And-Consistency-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
