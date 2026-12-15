[⬅️ Предишна](19-03-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-00-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns.md)

---

# ☕ 19-04. Real-Time Simulation, Spatial Computing & Game Engine Architecture Patterns — Java 21+

**Резюме:** Продукционна имплементация на ключовите шаблони за **симулации в реално време, пространствени изчисления (Spatial Computing) и игрови двигатели** в **Java 21+**. Покрива **Entity Component System (ECS)** с типово-безопасни компонентни хранилища и чисти системи, **Fixed-Timestep Simulation Loop с Accumulator, Spiral-of-Death защита и State Interpolation**, **2D Quadtree Spatial Partitioning** за $O(\log N)$ пространствени заявки и **Authoritative Multiplayer Networking (Client-Side Prediction & Server Reconciliation)**, продукционни Java инструменти (**artemis-odb / Ashley (libGDX)**, **JTS Topology Suite**, **jMonkeyEngine / Dyn4j**, **Netty UDP / Aeron**) и изолирани **JUnit 5** тестове.

---

## 1. Entity Component System (ECS) & Fixed-Timestep Loop

Комбинира типово-безопасен **ECS World** (съхраняващ компонентите в колонарни `Map` таблици по клас за бързи заявки върху съвпадащи същности) с **Fixed-Timestep Simulation Loop** (Gaffer on Games pattern):

```java
package bg.devlibrary.simulation.patterns;

import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.function.DoubleConsumer;

public final class EcsSimulationEngine {

    public record Position(double x, double y) {}
    public record Velocity(double vx, double vy) {}
    public record Health(int current, int maximum) {}
    public record EntityPair<T1, T2>(int entityId, T1 first, T2 second) {}

    public static final class EcsWorld {
        private int nextEntityId = 1;
        private final Map<Class<?>, Map<Integer, Object>> stores = new HashMap<>();

        public int createEntity(Object... components) {
            int entityId = nextEntityId++;
            for (Object comp : components) {
                addComponent(entityId, comp);
            }
            return entityId;
        }

        public <T> void addComponent(int entityId, T component) {
            stores.computeIfAbsent(component.getClass(), k -> new HashMap<>())
                  .put(entityId, component);
        }

        public <T> Optional<T> getComponent(int entityId, Class<T> type) {
            Map<Integer, Object> store = stores.get(type);
            if (store == null) {
                return Optional.empty();
            }
            return Optional.ofNullable(type.cast(store.get(entityId)));
        }

        public void destroyEntity(int entityId) {
            for (Map<Integer, Object> store : stores.values()) {
                store.remove(entityId);
            }
        }

        public <T1, T2> List<EntityPair<T1, T2>> query(Class<T1> type1, Class<T2> type2) {
            Map<Integer, Object> store1 = stores.get(type1);
            Map<Integer, Object> store2 = stores.get(type2);
            if (store1 == null || store2 == null) {
                return List.of();
            }

            List<EntityPair<T1, T2>> matches = new ArrayList<>();
            Map<Integer, Object> smaller = store1.size() (entityId, type1.cast(c1), type2.cast(c2)));
                }
            }
            return matches;
        }
    }

    public static void movementSystem(EcsWorld world, double dt) {
        for (EntityPair<Position, Velocity> pair : world.query(Position.class, Velocity.class)) {
            Position p = pair.first();
            Velocity v = pair.second();
            world.addComponent(pair.entityId(), new Position(p.x() + v.vx() * dt, p.y() + v.vy() * dt));
        }
    }

    public static final class FixedTimestepRunner {
        private final double fixedDt;
        private final double maxFrameDt;
        private double accumulator = 0.0;
        private int totalTicks = 0;

        public FixedTimestepRunner(double fixedDt, double maxFrameDt) {
            if (fixedDt <= 0.0 || maxFrameDt <= 0.0) {
                throw new IllegalArgumentException("fixedDt и maxFrameDt трябва да са положителни.");
            }
            this.fixedDt = fixedDt;
            this.maxFrameDt = maxFrameDt;
        }

        public int totalTicks() {
            return totalTicks;
        }

        public double advance(double rawFrameDt, DoubleConsumer stepFn) {
            double clampedDt = Math.min(Math.max(rawFrameDt, 0.0), maxFrameDt);
            accumulator += clampedDt;

            while (accumulator >= fixedDt) {
                stepFn.accept(fixedDt);
                accumulator -= fixedDt;
                totalTicks++;
            }

            // Коефициент alpha в [0.0, 1.0) за визуална интерполация между тикове
            return accumulator / fixedDt;
        }
    }
}
```

---

## 2. 2D Quadtree Spatial Partitioning

Пространствен индекс, който разделя 2D равнината рекурсивно на 4 квадранта (`nw`, `ne`, `sw`, `se`) при надвишаване на `capacity` и ускорява пространствените заявки (`queryRange`):

