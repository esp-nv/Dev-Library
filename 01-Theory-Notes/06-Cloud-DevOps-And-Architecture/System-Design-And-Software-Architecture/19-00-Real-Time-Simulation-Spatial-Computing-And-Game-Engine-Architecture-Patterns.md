[⬅️ Предишна](18-04-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-01-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Python.md)

---

# 🎮 19-00. Real-Time Simulation, Spatial Computing & Game Engine Architecture Patterns (Теория и Архитектура)

**Резюме:** Архитектурно ръководство за проектиране на **високочестотни симулации в реално време, игрови двигатели (Game Engines), метавселени/пространствени изчисления (Spatial Computing) и дигитални близнаци (Digital Twins)**. Разглежда **Data-Oriented Design (DOD) и Entity Component System (ECS)** за максимална кеш-локална производителност, **Fixed-Timestep Simulation Loop с Accumulator и Render Interpolation**, **Spatial Partitioning (Quadtree, Octree, Spatial Hashing, BVH)** за ускоряване на заявки за близост и сблъсъци от O(N²) до \(O(\log N)\), и **Authoritative Multiplayer Networking (Client-Side Prediction, Server Reconciliation и Entity Interpolation)**.

---

## 1. Основна Идея: Защо Стандартното OOP Се Проваля при 60–120 FPS

В корпоративните уеб приложения обработката на една заявка отнема десетки милисекунди. В симулациите в реално време (игри, физични симулатори, CAD, автономни флотилии) целият свят от десетки хиляди обекти трябва да се обнови в рамките на **16.67 ms (60 Hz)** или **8.33 ms (120 Hz)**:
1. **CPU Cache Misses при дълбоко наследяване (OOP):** Класическата йерархия (`GameObject -> Actor -> Pawn -> Vehicle`) разпръсква обектите произволно в heap паметта. При обхождане процесорът непрекъснато чака данни от RAM вместо да чете от L1/L2 кеша.
2. **Недетерминистична физика при променлив `deltaTime`:** Ако симулацията използва директно времето между два кадъра (`dt`), спад в кадрите може да накара обектите да преминават през стени (*tunneling*) или да дава различни резултати на различен хардуер.
3. **Квадратична сложност O(N²) при търсене в пространството:** Проверката на всеки обект срещу всеки друг за видимост или сблъсък (Broad-Phase Collision Detection) е невъзможна при N > 5 000 без пространствено индексиране.

---

## 2. Entity Component System (ECS) & Data-Oriented Design

**ECS** разделя данните от логиката чрез композиция вместо наследяване:

| Елемент | Роля в архитектурата | Пример |
| :--- | :--- | :--- |
| **Entity (Същност)** | Само уникален числов идентификатор (`uint32` / `uint64`), без данни и без методи. | `EntityId = 4092` |
| **Component (Компонент)** | Чисти структури с данни (POD — *Plain Old Data*), подредени в непрекъснати масиви в паметта (SoA — *Structure of Arrays*). | `Position(x, y)`, `Velocity(vx, vy)`, `Health(hp)` |
| **System (Система)** | Чиста функция/процесор, който итерира само върху същностите, притежаващи конкретна комбинация от компоненти (Archetype / Query). | `MovementSystem` чете `Position` + `Velocity` |

### 2.1. AoS (Array of Structures) срещу SoA (Structure of Arrays)
* **AoS (OOP):** `[Pos, Vel, Name, Mesh], [Pos, Vel, Name, Mesh]...` — зарежда излишни байтове (`Name`, `Mesh`) в 64-байтовата CPU кеш линия, докато изчисляваме само движението.
* **SoA (ECS Archetypes):**
  * `Positions: [x0, y0, x1, y1, x2, y2...]`
  * `Velocities: [vx0, vy0, vx1, vy1, vx2, vy2...]`
  * Осигурява **100% плътност на кеш линиите** и позволява **SIMD** векторизация от компилатора.

---

## 3. Fixed-Timestep Simulation Loop (Gaffer on Games Pattern)

За да бъде симулацията детерминистична и независима от честотата на опресняване на монитора, **логиката (Physics/Simulation Tick)** се отделя от **рендерирането (Render Frame)** чрез акумулатор:

