[⬅️ Предишна](08-00-Rate-Limiting-And-Load-Shedding.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-02-Rate-Limiting-And-Load-Shedding-CSharp.md)

---

# 🐍 08-01. Rate Limiting & Load Shedding — Python

**Резюме:** Пълна практическа имплементация на шаблоните за контрол на трафика и самозащита на сървъри в **Python 3.11+**. Покрива **Token Bucket Rate Limiter** с поддръжка на burst и изчисляване на `Retry-After`, **Sliding Window Counter** с $O(1)$ памет за избягване на Boundary Burst ефекта, **Priority-Based Adaptive Load Shedder (AIMD + Concurrency Limit)** за защита при претоварване, продукционни Python инструменти (**`limits`**, **`slowapi`**, **`redis.asyncio` + Lua**) и изолирани **`pytest`** тестове.

---

## 1. Token Bucket Rate Limiter (с Burst и `Retry-After`)

Позволява кратки пикове до `capacity`, докато дългосрочната скорост е ограничена до `refill_rate` жетона в секунда. При отхвърляне връща точното време за изчакване (`retry_after_sec`):

```python
from dataclasses import dataclass
import time
from typing import Callable

@dataclass(frozen=True)
class RateLimitDecision:
    allowed: bool
    remaining: float
    retry_after_sec: float

class TokenBucketLimiter:
    def __init__(
        self,
        capacity: float,
        refill_rate_per_sec: float,
        clock: Callable[[], float] = time.monotonic,
    ) -> None:
        if capacity <= 0 or refill_rate_per_sec <= 0:
            raise ValueError("capacity и refill_rate_per_sec трябва да са положителни.")
        self._capacity = float(capacity)
        self._refill_rate = float(refill_rate_per_sec)
        self._clock = clock
        self._buckets: dict[str, tuple[float, float]] = {}

    def allow(self, key: str, cost: float = 1.0) -> RateLimitDecision:
        if cost <= 0:
            raise ValueError("cost трябва да е положително число.")

        now = self._clock()
        tokens, last_refill = self._buckets.get(key, (self._capacity, now))

        elapsed = max(0.0, now - last_refill)
        tokens = min(self._capacity, tokens + elapsed * self._refill_rate)

        if tokens >= cost:
            tokens -= cost
            self._buckets[key] = (tokens, now)
            return RateLimitDecision(allowed=True, remaining=tokens, retry_after_sec=0.0)

        # Запазваме обновеното състояние без да приспадаме жетони
        self._buckets[key] = (tokens, now)
        deficit = cost - tokens
        retry_after = deficit / self._refill_rate
        return RateLimitDecision(allowed=False, remaining=tokens, retry_after_sec=retry_after)
```

---

## 2. Sliding Window Counter ($O(1)$ Памет)

Избягва двойния пик на границата между два фиксирани прозореца (**Boundary Burst**), като комбинира брояча на предишния и текущия прозорец спрямо изминалото време:

```python
import math
import time
from typing import Callable

class SlidingWindowCounterLimiter:
    def __init__(
        self,
        limit: int,
        window_sec: float,
        clock: Callable[[], float] = time.monotonic,
    ) -> None:
        if limit <= 0 or window_sec <= 0:
            raise ValueError("limit и window_sec трябва да са положителни.")
        self._limit = limit
        self._window_sec = float(window_sec)
        self._clock = clock
        # key -> (current_window_id, current_count, prev_window_id, prev_count)
        self._state: dict[str, tuple[int, int, int, int]] = {}

    def allow(self, key: str) -> RateLimitDecision:
        now = self._clock()
        window_id = int(math.floor(now / self._window_sec))
        elapsed_in_window = now - (window_id * self._window_sec)
        prev_weight = 1.0 - (elapsed_in_window / self._window_sec)

        curr_id, curr_count, prev_id, prev_count = self._state.get(
            key, (window_id, 0, window_id - 1, 0)
        )

        if curr_id != window_id:
            prev_count = curr_count if curr_id == window_id - 1 else 0
            prev_id = window_id - 1
            curr_id = window_id
            curr_count = 0

        estimated = (prev_count * prev_weight) + curr_count
        if estimated + 1.0 <= self._limit:
            curr_count += 1
            self._state[key] = (curr_id, curr_count, prev_id, prev_count)
            remaining = max(0.0, self._limit - (estimated + 1.0))
            return RateLimitDecision(allowed=True, remaining=remaining, retry_after_sec=0.0)

        self._state[key] = (curr_id, curr_count, prev_id, prev_count)
        retry_after = max(0.001, self._window_sec - elapsed_in_window)
        return RateLimitDecision(allowed=False, remaining=0.0, retry_after_sec=retry_after)
```

---

## 3. Priority-Based Adaptive Load Shedder (Concurrency + AIMD)

Защитава самия сървър при пиков трафик:
1. Ограничава паралелно изпълняваните заявки (**In-Flight Concurrency**) чрез **AIMD** (увеличава лимита бавно при ниска латентност, намалява го рязко при бавни отговори).
2. При високо натоварване отхвърля първо **нископриоритетния** трафик (`LOW`, после `NORMAL`), за да запази капацитет за критичните операции (`CRITICAL`).

