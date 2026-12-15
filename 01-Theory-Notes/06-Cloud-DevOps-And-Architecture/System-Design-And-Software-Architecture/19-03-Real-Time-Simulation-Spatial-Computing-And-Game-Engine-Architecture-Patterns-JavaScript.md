[⬅️ Предишна](19-02-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-04-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Java.md)

---

# 🟨 19-03. Real-Time Simulation, Spatial Computing & Game Engine Architecture Patterns — JavaScript / Node.js 20+

**Резюме:** Продукционна имплементация на ключовите шаблони за **симулации в реално време, пространствени изчисления (Spatial Computing) и игрови двигатели** в **JavaScript / Node.js 20+ (ESM)**. Покрива **Entity Component System (ECS)** с колонарно съхранение по тип компонент и чисти системи, **Fixed-Timestep Simulation Loop с Accumulator, Spiral-of-Death защита и State Interpolation**, **2D Quadtree Spatial Partitioning** за $O(\log N)$ заявки за близост/сблъсъци и **Authoritative Multiplayer Networking (Client-Side Prediction & Server Reconciliation)**, продукционни JS/TS инструменти (**`bitecs`**, **`rbush` / `flatbush`**, **`rapier2d` / `matter-js`**, **`colyseus` / `geckos.io`**) и изолирани **`node:test`** тестове.

---

## 1. Entity Component System (ECS) & Fixed-Timestep Loop

Комбинира минималистичен, бърз **ECS World** (съхраняващ компонентите в `Map` колекции по тип за минимален GC натиск и бързи заявки) с **Fixed-Timestep Simulation Loop** (Gaffer on Games pattern):

```javascript
// simulation-patterns.mjs

export class EcsWorld {
  constructor() {
    this.nextEntityId = 1;
    this.stores = new Map();
  }

  createEntity(...components) {
    const entityId = this.nextEntityId++;
    for (const comp of components) {
      this.addComponent(entityId, comp);
    }
    return entityId;
  }

  addComponent(entityId, component) {
    const typeKey = component.type;
    if (!typeKey) {
      throw new Error('Всеки компонент трябва да притежава свойство "type".');
    }
    let store = this.stores.get(typeKey);
    if (!store) {
      store = new Map();
      this.stores.set(typeKey, store);
    }
    store.set(entityId, component);
  }

  getComponent(entityId, typeKey) {
    const store = this.stores.get(typeKey);
    return store ? store.get(entityId) ?? null : null;
  }

  destroyEntity(entityId) {
    for (const store of this.stores.values()) {
      store.delete(entityId);
    }
  }

  query(...typeKeys) {
    if (typeKeys.length === 0) return [];
    const targetStores = typeKeys.map((k) => this.stores.get(k));
    if (targetStores.some((s) => !s)) return [];

    // Стартираме от най-малкия Map за минимален брой проверки
    const smallest = targetStores.reduce((min, cur) => (cur.size  s.has(entityId))) {
        results.push({
          entityId,
          components: targetStores.map((s) => s.get(entityId)),
        });
      }
    }
    return results;
  }
}

export function movementSystem(world, dt) {
  for (const { components: [pos, vel] } of world.query('Position', 'Velocity')) {
    pos.x += vel.vx * dt;
    pos.y += vel.vy * dt;
  }
}

export class FixedTimestepRunner {
  constructor(fixedDt = 1 / 60, maxFrameDt = 0.25) {
    if (fixedDt <= 0 || maxFrameDt <= 0) {
      throw new RangeError('fixedDt и maxFrameDt трябва да са положителни числа.');
    }
    this.fixedDt = fixedDt;
    this.maxFrameDt = maxFrameDt;
    this.accumulator = 0;
    this.totalTicks = 0;
  }

  advance(rawFrameDt, stepFn) {
    const clampedDt = Math.min(Math.max(rawFrameDt, 0), this.maxFrameDt);
    this.accumulator += clampedDt;

    while (this.accumulator >= this.fixedDt) {
      stepFn(this.fixedDt);
      this.accumulator -= this.fixedDt;
      this.totalTicks += 1;
    }

    // Коефициент alpha в [0, 1) за плавна визуална интерполация между тикове
    return this.accumulator / this.fixedDt;
  }
}
```

---

## 2. 2D Quadtree Spatial Partitioning

