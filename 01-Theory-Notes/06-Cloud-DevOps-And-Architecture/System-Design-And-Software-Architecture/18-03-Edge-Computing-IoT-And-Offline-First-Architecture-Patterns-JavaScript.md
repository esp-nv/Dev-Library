[⬅️ Предишна](18-02-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-04-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Java.md)

---

# 🟨 18-03. Edge Computing, IoT & Offline-First Architecture Patterns — JavaScript / Node.js 20+

**Резюме:** Продукционна имплементация на ключовите шаблони за **Edge Computing, IoT и Offline-First системи** в **Node.js 20+ (ESM)**. Покрива **Hybrid Logical Clock (HLC)** за причинно-следствена наредба без зависимост от синхронизирани часовници, **State-Based CRDTs (G-Counter, LWW-Register и Add-Wins OR-Set)** за автоматично сливане на офлайн промени без конфликти, **Bounded Edge Store-and-Forward Outbox Buffer** с приоритетно запазване при запълване и **Device Shadow (Digital Twin) Delta Engine**, продукционни JavaScript/Node.js инструменти (**`mqtt` (MQTT.js)**, **Yjs / Automerge**, **RxDB / PowerSync / SQLite**, **AWS IoT Device SDK v2**) и изолирани **`node:test`** тестове.

---

## 1. Hybrid Logical Clock (HLC) & State-Based CRDTs

Комбинира **Hybrid Logical Clock** `{ physicalMs, logical, nodeId }` за детерминистично подреждане на събития между офлайн възли и три фундаментални CRDT структури (**G-Counter**, **LWW-Register**, **OR-Set**):

```javascript
import crypto from "node:crypto";

export function compareHlc(a, b) {
  if (a.physicalMs !== b.physicalMs) {
    return a.physicalMs - b.physicalMs;
  }
  if (a.logical !== b.logical) {
    return a.logical - b.logical;
  }
  if (a.nodeId < b.nodeId) return -1;
  if (a.nodeId > b.nodeId) return 1;
  return 0;
}

export class HybridLogicalClock {
  constructor(nodeId) {
    if (!nodeId) {
      throw new Error("nodeId не може да е празен.");
    }
    this.nodeId = nodeId;
    this.lastPhysicalMs = 0;
    this.logical = 0;
  }

  now(currentWallMs) {
    if (currentWallMs > this.lastPhysicalMs) {
      this.lastPhysicalMs = currentWallMs;
      this.logical = 0;
    } else {
      this.logical += 1;
    }
    return {
      physicalMs: this.lastPhysicalMs,
      logical: this.logical,
      nodeId: this.nodeId,
    };
  }

  update(remote, currentWallMs) {
    const maxPt = Math.max(this.lastPhysicalMs, remote.physicalMs, currentWallMs);

    if (maxPt === this.lastPhysicalMs && maxPt === remote.physicalMs) {
      this.logical = Math.max(this.logical, remote.logical) + 1;
    } else if (maxPt === this.lastPhysicalMs) {
      this.logical += 1;
    } else if (maxPt === remote.physicalMs) {
      this.logical = remote.logical + 1;
    } else {
      this.logical = 0;
    }

    this.lastPhysicalMs = maxPt;
    return {
      physicalMs: this.lastPhysicalMs,
      logical: this.logical,
      nodeId: this.nodeId,
    };
  }
}

export class GCounter {
  constructor(counts = {}) {
    this.counts = new Map(Object.entries(counts));
  }

  increment(nodeId, amount = 1) {
    if (amount < 0) {
      throw new Error("G-Counter поддържа само неотрицателно нарастване.");
    }
    this.counts.set(nodeId, (this.counts.get(nodeId) ?? 0) + amount);
  }

  get value() {
    let total = 0;
    for (const v of this.counts.values()) {
      total += v;
    }
    return total;
  }

  merge(other) {
    const merged = new GCounter();
    const allNodes = new Set([...this.counts.keys(), ...other.counts.keys()]);
    for (const node of allNodes) {
      merged.counts.set(
        node,
        Math.max(this.counts.get(node) ?? 0, other.counts.get(node) ?? 0)
      );
    }
    return merged;
  }
}

export class LwwRegister {
  constructor(value, timestamp) {
    this.value = value;
    this.timestamp = timestamp;
  }

  write(newValue, newTimestamp) {
    return compareHlc(newTimestamp, this.timestamp) > 0
      ? new LwwRegister(newValue, newTimestamp)
      : this;
  }

  merge(other) {
    return compareHlc(other.timestamp, this.timestamp) > 0 ? other : this;
  }
}

export class OrSet {
  constructor() {
    this.adds = new Map(); // element -> Set<tag>
    this.removes = new Set(); // Set<tag>
  }

  add(element) {
    const tag = crypto.randomUUID();
    if (!this.adds.has(element)) {
      this.adds.set(element, new Set());
    }
    this.adds.get(element).add(tag);
    return tag;
  }

  remove(element) {
    const observedTags = this.adds.get(element);
    if (observedTags) {
      for (const tag of observedTags) {
        this.removes.add(tag);
      }
    }
  }

  elements() {
    const result = new Set();
    for (const [element, tags] of this.adds.entries()) {
      for (const tag of tags) {
        if (!this.removes.has(tag)) {
          result.add(element);
          break;
        }
      }
    }
    return result;
  }

  merge(other) {
    const merged = new OrSet();
    for (const tag of this.removes) merged.removes.add(tag);
    for (const tag of other.removes) merged.removes.add(tag);

    const allElements = new Set([...this.adds.keys(), ...other.adds.keys()]);
    for (const element of allElements) {
      const combined = new Set([
        ...(this.adds.get(element) ?? []),
        ...(other.adds.get(element) ?? []),
      ]);
      for (const tag of merged.removes) {
        combined.delete(tag);
      }
      if (combined.size > 0) {
        merged.adds.set(element, combined);
      }
    }
    return merged;
  }
}
```