```python
from contextlib import asynccontextmanager
from enum import IntEnum
import time
from typing import AsyncIterator, Callable

class RequestPriority(IntEnum):
    CRITICAL = 1  # Плащания, автентикация
    NORMAL = 2    # Стандартен потребителски трафик
    LOW = 3       # Аналитика, фонови синхронизации

class LoadSheddingError(RuntimeError):
    """Хвърля се, когато сървърът отхвърли заявката (HTTP 503)."""

class AdaptiveLoadShedder:
    def __init__(
        self,
        initial_limit: int = 20,
        min_limit: int = 4,
        max_limit: int = 200,
        target_latency_sec: float = 0.15,
        clock: Callable[[], float] = time.monotonic,
    ) -> None:
        self._limit = float(initial_limit)
        self._min_limit = float(min_limit)
        self._max_limit = float(max_limit)
        self._target_latency = target_latency_sec
        self._clock = clock
        self._in_flight = 0

    @property
    def current_limit(self) -> int:
        return int(self._limit)

    @property
    def in_flight(self) -> int:
        return self._in_flight

    def _should_shed(self, priority: RequestPriority) -> bool:
        limit = self.current_limit
        if self._in_flight >= limit:
            return True

        utilization = self._in_flight / max(1, limit)
        # При над 70% натоварване режем LOW; при над 90% режем и NORMAL
        if priority == RequestPriority.LOW and utilization >= 0.70:
            return True
        if priority == RequestPriority.NORMAL and utilization >= 0.90:
            return True
        return False

    @asynccontextmanager
    async def acquire(
        self, priority: RequestPriority = RequestPriority.NORMAL
    ) -> AsyncIterator[None]:
        if self._should_shed(priority):
            raise LoadSheddingError(
                f"Server overloaded (in_flight={self._in_flight}, limit={self.current_limit}, priority={priority.name})"
            )

        self._in_flight += 1
        start = self._clock()
        failed = False
        try:
            yield
        except BaseException:
            failed = True
            raise
        finally:
            duration = max(0.0, self._clock() - start)
            self._in_flight -= 1
            self._adjust_limit(duration, failed)

    def _adjust_limit(self, duration_sec: float, failed: bool) -> None:
        if failed or duration_sec > self._target_latency:
            # Multiplicative Decrease (намаляваме рязко при деградация)
            self._limit = max(self._min_limit, self._limit * 0.75)
        else:
            # Additive Increase (увеличаваме плавно при здраво поведение)
            self._limit = min(self._max_limit, self._limit + 1.0)
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`limits`:** Най-популярната Python библиотека за Rate Limiting с вградени алгоритми (Fixed Window, Moving Window, Sliding Window Counter) и бекенди за **Redis**, **Memcached** и **MongoDB** чрез атомарни Lua скриптове.
* **`slowapi`:** Готова интеграция на `limits` за **FastAPI** и **Starlette** с автоматично добавяне на `429 Too Many Requests` и `Retry-After` HTTP заглавки.
* **`redis.asyncio` + Lua Scripts:** За ултраниска латентност и пълна атомарност при разпределени клъстери (използване на `register_script` и `EVALSHA`).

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

def test_token_bucket_allows_burst_and_calculates_retry_after() -> None:
    clock = FakeClock(10.0)
    limiter = TokenBucketLimiter(capacity=5, refill_rate_per_sec=2.0, clock=clock)

    # 1. Изразходваме целия burst от 5 жетона
    for _ in range(5):
        assert limiter.allow("client:42").allowed is True

    # 2. 6-тата заявка е отхвърлена; при 2 жетона/сек чакаме 0.5 сек за 1 жетон
    denied = limiter.allow("client:42")
    assert denied.allowed is False
    assert denied.retry_after_sec == pytest.approx(0.5)

    # 3. След 1.0 секунда се възстановяват 2 жетона
    clock.advance(1.0)
    assert limiter.allow("client:42").allowed is True
    assert limiter.allow("client:42").allowed is True
    assert limiter.allow("client:42").allowed is False

def test_sliding_window_prevents_boundary_burst() -> None:
    clock = FakeClock(0.0)
    limiter = SlidingWindowCounterLimiter(limit=10, window_sec=10.0, clock=clock)

    # Изпращаме 10 заявки в края на първия прозорец (t = 9.0s)
    clock.advance(9.0)
    for _ in range(10):
        assert limiter.allow("ip:1.2.3.4").allowed is True

    # Преминаваме в следващия прозорец (t = 11.0s -> 10% от новия прозорец, 90% тегло от стария)
    # Оценен брой = 10 * 0.9 + 0 = 9.0 -> позволена е само 1 нова заявка вместо 10!
    clock.advance(2.0)
    assert limiter.allow("ip:1.2.3.4").allowed is True
    assert limiter.allow("ip:1.2.3.4").allowed is False

def test_adaptive_load_shedder_prioritizes_critical_and_adapts_aimd() -> None:
    async def run_test() -> None:
        clock = FakeClock(0.0)
        shedder = AdaptiveLoadShedder(
            initial_limit=10,
            min_limit=4,
            max_limit=50,
            target_latency_sec=0.10,
            clock=clock,
        )

        # Заемаме 7 от 10 слота (70% натоварване)
        entered = asyncio.Event()
        release = asyncio.Event()

        async def hold_slot() -> None:
            async with shedder.acquire(RequestPriority.CRITICAL):
                if shedder.in_flight == 7:
                    entered.set()
                await release.wait()

        workers = [asyncio.create_task(hold_slot()) for _ in range(7)]
        await entered.wait()

        # При 70% натоварване LOW се отхвърля, но NORMAL и CRITICAL минават
        with pytest.raises(LoadSheddingError):
            async with shedder.acquire(RequestPriority.LOW):
                pass

        async with shedder.acquire(RequestPriority.NORMAL):
            pass

        # Симулираме висока латентност (0.50s > 0.10s) -> AIMD намалява лимита (10 * 0.75 = 7)
        clock.advance(0.50)
        release.set()
        await asyncio.gather(*workers)

        assert shedder.current_limit < 10

    asyncio.run(run_test())
```

---

[⬅️ Предишна](08-00-Rate-Limiting-And-Load-Shedding.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-02-Rate-Limiting-And-Load-Shedding-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