Пространствен индекс, който разделя 2D равнината рекурсивно на 4 квадранта (`nw`, `ne`, `sw`, `se`) при надвишаване на `capacity` и ускорява пространствените заявки (`queryRange`):

```javascript
export class Aabb2D {
  constructor(cx, cy, halfW, halfH) {
    this.cx = cx;
    this.cy = cy;
    this.halfW = halfW;
    this.halfH = halfH;
  }

  contains(point) {
    return (
      point.x >= this.cx - this.halfW &&
      point.x <= this.cx + this.halfW &&
      point.y >= this.cy - this.halfH &&
      point.y <= this.cy + this.halfH
    );
  }

  intersects(other) {
    return !(
      other.cx - other.halfW > this.cx + this.halfW ||
      other.cx + other.halfW < this.cx - this.halfW ||
      other.cy - other.halfH > this.cy + this.halfH ||
      other.cy + other.halfH < this.cy - this.halfH
    );
  }
}

export class Quadtree {
  constructor(boundary, capacity = 4, maxDepth = 8, depth = 0) {
    this.boundary = boundary;
    this.capacity = capacity;
    this.maxDepth = maxDepth;
    this.depth = depth;
    this.points = [];
    this.divided = false;
    this.nw = null;
    this.ne = null;
    this.sw = null;
    this.se = null;
  }

  subdivide() {
    const hw = this.boundary.halfW / 2;
    const hh = this.boundary.halfH / 2;
    const { cx, cy } = this.boundary;
    const nextDepth = this.depth + 1;

    this.nw = new Quadtree(new Aabb2D(cx - hw, cy + hh, hw, hh), this.capacity, this.maxDepth, nextDepth);
    this.ne = new Quadtree(new Aabb2D(cx + hw, cy + hh, hw, hh), this.capacity, this.maxDepth, nextDepth);
    this.sw = new Quadtree(new Aabb2D(cx - hw, cy - hh, hw, hh), this.capacity, this.maxDepth, nextDepth);
    this.se = new Quadtree(new Aabb2D(cx + hw, cy - hh, hw, hh), this.capacity, this.maxDepth, nextDepth);
    this.divided = true;
  }

  insert(point) {
    if (!this.boundary.contains(point)) {
      return false;
    }

    if (this.points.length < this.capacity || this.depth >= this.maxDepth) {
      this.points.push(point);
      return true;
    }

    if (!this.divided) {
      this.subdivide();
    }

    return (
      this.nw.insert(point) ||
      this.ne.insert(point) ||
      this.sw.insert(point) ||
      this.se.insert(point)
    );
  }

  queryRange(rangeBox, found = []) {
    if (!this.boundary.intersects(rangeBox)) {
      return found;
    }

    for (const p of this.points) {
      if (rangeBox.contains(p)) {
        found.push(p);
      }
    }

    if (this.divided) {
      this.nw.queryRange(rangeBox, found);
      this.ne.queryRange(rangeBox, found);
      this.sw.queryRange(rangeBox, found);
      this.se.queryRange(rangeBox, found);
    }

    return found;
  }
}
```

---

## 3. Client-Side Prediction & Server Reconciliation

Реализира **Authoritative Multiplayer** модела: клиентът прилага команди мигновено локално, пази буфер с непотвърдените команди и при получаване на сървърен снапшот преиграва само по-новите команди:

```javascript
export class PredictedPlayerClient {
  constructor(startX = 0, startY = 0, speed = 10) {
    this.x = startX;
    this.y = startY;
    this.speed = speed;
    this.pendingInputs = [];
  }

  #applyInput(input) {
    this.x += input.dx * this.speed * input.dt;
    this.y += input.dy * this.speed * input.dt;
  }

  processLocalInput(input) {
    this.#applyInput(input);
    this.pendingInputs.push(input);
    return { x: this.x, y: this.y };
  }

  reconcileWithServer(authX, authY, lastProcessedSeq) {
    // 1. Приемаме авторитетната позиция от сървъра
    this.x = authX;
    this.y = authY;

    // 2. Изчистваме вече потвърдените команди от сървъра
    this.pendingInputs = this.pendingInputs.filter((inp) => inp.seq > lastProcessedSeq);

    // 3. Преиграваме (replay) всички останали непотвърдени команди отгоре
    for (const inp of this.pendingInputs) {
      this.#applyInput(inp);
    }

    return { x: this.x, y: this.y };
  }
}
```

