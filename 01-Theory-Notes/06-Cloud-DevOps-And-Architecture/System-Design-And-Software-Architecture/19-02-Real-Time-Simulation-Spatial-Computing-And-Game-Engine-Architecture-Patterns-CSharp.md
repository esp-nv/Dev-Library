[⬅️ Предишна](19-01-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-03-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-JavaScript.md)

---

# 🔷 19-02. Real-Time Simulation, Spatial Computing & Game Engine Architecture Patterns — C# / .NET 8+

**Резюме:** Продукционна имплементация на ключовите шаблони за **симулации в реално време, пространствени изчисления (Spatial Computing) и игрови двигатели** в **C# / .NET 8+**. Покрива **Entity Component System (ECS)** с value-type компоненти (`struct`) и zero-allocation компонентни хранилища без boxing, **Fixed-Timestep Simulation Loop с Accumulator, Spiral-of-Death защита и State Interpolation**, **2D Quadtree Spatial Partitioning** за \(O(\log N)\) пространствени заявки и **Authoritative Multiplayer Networking (Client-Side Prediction & Server Reconciliation)**, продукционни .NET инструменти (**Arch / DefaultEcs**, **Unity DOTS (Entities + Burst Compiler)**, **NetTopologySuite**, **LiteNetLib / MagicOnion**) и изолирани **xUnit** тестове.

---

## 1. Entity Component System (ECS) & Fixed-Timestep Loop

Комбинира типово-безопасен **ECS World** (съхраняващ компонентите в генерични речници без boxing на `struct` стойности) с **Fixed-Timestep Simulation Loop** (Gaffer on Games pattern):

```csharp
namespace DevLibrary.Simulation.Patterns;

public record struct Position(double X, double Y);
public record struct Velocity(double Vx, double Vy);
public record struct Health(int Current, int Maximum);

public interface IComponentStore
{
    void Remove(int entityId);
    bool Contains(int entityId);
    int Count { get; }
    IEnumerable<int> Entities { get; }
}

public sealed class ComponentStore<T> : IComponentStore where T : struct
{
    private readonly Dictionary<int, T> _data = new();

    public int Count => _data.Count;
    public IEnumerable<int> Entities => _data.Keys;

    public void Set(int entityId, in T component) => _data[entityId] = component;
    public bool Contains(int entityId) => _data.ContainsKey(entityId);
    public void Remove(int entityId) => _data.Remove(entityId);

    public bool TryGet(int entityId, out T component) => _data.TryGetValue(entityId, out component);
}

public sealed class EcsWorld
{
    private int _nextEntityId = 1;
    private readonly Dictionary<Type, IComponentStore> _stores = new();

    public int CreateEntity() => _nextEntityId++;

    public void AddComponent<T>(int entityId, in T component) where T : struct =>
        GetOrCreateStore<T>().Set(entityId, in component);

    public bool TryGetComponent<T>(int entityId, out T component) where T : struct
    {
        if (_stores.TryGetValue(typeof(T), out var store))
            return ((ComponentStore<T>)store).TryGet(entityId, out component);

        component = default;
        return false;
    }

    public void DestroyEntity(int entityId)
    {
        foreach (var store in _stores.Values)
            store.Remove(entityId);
    }

    public IEnumerable<(int EntityId, T1 Comp1, T2 Comp2)> Query<T1, T2>()
        where T1 : struct
        where T2 : struct
    {
        if (!_stores.TryGetValue(typeof(T1), out var raw1) || !_stores.TryGetValue(typeof(T2), out var raw2))
            yield break;

        var store1 = (ComponentStore<T1>)raw1;
        var store2 = (ComponentStore<T2>)raw2;

        // Итерираме през по-малкото хранилище за минимален брой проверки
        IEnumerable<int> candidates = store1.Count  GetOrCreateStore<T>() where T : struct
    {
        if (!_stores.TryGetValue(typeof(T), out var store))
        {
            store = new ComponentStore<T>();
            _stores[typeof(T)] = store;
        }
        return (ComponentStore<T>)store;
    }
}

public static class MovementSystem
{
    public static void Update(EcsWorld world, double dt)
    {
        // Материализираме списъка от съвпадащи ID-та, за да обновим Position безопасно
        var movingEntities = world.Query<Position, Velocity>().ToList();
        foreach (var (entityId, pos, vel) in movingEntities)
        {
            world.AddComponent(entityId, new Position(pos.X + vel.Vx * dt, pos.Y + vel.Vy * dt));
        }
    }
}

public sealed class FixedTimestepRunner
{
    private readonly double _fixedDt;
    private readonly double _maxFrameDt;
    private double _accumulator;

    public FixedTimestepRunner(double fixedDt = 1.0 / 60.0, double maxFrameDt = 0.25)
    {
        if (fixedDt <= 0.0 || maxFrameDt <= 0.0)
            throw new ArgumentOutOfRangeException(nameof(fixedDt), "fixedDt и maxFrameDt трябва да са положителни.");
        _fixedDt = fixedDt;
        _maxFrameDt = maxFrameDt;
    }

    public int TotalTicks { get; private set; }

    public double Advance(double rawFrameDt, Action<double> stepFn)
    {
        double clampedDt = Math.Clamp(rawFrameDt, 0.0, _maxFrameDt);
        _accumulator += clampedDt;

        while (_accumulator >= _fixedDt)
        {
            stepFn(_fixedDt);
            _accumulator -= _fixedDt;
            TotalTicks++;
        }

        // Коефициент alpha в [0.0, 1.0) за визуална интерполация между физичните тикове
        return _accumulator / _fixedDt;
    }
}
```

