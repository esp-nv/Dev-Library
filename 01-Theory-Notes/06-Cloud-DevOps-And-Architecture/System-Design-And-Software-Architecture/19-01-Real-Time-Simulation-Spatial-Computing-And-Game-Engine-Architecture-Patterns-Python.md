[⬅️ Предишна](19-00-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-02-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-CSharp.md)

---

# 🐍 19-01. Real-Time Simulation, Spatial Computing & Game Engine Architecture Patterns — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за **симулации в реално време, пространствени изчисления (Spatial Computing) и игрови двигатели** в **Python 3.11+**. Покрива **Entity Component System (ECS)** със съхранение по типове компоненти (SoA-ориентиран дизайн) и чисти системи, **Fixed-Timestep Simulation Loop с Accumulator, Spiral-of-Death защита и State Interpolation**, **2D Quadtree Spatial Partitioning** за \(O(\log N)\) заявки в радиус/правоъгълник и **Authoritative Multiplayer Networking (Client-Side Prediction & Server Reconciliation)**, продукционни Python инструменти (**`esper`**, **`numpy`**, **`shapely` / `rtree`**, **`pymunk` / `pygame-ce`**) и изолирани **`pytest`** тестове.

---

## 1. Entity Component System (ECS) & Fixed-Timestep Loop

Комбинира лек, високопроизводителен **ECS World** (съхраняващ компонентите в колонарни таблици по тип за бърза итерация по заявки) с **Fixed-Timestep Simulation Loop** (Gaffer on Games pattern):

```python
from __future__ import annotations

from dataclasses import dataclass
from typing import Callable, TypeVar

T = TypeVar("T")

@dataclass(slots=True)
class Position:
    x: float
    y: float

@dataclass(slots=True)
class Velocity:
    vx: float
    vy: float

@dataclass(slots=True)
class Health:
    current: int
    maximum: int

class EcsWorld:
    """Минималистичен ECS регистър с колонарно съхранение на компоненти по тип."""

    def __init__(self) -> None:
        self._next_entity_id = 1
        self._components: dict[type[object], dict[int, object]] = {}

    def create_entity(self, *components: object) -> int:
        entity_id = self._next_entity_id
        self._next_entity_id += 1
        for comp in components:
            self.add_component(entity_id, comp)
        return entity_id

    def add_component(self, entity_id: int, component: object) -> None:
        store = self._components.setdefault(type(component), {})
        store[entity_id] = component

    def get_component(self, entity_id: int, comp_type: type[T]) -> T | None:
        store = self._components.get(comp_type)
        if store is None:
            return None
        return store.get(entity_id)  # type: ignore[return-value]

    def destroy_entity(self, entity_id: int) -> None:
        for store in self._components.values():
            store.pop(entity_id, None)

    def query(self, *comp_types: type[object]) -> list[tuple[int, tuple[object, ...]]]:
        """Връща всички същности, които притежават целия набор от изискани компоненти."""
        if not comp_types:
            return []
        stores = [self._components.get(ct) for ct in comp_types]
        if any(s is None for s in stores):
            return []

        typed_stores = [s for s in stores if s is not None]
        # Стартираме от най-малкия речник за минимален брой проверки
        smallest_store = min(typed_stores, key=len)
        results: list[tuple[int, tuple[object, ...]]] = []

        for entity_id in smallest_store:
            if all(entity_id in s for s in typed_stores):
                comps = tuple(s[entity_id] for s in typed_stores)
                results.append((entity_id, comps))
        return results

def movement_system(world: EcsWorld, dt: float) -> None:
    """Чиста система: обновява Position само за същности с (Position, Velocity)."""
    for _, (pos, vel) in world.query(Position, Velocity):
        assert isinstance(pos, Position) and isinstance(vel, Velocity)
        pos.x += vel.vx * dt
        pos.y += vel.vy * dt

class FixedTimestepRunner:
    """Отделя детерминистичния физичен тик (fixed_dt) от рендерирането (alpha interpolation)."""

    def __init__(self, fixed_dt: float = 1.0 / 60.0, max_frame_dt: float = 0.25) -> None:
        if fixed_dt <= 0.0 or max_frame_dt <= 0.0:
            raise ValueError("fixed_dt и max_frame_dt трябва да са положителни.")
        self.fixed_dt = fixed_dt
        self.max_frame_dt = max_frame_dt
        self.accumulator = 0.0
        self.total_ticks = 0

    def advance(self, raw_frame_dt: float, step_fn: Callable[[float], None]) -> float:
        clamped_dt = min(max(raw_frame_dt, 0.0), self.max_frame_dt)
        self.accumulator += clamped_dt

        while self.accumulator >= self.fixed_dt:
            step_fn(self.fixed_dt)
            self.accumulator -= self.fixed_dt
            self.total_ticks += 1

        # Връща коефициент alpha в [0.0, 1.0) за плавна визуална интерполация между тикове
        return self.accumulator / self.fixed_dt
```