---

## 2. Bounded Edge Store-and-Forward Outbox Buffer

Осигурява локално буфериране на телеметрия и команди при загуба на мрежова свързаност с фиксиран капацитет (`maxItems`), приоритетно изхвърляне на най-старите нископриоритетни съобщения (`priority === 0`) и идемпотентно източване (drain) при възстановяване на връзката:

```javascript
export class BoundedStoreAndForwardBuffer {
  constructor(maxItems) {
    if (maxItems <= 0) {
      throw new Error("maxItems трябва да е положително число.");
    }
    this.maxItems = maxItems;
    this.queue = [];
    this.droppedCount = 0;
  }

  enqueue(message) {
    if (this.queue.length >= this.maxItems) {
      // Първо освобождаваме място от най-старото нископриоритетно съобщение (priority === 0)
      const lowPriorityIdx = this.queue.findIndex((m) => (m.priority ?? 1) === 0);
      if (lowPriorityIdx >= 0) {
        this.queue.splice(lowPriorityIdx, 1);
      } else {
        this.queue.shift(); // Всички са критични -> FIFO ring-buffer поведение
      }
      this.droppedCount += 1;
    }

    this.queue.push(message);
  }

  peekBatch(batchSize) {
    return this.queue.slice(0, batchSize);
  }

  ackBatch(ackedIds) {
    const idSet = ackedIds instanceof Set ? ackedIds : new Set(ackedIds);
    const before = this.queue.length;
    this.queue = this.queue.filter((m) => !idSet.has(m.messageId));
    return before - this.queue.length;
  }

  get size() {
    return this.queue.length;
  }
}
```

---

## 3. Device Shadow (Digital Twin) Delta Engine

Синхронизира желаното състояние от облака (`desired`) и докладваното състояние от устройството (`reported`), като изчислява минималния `delta` пакет при повторно свързване:

```javascript
export class DeviceShadow {
  constructor(deviceId) {
    this.deviceId = deviceId;
    this.desired = {};
    this.reported = {};
    this.version = 0;
  }

  updateDesired(patch) {
    Object.assign(this.desired, patch);
    this.version += 1;
    return this.computeDelta();
  }

  updateReported(patch) {
    Object.assign(this.reported, patch);
    this.version += 1;
    return this.computeDelta();
  }

  computeDelta() {
    const delta = {};
    for (const [key, desiredVal] of Object.entries(this.desired)) {
      if (!(key in this.reported) || this.reported[key] !== desiredVal) {
        delta[key] = desiredVal;
      }
    }
    return delta;
  }
}
```

---

## 4. Продукционни Инструменти в JavaScript / Node.js Екосистемата