---

## 2. 2D Quadtree Spatial Partitioning

Пространствен индекс, който разделя 2D равнината рекурсивно на 4 квадранта (`NW`, `NE`, `SW`, `SE`) при надвишаване на `capacity` и ускорява пространствените заявки (`QueryRange`):

```csharp
namespace DevLibrary.Simulation.Patterns;

public readonly record struct SpatialPoint(int EntityId, double X, double Y);

public readonly record struct Aabb2D(double Cx, double Cy, double HalfW, double HalfH)
{
    public bool Contains(SpatialPoint p) =>
        p.X >= Cx - HalfW && p.X <= Cx + HalfW &&
        p.Y >= Cy - HalfH && p.Y <= Cy + HalfH;

    public bool Intersects(Aabb2D other) =>
        !(other.Cx - other.HalfW > Cx + HalfW ||
          other.Cx + other.HalfW < Cx - HalfW ||
          other.Cy - other.HalfH > Cy + HalfH ||
          other.Cy + other.HalfH < Cy - HalfH);
}

public sealed class Quadtree
{
    private readonly Aabb2D _boundary;
    private readonly int _capacity;
    private readonly int _maxDepth;
    private readonly int _depth;
    private readonly List<SpatialPoint> _points = new();

    private bool _divided;
    private Quadtree? _nw;
    private Quadtree? _ne;
    private Quadtree? _sw;
    private Quadtree? _se;

    public Quadtree(Aabb2D boundary, int capacity = 4, int maxDepth = 8, int depth = 0)
    {
        _boundary = boundary;
        _capacity = capacity;
        _maxDepth = maxDepth;
        _depth = depth;
    }

    public bool Insert(SpatialPoint point)
    {
        if (!_boundary.Contains(point))
            return false;

        if (_points.Count < _capacity || _depth >= _maxDepth)
        {
            _points.Add(point);
            return true;
        }

        if (!_divided)
            Subdivide();

        return _nw!.Insert(point) || _ne!.Insert(point) || _sw!.Insert(point) || _se!.Insert(point);
    }

    public IReadOnlyList<SpatialPoint> QueryRange(Aabb2D rangeBox)
    {
        var found = new List<SpatialPoint>();
        QueryRangeInternal(rangeBox, found);
        return found;
    }

    private void QueryRangeInternal(Aabb2D rangeBox, List<SpatialPoint> found)
    {
        if (!_boundary.Intersects(rangeBox))
            return;

        foreach (var p in _points)
        {
            if (rangeBox.Contains(p))
                found.Add(p);
        }

        if (_divided)
        {
            _nw!.QueryRangeInternal(rangeBox, found);
            _ne!.QueryRangeInternal(rangeBox, found);
            _sw!.QueryRangeInternal(rangeBox, found);
            _se!.QueryRangeInternal(rangeBox, found);
        }
    }

    private void Subdivide()
    {
        double hw = _boundary.HalfW / 2.0;
        double hh = _boundary.HalfH / 2.0;
        double cx = _boundary.Cx;
        double cy = _boundary.Cy;
        int nextDepth = _depth + 1;

        _nw = new Quadtree(new Aabb2D(cx - hw, cy + hh, hw, hh), _capacity, _maxDepth, nextDepth);
        _ne = new Quadtree(new Aabb2D(cx + hw, cy + hh, hw, hh), _capacity, _maxDepth, nextDepth);
        _sw = new Quadtree(new Aabb2D(cx - hw, cy - hh, hw, hh), _capacity, _maxDepth, nextDepth);
        _se = new Quadtree(new Aabb2D(cx + hw, cy - hh, hw, hh), _capacity, _maxDepth, nextDepth);
        _divided = true;
    }
}
```