```java
package bg.devlibrary.simulation.patterns;

import java.util.ArrayList;
import java.util.List;

public final class SpatialQuadtree {

    public record SpatialPoint(int entityId, double x, double y) {}

    public record Aabb2D(double cx, double cy, double halfW, double halfH) {
        public boolean contains(SpatialPoint p) {
            return p.x() >= cx - halfW && p.x() <= cx + halfW
                && p.y() >= cy - halfH && p.y() <= cy + halfH;
        }

        public boolean intersects(Aabb2D other) {
            return !(other.cx - other.halfW > cx + halfW
                  || other.cx + other.halfW < cx - halfW
                  || other.cy - other.halfH > cy + halfH
                  || other.cy + other.halfH < cy - halfH);
        }
    }

    public static final class Quadtree {
        private final Aabb2D boundary;
        private final int capacity;
        private final int maxDepth;
        private final int depth;
        private final List<SpatialPoint> points = new ArrayList<>();

        private boolean divided = false;
        private Quadtree nw;
        private Quadtree ne;
        private Quadtree sw;
        private Quadtree se;

        public Quadtree(Aabb2D boundary, int capacity, int maxDepth) {
            this(boundary, capacity, maxDepth, 0);
        }

        private Quadtree(Aabb2D boundary, int capacity, int maxDepth, int depth) {
            this.boundary = boundary;
            this.capacity = capacity;
            this.maxDepth = maxDepth;
            this.depth = depth;
        }

        public boolean insert(SpatialPoint point) {
            if (!boundary.contains(point)) {
                return false;
            }

            if (points.size() < capacity || depth >= maxDepth) {
                points.add(point);
                return true;
            }

            if (!divided) {
                subdivide();
            }

            return nw.insert(point) || ne.insert(point) || sw.insert(point) || se.insert(point);
        }

        public List<SpatialPoint> queryRange(Aabb2D rangeBox) {
            List<SpatialPoint> found = new ArrayList<>();
            queryRangeInternal(rangeBox, found);
            return found;
        }

        private void queryRangeInternal(Aabb2D rangeBox, List<SpatialPoint> found) {
            if (!boundary.intersects(rangeBox)) {
                return;
            }

            for (SpatialPoint p : points) {
                if (rangeBox.contains(p)) {
                    found.add(p);
                }
            }

            if (divided) {
                nw.queryRangeInternal(rangeBox, found);
                ne.queryRangeInternal(rangeBox, found);
                sw.queryRangeInternal(rangeBox, found);
                se.queryRangeInternal(rangeBox, found);
            }
        }

        private void subdivide() {
            double hw = boundary.halfW() / 2.0;
            double hh = boundary.halfH() / 2.0;
            double cx = boundary.cx();
            double cy = boundary.cy();
            int nextDepth = depth + 1;

            nw = new Quadtree(new Aabb2D(cx - hw, cy + hh, hw, hh), capacity, maxDepth, nextDepth);
            ne = new Quadtree(new Aabb2D(cx + hw, cy + hh, hw, hh), capacity, maxDepth, nextDepth);
            sw = new Quadtree(new Aabb2D(cx - hw, cy - hh, hw, hh), capacity, maxDepth, nextDepth);
            se = new Quadtree(new Aabb2D(cx + hw, cy - hh, hw, hh), capacity, maxDepth, nextDepth);
            divided = true;
        }
    }
}
```

---

## 3. Client-Side Prediction & Server Reconciliation

Реализира **Authoritative Multiplayer** модела: клиентът прилага команди мигновено локално, пази буфер с непотвърдените команди и при получаване на сървърен снапшот преиграва само по-новите команди:

```java
package bg.devlibrary.simulation.patterns;

import java.util.ArrayList;
import java.util.List;

public final class AuthoritativePrediction {

    public record PlayerInput(int seq, double dx, double dy, double dt) {}
    public record Vec2(double x, double y) {}

    public static final class PredictedPlayerClient {
        private double x;
        private double y;
        private final double speed;
        private final List<PlayerInput> pendingInputs = new ArrayList<>();

        public PredictedPlayerClient(double startX, double startY, double speed) {
            this.x = startX;
            this.y = startY;
            this.speed = speed;
        }

        public List<PlayerInput> pendingInputs() {
            return List.copyOf(pendingInputs);
        }

        public Vec2 processLocalInput(PlayerInput input) {
            applyInput(input);
            pendingInputs.add(input);
            return new Vec2(x, y);
        }

        public Vec2 reconcileWithServer(double authX, double authY, int lastProcessedSeq) {
            // 1. Приемаме авторитетната позиция от сървъра
            this.x = authX;
            this.y = authY;

            // 2. Изчистваме вече потвърдените команди от сървъра
            pendingInputs.removeIf(inp -> inp.seq() <= lastProcessedSeq);

            // 3. Преиграваме (replay) всички останали непотвърдени команди отгоре
            for (PlayerInput inp : pendingInputs) {
                applyInput(inp);
            }

            return new Vec2(x, y);
        }

        private void applyInput(PlayerInput input) {
            this.x += input.dx() * speed * input.dt();
            this.y += input.dy() * speed * input.dt();
        }
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **artemis-odb / Ashley (libGDX):** Високопроизводителни ECS (Entity Component System) фреймуърци за JVM с bytecode weaving и zero-allocation компонентни пулове.
* **JTS Topology Suite (`org.locationtech.jts`):** Индустриалният стандарт за пространствени индекси (`Quadtree`, `STRtree` R-Tree) и 2D/3D геометрични изчисления в Java.
* **Dyn4j & jMonkeyEngine:** Детерминистични 2D/3D физични и симулационни двигатели на чиста Java с поддръжка на фиксиран времеви цикъл и raycasting.
* **Aeron / Netty UDP:** Ултра-нисколатентни мрежови транспортен слой за авторитетни мултиплейър сървъри и финансови/телеметрични симулации.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package bg.devlibrary.simulation.patterns;

import bg.devlibrary.simulation.patterns.AuthoritativePrediction.PlayerInput;
import bg.devlibrary.simulation.patterns.AuthoritativePrediction.PredictedPlayerClient;
import bg.devlibrary.simulation.patterns.AuthoritativePrediction.Vec2;
import bg.devlibrary.simulation.patterns.EcsSimulationEngine.EcsWorld;
import bg.devlibrary.simulation.patterns.EcsSimulationEngine.FixedTimestepRunner;
import bg.devlibrary.simulation.patterns.EcsSimulationEngine.Health;
import bg.devlibrary.simulation.patterns.EcsSimulationEngine.Position;
import bg.devlibrary.simulation.patterns.EcsSimulationEngine.Velocity;
import bg.devlibrary.simulation.patterns.SpatialQuadtree.Aabb2D;
import bg.devlibrary.simulation.patterns.SpatialQuadtree.Quadtree;
import bg.devlibrary.simulation.patterns.SpatialQuadtree.SpatialPoint;
import org.junit.jupiter.api.Test;

import java.util.List;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

class SimulationSpatialPatternsTest {

    @Test
    void ecsWorldAndFixedTimestepRunnerAdvanceDeterministically() {
        EcsWorld world = new EcsWorld();
        int drone = world.createEntity(
            new Position(0.0, 0.0),
            new Velocity(10.0, 5.0),
            new Health(100, 100)
        );
        int staticWall = world.createEntity(new Position(50.0, 50.0)); // Няма Velocity -> игнорира се

        FixedTimestepRunner runner = new FixedTimestepRunner(0.1, 0.5);

        // Подаваме 0.25s -> изпълнява 2 тика по 0.1s и оставя alpha = 0.5
        double alpha = runner.advance(0.25, dt -> EcsSimulationEngine.movementSystem(world, dt));

        assertEquals(2, runner.totalTicks());
        assertEquals(0.5, alpha, 1e-6);

        Position dronePos = world.getComponent(drone, Position.class).orElseThrow();
        Position wallPos = world.getComponent(staticWall, Position.class).orElseThrow();

        assertEquals(2.0, dronePos.x(), 1e-6);
        assertEquals(1.0, dronePos.y(), 1e-6);
        assertEquals(50.0, wallPos.x(), 1e-6);
    }

    @Test
    void quadtreeFindsOnlyEntitiesWithinQueryRange() {
        Quadtree qt = new Quadtree(new Aabb2D(0.0, 0.0, 100.0, 100.0), 2, 8);

        assertTrue(qt.insert(new SpatialPoint(1, 10.0, 12.0)));
        assertTrue(qt.insert(new SpatialPoint(2, 14.0, 15.0)));
        assertTrue(qt.insert(new SpatialPoint(3, -80.0, -75.0)));
        assertTrue(qt.insert(new SpatialPoint(4, 55.0, 60.0)));

        List<SpatialPoint> hits = qt.queryRange(new Aabb2D(12.0, 12.0, 10.0, 10.0));
        List<Integer> hitIds = hits.stream().map(SpatialPoint::entityId).sorted().toList();

        assertEquals(List.of(1, 2), hitIds);
    }

    @Test
    void clientSidePredictionReconcilesWithAuthoritativeServerSnapshot() {
        PredictedPlayerClient client = new PredictedPlayerClient(0.0, 0.0, 10.0);

        client.processLocalInput(new PlayerInput(1, 1.0, 0.0, 0.1));
        client.processLocalInput(new PlayerInput(2, 1.0, 0.0, 0.1));
        Vec2 posAfter3 = client.processLocalInput(new PlayerInput(3, 1.0, 0.0, 0.1));
        assertEquals(3.0, posAfter3.x(), 1e-6);

        // Сървърът потвърждава до seq=1 с корекция (authX = 0.8 вместо 1.0)
        Vec2 reconciled = client.reconcileWithServer(0.8, 0.0, 1);

        // Очакваме authX (0.8) + преиграни seq=2 (+1.0) + seq=3 (+1.0) = 2.8
        assertEquals(2.8, reconciled.x(), 1e-6);
        assertEquals(List.of(2, 3), client.pendingInputs().stream().map(PlayerInput::seq).toList());
    }
}
```

---

[⬅️ Предишна](19-03-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-00-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