* **`mqtt` (MQTT.js):** Водещата JavaScript библиотека за MQTT 3.1.1 и 5.0 в Node.js и браузъри с поддръжка за QoS 0/1/2, персистентни сесии (`clean: false`), Last Will and Testament и mTLS.
* **Yjs (`yjs`) & Automerge (`@automerge/automerge`):** Продукционни CRDT библиотеки за локална синхронизация и конфликт-свободно сливане на сложни JSON документи и списъци в браузъри (IndexedDB) и Node.js Edge възли.
* **PowerSync / RxDB + SQLite (`node:sqlite` / `better-sqlite3`):** Пълноценни Offline-First Sync Engines с локална SQL база данни, реактивни заявки и автоматична фонова синхронизация с PostgreSQL/MongoDB.
* **AWS IoT Device SDK v2 (`aws-iot-device-sdk-v2`) & Azure IoT Device SDK (`azure-iot-device`):** Официални SDK пакети за сигурна MQTT/WebSocket комуникация с облака, Device Shadows и OTA актуализации.

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from "node:test";
import assert from "node:assert/strict";

describe("Edge Computing, IoT & Offline-First Architecture Patterns", () => {
  it("HLC and CRDTs merge concurrent offline updates deterministically", () => {
    const clockEdge1 = new HybridLogicalClock("edge-1");
    const clockEdge2 = new HybridLogicalClock("edge-2");

    // 1. LWW-Register: edge-2 записва по-късно (по HLC), сливането е комутативно
    const ts1 = clockEdge1.now(1_000);
    const ts2 = clockEdge2.now(1_005);

    const regA = new LwwRegister("STANDBY", ts1);
    const regB = new LwwRegister("ACTIVE", ts2);

    assert.equal(regA.merge(regB).value, "ACTIVE");
    assert.equal(regB.merge(regA).value, "ACTIVE");

    // 2. G-Counter: независимо броене на две офлайн устройства
    const c1 = new GCounter();
    c1.increment("edge-1", 4);
    const c2 = new GCounter();
    c2.increment("edge-2", 7);

    const mergedCounter = c1.merge(c2);
    assert.equal(mergedCounter.value, 11);
    assert.equal(mergedCounter.merge(c2).value, 11); // Идемпотентност

    // 3. OR-Set (Add-Wins): edge-1 трие стария елемент, edge-2 го добавя наново офлайн
    const set1 = new OrSet();
    set1.add("sensor-temp-01");
    const set2 = set1.merge(new OrSet());

    set1.remove("sensor-temp-01");
    set2.add("sensor-temp-01");

    const finalSet = set1.merge(set2);
    assert.ok(finalSet.elements().has("sensor-temp-01"));
  });

  it("BoundedStoreAndForwardBuffer prioritizes critical messages on overflow", () => {
    const buf = new BoundedStoreAndForwardBuffer(3);

    buf.enqueue({ messageId: "m-1", topic: "telemetry/temp", payload: { c: 22.1 }, priority: 0 });
    buf.enqueue({ messageId: "m-2", topic: "alarms/overheat", payload: { c: 95.0 }, priority: 1 });
    buf.enqueue({ messageId: "m-3", topic: "telemetry/temp", payload: { c: 22.3 }, priority: 0 });

    // При 4-то съобщение буферът е пълен -> изхвърля "m-1" (priority 0), запазвайки алармата "m-2"
    buf.enqueue({ messageId: "m-4", topic: "telemetry/temp", payload: { c: 22.5 }, priority: 0 });

    assert.equal(buf.size, 3);
    assert.equal(buf.droppedCount, 1);
    assert.deepEqual(
      buf.peekBatch(10).map((m) => m.messageId),
      ["m-2", "m-3", "m-4"]
    );

    // Потвърждаване (ACK) след възстановяване на връзката
    const acked = buf.ackBatch(["m-2", "m-3"]);
    assert.equal(acked, 2);
    assert.deepEqual(
      buf.peekBatch(10).map((m) => m.messageId),
      ["m-4"]
    );
  });

  it("DeviceShadow computes and clears delta accurately", () => {
    const shadow = new DeviceShadow("hvac-room-101");

    const delta = shadow.updateDesired({ targetTemp: 21.5, fanMode: "AUTO" });
    assert.deepEqual(delta, { targetTemp: 21.5, fanMode: "AUTO" });

    const remaining = shadow.updateReported({ targetTemp: 21.5, fanMode: "AUTO" });
    assert.deepEqual(remaining, {});
  });
});
```

---

[⬅️ Предишна](18-02-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-04-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