---

## 3. Client-Side Prediction & Server Reconciliation

Реализира **Authoritative Multiplayer** модела: клиентът прилага команди мигновено локално, пази буфер с непотвърдените команди и при получаване на сървърен снапшот преиграва само по-новите команди:

```csharp
namespace DevLibrary.Simulation.Patterns;

public readonly record struct PlayerInput(int Seq, double Dx, double Dy, double Dt);

public sealed class PredictedPlayerClient
{
    private readonly double _speed;
    private readonly List<PlayerInput> _pendingInputs = new();

    public PredictedPlayerClient(double startX = 0.0, double startY = 0.0, double speed = 10.0)
    {
        X = startX;
        Y = startY;
        _speed = speed;
    }

    public double X { get; private set; }
    public double Y { get; private set; }
    public IReadOnlyList<PlayerInput> PendingInputs => _pendingInputs;

    public (double X, double Y) ProcessLocalInput(PlayerInput input)
    {
        ApplyInput(input);
        _pendingInputs.Add(input);
        return (X, Y);
    }

    public (double X, double Y) ReconcileWithServer(double authX, double authY, int lastProcessedSeq)
    {
        // 1. Приемаме авторитетната позиция от сървъра
        X = authX;
        Y = authY;

        // 2. Изчистваме вече потвърдените команди от сървъра
        _pendingInputs.RemoveAll(inp => inp.Seq <= lastProcessedSeq);

        // 3. Преиграваме (replay) всички останали непотвърдени команди отгоре
        foreach (var inp in _pendingInputs)
            ApplyInput(inp);

        return (X, Y);
    }

    private void ApplyInput(PlayerInput input)
    {
        X += input.Dx * _speed * input.Dt;
        Y += input.Dy * _speed * input.Dt;
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **Arch (`Arch.Core`):** Високопроизводителен Archetype-based C# ECS фреймуърк с SIMD и multithreading поддръжка за .NET 8+, използван в игрови двигатели и тежки симулации.
* **Unity DOTS (Entities + Burst Compiler + `Unity.Mathematics`):** Индустриалният стандарт за C# Data-Oriented дизайн, компилиращ C# Jobs директно до SIMD машинен код.
* **NetTopologySuite (`NTS`):** Пълноценна .NET библиотека за пространствени индекси (Quadtree, STRtree R-Tree) и 2D/3D геометрични операции.
* **LiteNetLib / MagicOnion:** Нисколатентни UDP/gRPC мрежови библиотеки за .NET с вградена поддръжка за надеждни/ненадеждни канали, предвиждане и авторитетни сървъри.

---

## 5. Unit Тестове (`xUnit`)

```csharp
using Xunit;