---

## 4. Продукционни Инструменти в JavaScript / Node.js Екосистемата

* **`bitecs`:** Ултрабърз Data-Oriented ECS фреймуърк, базиран на `TypedArray` (`Float32Array`, `Uint32Array`) и SoA (Structure of Arrays) архитектура с нулев GC overhead.
* **`flatbush` / `rbush`:** Високопроизводителни 2D/3D R-Tree пространствени индекси за браузър и Node.js (използвани в Mapbox/Deck.gl за милиони пространствени точки).
* **`@dimforge/rapier2d` / `rapier3d`:** Детерминистичен физичен двигател на Rust, компилиран до WebAssembly (WASM), с фиксирани стъпки и snapshot сериализация.
* **`colyseus` / `geckos.io`:** Авторитетни мултиплейър сървъри за Node.js с бинарна диференциална синхронизация на състоянието (Schema Delta Encoding) и WebRTC UDP канали.

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import {
  EcsWorld,
  movementSystem,
  FixedTimestepRunner,
  Aabb2D,
  Quadtree,
  PredictedPlayerClient,
} from './simulation-patterns.mjs';

describe('Real-Time Simulation & Spatial Computing Patterns', () => {
  it('изпълнява детерминистични фиксирани тикове върху ECS същности', () => {
    const world = new EcsWorld();
    const drone = world.createEntity(
      { type: 'Position', x: 0, y: 0 },
      { type: 'Velocity', vx: 10, vy: 5 },
      { type: 'Health', current: 100, max: 100 },
    );
    const staticWall = world.createEntity({ type: 'Position', x: 50, y: 50 });

    const runner = new FixedTimestepRunner(0.1, 0.5);

    // 0.25s -> 2 тика по 0.1s и остатък alpha = 0.5
    const alpha = runner.advance(0.25, (dt) => movementSystem(world, dt));

    assert.equal(runner.totalTicks, 2);
    assert.ok(Math.abs(alpha - 0.5) < 1e-9);

    const dronePos = world.getComponent(drone, 'Position');
    const wallPos = world.getComponent(staticWall, 'Position');
    assert.ok(Math.abs(dronePos.x - 2.0) < 1e-9);
    assert.ok(Math.abs(dronePos.y - 1.0) < 1e-9);
    assert.equal(wallPos.x, 50);
  });

  it('намира бързо само обектите в зададената пространствена зона чрез Quadtree', () => {
    const qt = new Quadtree(new Aabb2D(0, 0, 100, 100), 2);

    qt.insert({ entityId: 1, x: 10, y: 12 });
    qt.insert({ entityId: 2, x: 14, y: 15 });
    qt.insert({ entityId: 3, x: -80, y: -75 });
    qt.insert({ entityId: 4, x: 55, y: 60 });

    const hits = qt.queryRange(new Aabb2D(12, 12, 10, 10));
    const hitIds = hits.map((p) => p.entityId).sort((a, b) => a - b);

    assert.deepEqual(hitIds, [1, 2]);
  });

  it('извършва Client-Side Prediction и преиграва непотвърдени команди при Reconciliation', () => {
    const client = new PredictedPlayerClient(0, 0, 10);

    client.processLocalInput({ seq: 1, dx: 1, dy: 0, dt: 0.1 });
    client.processLocalInput({ seq: 2, dx: 1, dy: 0, dt: 0.1 });
    const posAfter3 = client.processLocalInput({ seq: 3, dx: 1, dy: 0, dt: 0.1 });
    assert.ok(Math.abs(posAfter3.x - 3.0) < 1e-9);

    // Сървърът потвърждава до seq=1 с корекция (authX = 0.8 вместо 1.0)
    const reconciled = client.reconcileWithServer(0.8, 0, 1);

    // Очакваме 0.8 + seq=2 (+1.0) + seq=3 (+1.0) = 2.8
    assert.ok(Math.abs(reconciled.x - 2.8) < 1e-9);
    assert.deepEqual(
      client.pendingInputs.map((i) => i.seq),
,
    );
  });
});
```

---

[⬅️ Предишна](19-02-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-04-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