---

## 2. 2D Quadtree Spatial Partitioning

Пространствен индекс, който разделя 2D равнината рекурсивно на 4 квадранта (`NW`, `NE`, `SW`, `SE`) при надвишаване на `capacity` и ускорява пространствените заявки (`query_range`):

```python
from dataclasses import dataclass

@dataclass(frozen=True)
class SpatialPoint:
    entity_id: int
    x: float
    y: float

@dataclass(frozen=True)
class Aabb2D:
    """Axis-Aligned Bounding Box, дефиниран чрез център (cx, cy) и полуразмери (half_w, half_h)."""

    cx: float
    cy: float
    half_w: float
    half_h: float

    def contains(self, p: SpatialPoint) -> bool:
        return (
            self.cx - self.half_w <= p.x <= self.cx + self.half_w
            and self.cy - self.half_h <= p.y <= self.cy + self.half_h
        )

    def intersects(self, other: Aabb2D) -> bool:
        return not (
            other.cx - other.half_w > self.cx + self.half_w
            or other.cx + other.half_w < self.cx - self.half_w
            or other.cy - other.half_h > self.cy + self.half_h
            or other.cy + other.half_h < self.cy - self.half_h
        )

class Quadtree:
    """2D Quadtree за бързо пространствено търсене (Broad-Phase Collision / AOI Queries)."""

    def __init__(self, boundary: Aabb2D, capacity: int = 4, max_depth: int = 8, depth: int = 0) -> None:
        self.boundary = boundary
        self.capacity = capacity
        self.max_depth = max_depth
        self.depth = depth
        self.points: list[SpatialPoint] = []
        self.divided = False
        self.nw: Quadtree | None = None
        self.ne: Quadtree | None = None
        self.sw: Quadtree | None = None
        self.se: Quadtree | None = None

    def _subdivide(self) -> None:
        hw = self.boundary.half_w / 2.0
        hh = self.boundary.half_h / 2.0
        cx, cy = self.boundary.cx, self.boundary.cy
        next_depth = self.depth + 1

        self.nw = Quadtree(Aabb2D(cx - hw, cy + hh, hw, hh), self.capacity, self.max_depth, next_depth)
        self.ne = Quadtree(Aabb2D(cx + hw, cy + hh, hw, hh), self.capacity, self.max_depth, next_depth)
        self.sw = Quadtree(Aabb2D(cx - hw, cy - hh, hw, hh), self.capacity, self.max_depth, next_depth)
        self.se = Quadtree(Aabb2D(cx + hw, cy - hh, hw, hh), self.capacity, self.max_depth, next_depth)
        self.divided = True

    def insert(self, point: SpatialPoint) -> bool:
        if not self.boundary.contains(point):
            return False

        if len(self.points) < self.capacity or self.depth >= self.max_depth:
            self.points.append(point)
            return True

        if not self.divided:
            self._subdivide()

        assert self.nw and self.ne and self.sw and self.se
        return (
            self.nw.insert(point)
            or self.ne.insert(point)
            or self.sw.insert(point)
            or self.se.insert(point)
        )

    def query_range(self, range_box: Aabb2D) -> list[SpatialPoint]:
        found: list[SpatialPoint] = []
        if not self.boundary.intersects(range_box):
            return found

        for p in self.points:
            if range_box.contains(p):
                found.append(p)

        if self.divided:
            assert self.nw and self.ne and self.sw and self.se
            found.extend(self.nw.query_range(range_box))
            found.extend(self.ne.query_range(range_box))
            found.extend(self.sw.query_range(range_box))
            found.extend(self.se.query_range(range_box))

        return found
```

---

## 3. Client-Side Prediction & Server Reconciliation

Реализира **Authoritative Multiplayer** модела: клиентът прилага команди мигновено локално, пази буфер с непотвърдените команди и при получаване на сървърен снапшот преиграва само по-новите команди:

```python
from dataclasses import dataclass

@dataclass(frozen=True)
class PlayerInput:
    seq: int
    dx: float
    dy: float
    dt: float

def apply_movement_input(x: float, y: float, inp: PlayerInput, speed: float = 10.0) -> tuple[float, float]:
    return (x + inp.dx * speed * inp.dt, y + inp.dy * speed * inp.dt)

class PredictedPlayerClient:
    """Клиентско състояние с мигновено предвиждане (Prediction) и сървърно съгласуване (Reconciliation)."""

    def __init__(self, start_x: float = 0.0, start_y: float = 0.0, speed: float = 10.0) -> None:
        self.x = start_x
        self.y = start_y
        self.speed = speed
        self.pending_inputs: list[PlayerInput] = []

    def process_local_input(self, inp: PlayerInput) -> tuple[float, float]:
        self.x, self.y = apply_movement_input(self.x, self.y, inp, self.speed)
        self.pending_inputs.append(inp)
        return (self.x, self.y)

    def reconcile_with_server(self, auth_x: float, auth_y: float, last_processed_seq: int) -> tuple[float, float]:
        # 1. Приемаме авторитетната позиция от сървъра
        self.x = auth_x
        self.y = auth_y

        # 2. Изчистваме вече потвърдените команди от сървъра
        self.pending_inputs = [inp for inp in self.pending_inputs if inp.seq > last_processed_seq]

        # 3. Преиграваме (replay) всички останали непотвърдени команди отгоре
        for inp in self.pending_inputs:
            self.x, self.y = apply_movement_input(self.x, self.y, inp, self.speed)

        return (self.x, self.y)
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`esper`:** Лек и бърз ECS (Entity Component System) фреймуърк на чист Python с кеширани заявки върху компоненти.
* **`numpy` (SoA Векторизация):** Позволява съхраняване на компонентите (`positions`, `velocities`) като непрекъснати C масиви в паметта и обновяване на 100 000+ същности за под 1 милисекунда чрез SIMD операции.
* **`rtree` / `shapely` (STRtree):** Индустриални пространствени индекси (R-Tree / STR-Tree) за GIS, автономна навигация и сложни 2D/3D геометрични заявки.
* **`pymunk` & `pygame-ce` / `arcade`:** Детерминистична 2D физика (обвивка над Chipmunk2D) и модерни рендериращи рамки с фиксиран времеви цикъл.

---

## 5. Unit Тестове (`pytest`)

```python
import pytest

def test_ecs_world_and_fixed_timestep_runner() -> None:
    world = EcsWorld()
    drone = world.create_entity(Position(0.0, 0.0), Velocity(10.0, 5.0), Health(100, 100))
    static_wall = world.create_entity(Position(50.0, 50.0))  # Няма Velocity -> игнорира се от movement_system

    runner = FixedTimestepRunner(fixed_dt=0.1, max_frame_dt=0.5)

    # Подаваме 0.25s -> трябва да изпълни точно 2 тика по 0.1s и да остави alpha = 0.5
    alpha = runner.advance(0.25, lambda dt: movement_system(world, dt))

    assert runner.total_ticks == 2
    assert alpha == pytest.approx(0.5)

    drone_pos = world.get_component(drone, Position)
    wall_pos = world.get_component(static_wall, Position)
    assert drone_pos is not None and drone_pos.x == pytest.approx(2.0) and drone_pos.y == pytest.approx(1.0)
    assert wall_pos is not None and wall_pos.x == pytest.approx(50.0)

def test_quadtree_spatial_partitioning_finds_nearby_entities() -> None:
    qt = Quadtree(boundary=Aabb2D(cx=0.0, cy=0.0, half_w=100.0, half_h=100.0), capacity=2)

    qt.insert(SpatialPoint(entity_id=1, x=10.0, y=12.0))
    qt.insert(SpatialPoint(entity_id=2, x=14.0, y=15.0))
    qt.insert(SpatialPoint(entity_id=3, x=-80.0, y=-75.0))
    qt.insert(SpatialPoint(entity_id=4, x=55.0, y=60.0))

    # Търсим само в зоната около (12, 12) с полуразмери (10, 10)
    hits = qt.query_range(Aabb2D(cx=12.0, cy=12.0, half_w=10.0, half_h=10.0))
    hit_ids = sorted(p.entity_id for p in hits)

    assert hit_ids == [1, 2]

def test_client_side_prediction_and_server_reconciliation() -> None:
    client = PredictedPlayerClient(start_x=0.0, start_y=0.0, speed=10.0)

    # Клиентът изпраща 3 последователни команди (seq 1, 2, 3), всяка за dt=0.1s (+1.0 по X)
    client.process_local_input(PlayerInput(seq=1, dx=1.0, dy=0.0, dt=0.1))
    client.process_local_input(PlayerInput(seq=2, dx=1.0, dy=0.0, dt=0.1))
    pos_after_3 = client.process_local_input(PlayerInput(seq=3, dx=1.0, dy=0.0, dt=0.1))
    assert pos_after_3 == pytest.approx((3.0, 0.0))

    # Сървърът потвърждава до seq=1, но с лека корекция (напр. сблъсък/вятър -> x=0.8 вместо 1.0)
    reconciled_pos = client.reconcile_with_server(auth_x=0.8, auth_y=0.0, last_processed_seq=1)

    # Очакваме auth_x (0.8) + преиграни seq=2 (+1.0) и seq=3 (+1.0) = 2.8
    assert reconciled_pos == pytest.approx((2.8, 0.0))
    assert [inp.seq for inp in client.pending_inputs] == [2, 3]
```

---

[⬅️ Предишна](19-00-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-02-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