namespace DevLibrary.Simulation.Patterns.Tests;

public sealed class SimulationSpatialPatternsTests
{
    [Fact]
    public void EcsWorldAndFixedTimestepRunner_AdvanceDeterministically()
    {
        var world = new EcsWorld();
        int drone = world.CreateEntity();
        world.AddComponent(drone, new Position(0.0, 0.0));
        world.AddComponent(drone, new Velocity(10.0, 5.0));
        world.AddComponent(drone, new Health(100, 100));

        int staticWall = world.CreateEntity();
        world.AddComponent(staticWall, new Position(50.0, 50.0)); // Няма Velocity -> игнорира се

        var runner = new FixedTimestepRunner(fixedDt: 0.1, maxFrameDt: 0.5);

        // Подаваме 0.25s -> изпълнява 2 тика по 0.1s и връща alpha = 0.5
        double alpha = runner.Advance(0.25, dt => MovementSystem.Update(world, dt));

        Assert.Equal(2, runner.TotalTicks);
        Assert.Equal(0.5, alpha, precision: 6);

        Assert.True(world.TryGetComponent(drone, out var dronePos));
        Assert.Equal(2.0, dronePos.X, precision: 6);
        Assert.Equal(1.0, dronePos.Y, precision: 6);

        Assert.True(world.TryGetComponent(staticWall, out var wallPos));
        Assert.Equal(50.0, wallPos.X, precision: 6);
    }

    [Fact]
    public void Quadtree_FindsOnlyEntitiesWithinQueryRange()
    {
        var qt = new Quadtree(new Aabb2D(Cx: 0.0, Cy: 0.0, HalfW: 100.0, HalfH: 100.0), capacity: 2);

        qt.Insert(new SpatialPoint(EntityId: 1, X: 10.0, Y: 12.0));
        qt.Insert(new SpatialPoint(EntityId: 2, X: 14.0, Y: 15.0));
        qt.Insert(new SpatialPoint(EntityId: 3, X: -80.0, Y: -75.0));
        qt.Insert(new SpatialPoint(EntityId: 4, X: 55.0, Y: 60.0));

        var hits = qt.QueryRange(new Aabb2D(Cx: 12.0, Cy: 12.0, HalfW: 10.0, HalfH: 10.0));
        int[] hitIds = hits.Select(p => p.EntityId).OrderBy(id => id).ToArray();

        Assert.Equal([1, 2], hitIds);
    }

    [Fact]
    public void ClientSidePrediction_ReconcilesWithAuthoritativeServerSnapshot()
    {
        var client = new PredictedPlayerClient(startX: 0.0, startY: 0.0, speed: 10.0);

        client.ProcessLocalInput(new PlayerInput(Seq: 1, Dx: 1.0, Dy: 0.0, Dt: 0.1));
        client.ProcessLocalInput(new PlayerInput(Seq: 2, Dx: 1.0, Dy: 0.0, Dt: 0.1));
        var posAfter3 = client.ProcessLocalInput(new PlayerInput(Seq: 3, Dx: 1.0, Dy: 0.0, Dt: 0.1));
        Assert.Equal(3.0, posAfter3.X, precision: 6);

        // Сървърът потвърждава до Seq=1 с корекция (authX = 0.8 вместо 1.0)
        var reconciled = client.ReconcileWithServer(authX: 0.8, authY: 0.0, lastProcessedSeq: 1);

        // Очакваме authX (0.8) + преиграни Seq=2 (+1.0) и Seq=3 (+1.0) = 2.8
        Assert.Equal(2.8, reconciled.X, precision: 6);
        Assert.Equal([2, 3], client.PendingInputs.Select(i => i.Seq).ToArray());
    }
}
```

---

[⬅️ Предишна](19-01-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-03-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