```text
  frameTime = clamp(now - lastTime, 0, MAX_FRAME_TIME) // Защита от "Spiral of Death"
  accumulator += frameTime

  while (accumulator >= FIXED_DT) {
      previousState = currentState
      simulateStep(currentState, FIXED_DT)   // Детерминистична стъпка (напр. 1/60s)
      accumulator -= FIXED_DT
  }

  alpha = accumulator / FIXED_DT             // Коефициент в [0.0, 1.0)
  renderState = lerp(previousState, currentState, alpha)
  render(renderState)
```

* **Spiral of Death защита (`MAX_FRAME_TIME`):** Ако кадърът отнеме твърде дълго (напр. 500 ms заради пауза), ограничаването на `frameTime` (напр. до 250 ms) предотвратява безкрайно натрупване на физични стъпки.
* **State Interpolation (`alpha`):** Изглажда движението при монитори с 144 Hz / 240 Hz, когато физиката работи на 60 Hz.

---

## 4. Spatial Partitioning (Пространствено Разделяне)

Ускорява пространствените заявки (*"Намери всички обекти в радиус $R$"* или *"Кои обекти могат да се сблъскат?"*):

| Структура | Принцип на работа | Силни страни | Кога да изберем |
| :--- | :--- | :--- | :--- |
| **Spatial Hash Grid** | Дели пространството на еднакви клетки с размер $C$ и хешира координатите `(floor(x/C), floor(y/C))`. | $O(1)$ вмъкване и обновяване; нулева ребалансираща цена за движещи се обекти. | Динамични обекти с приблизително еднакъв размер (тълпи, снаряди, дронове). |
| **Quadtree (2D) / Octree (3D)** | Рекурсивно дели пространството на 4 (или 8) квадранта при надвишаване на капацитет (`maxObjects`). | Адаптивна резолюция при неравномерно разпределение (гъсти градове + празни полета). | Карти с променлива плътност, 2D/3D терени, GIS системи. |
| **BVH (Bounding Volume Hierarchy)** | Дърво от обгръщащи кутии (AABB), групиращо самите обекти вместо пространството. | Изключително бърз за **Raycasting** (трасиране на лъчи) и сложна геометрия. | 3D рендериране, видимост (Line-of-Sight), физични двигатели. |

---

## 5. Authoritative Multiplayer Networking

В мрежовите симулации в реално време сървърът е единственият авторитетен източник на истина (**Authoritative Server**), за да се предотвратят измами (*cheating*) и разминавания:

1. **Client-Side Prediction (Клиентско предвиждане):** Клиентът прилага локалния вход (`inputSeq`) веднага върху своя аватар без да чака отговор от сървъра (0 ms усещана латентност) и пази история на непотвърдените команди в буфер.
2. **Server Reconciliation (Сървърно съгласуване):** Когато пристигне потвърдено състояние от сървъра заедно с `lastProcessedInputSeq`, клиентът връща позицията си към сървърната истина и **преиграва (replay)** само командите с по-нов пореден номер от `lastProcessedInputSeq`.
3. **Entity Interpolation (Интерполация на чужди обекти):** Останалите играчи/обекти се рендерират с леко закъснение (напр. 100 ms назад във времето) чрез интерполация между два вече получени сървърни пакета (`snapshot_t0` и `snapshot_t1`).

---

## 6. Навигация към Имплементациите по Езици

* 🐍 **Python 3.11+:** [19-01-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Python.md](19-01-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Python.md) — ECS (Entity Component System), Fixed-Timestep Simulation Loop с Interpolation, Quadtree & Spatial Hash Grid и Client-Side Prediction + Server Reconciliation + `pytest` тестове.
* 🔷 **C# / .NET 8+:** [19-02-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-CSharp.md](19-02-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-CSharp.md) — ECS, Fixed-Timestep Loop, Quadtree & Spatial Hash Grid и Authoritative Reconciliation + xUnit тестове.
* 🟨 **JavaScript / Node.js 20+:** [19-03-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-JavaScript.md](19-03-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-JavaScript.md) — ECS, Fixed-Timestep Loop, Quadtree & Spatial Hash Grid и Client-Side Prediction + Reconciliation + `node:test` тестове.
* ☕ **Java 21+:** [19-04-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Java.md](19-04-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Java.md) — ECS, Fixed-Timestep Loop, Quadtree & Spatial Hash Grid и Client-Side Prediction + Reconciliation + JUnit 5 тестове.

---

[⬅️ Предишна](18-04-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](19-01-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
