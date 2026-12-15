[⬅️ Предишна](19-04-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-01-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Python.md)

---

# 🌿 20-00. Evolutionary Architecture, Legacy Modernization & Strangler Fig Patterns (Теория и Архитектура)

**Резюме:** Финално архитектурно ръководство за **еволюционна архитектура (Evolutionary Architecture) и безопасно модернизиране на наследени системи (Legacy Modernization)** без високорисковото „голямо пренаписване“ (*Big Bang Rewrite*). Разглежда **Strangler Fig Pattern** (поетапно пренасочване на трафика на ръба), **Branch by Abstraction** (вътрешно подменяне на модули в монолит), **Anti-Corruption Layer (ACL)** за изолация на домейни, **Parallel Run & Shadow Traffic (Dark Launching)** с автоматично сравняване на резултатите и **Architectural Fitness Functions** за непрекъснато гарантиране на архитектурните инварианти в CI/CD.

---

## 1. Основна Идея: Защо „Big Bang Rewrite“ Се Проваля

Опитът да се спре разработката на нови функции за 12–24 месеца, докато екипът пренаписва старата система от нулата, почти винаги завършва с провал:
1. **Подвижна мишена (Moving Target):** Наследената система продължава да получава регулаторни промени и спешни поправки в продукция, които новият екип изостава да догони.
2. **Скрита бизнес логика (Chesterton's Fence):** Десетилетия натрупани гранични случаи в стария код липсват в спецификациите и излизат наяве чак при пускане.
3. **Висок риск при превключване (Cutover Cliff):** Всичко се тества в реална среда наведнъж, което води до тежки прекъсвания и невъзможност за лесно връщане назад (*rollback*).

**Решението:** Постепенна, измерима и обратима еволюция, при която старата и новата система съжителстват в продукция до пълното пенсиониране на монолита.

---

## 2. Ключови Шаблони за Модернизация

| Шаблон | Ниво на действие | Механизъм | Кога да го използваме |
| :--- | :--- | :--- | :--- |
| **Strangler Fig** | Мрежов ръб / API Gateway / Reverse Proxy | Прехваща входящите заявки и постепенно пренасочва конкретни маршрути (напр. `/api/v2/billing`) от Legacy към новата услуга. | Когато системата има ясни HTTP/gRPC/Message входни точки. |
| **Branch by Abstraction** | Вътре в кодовата база (In-Process) | Въвежда интерфейс над стария модул, имплементира новия паралелно, превключва чрез Feature Flag и изтрива старата имплементация. | Когато заменяме дълбоко вграден компонент (ORM, разплащателен драйвер, кеш) без прекъсване на `main` клона. |
| **Anti-Corruption Layer (ACL)** | Граница между Bounded Contexts (DDD) | Превежда моделите, идентификаторите и грешките между модерния домейн и остарялата схема на Legacy системата. | Когато новата услуга трябва да комуникира с Legacy БД/API, без да „заразява“ чистия си домейн модел. |
| **Parallel Run / Shadow Traffic** | Изпълнение и верификация | Старата и новата система обработват една и съща заявка; връща се отговорът на Legacy, а новият се сравнява асинхронно за разминавания (*diff*). | Критични финансови, данъчни или изчислителни модули, изискващи 100% функционален паритет преди превключване. |

---

## 3. Архитектурен Поток: Strangler Fig + ACL + Shadow Verification

```text
                        [ Клиентски Заявки ]
                                 │
                                 ▼
                    ┌─────────────────────────┐
                    │   Strangler Router /    │
                    │     Feature Toggle      │
                    └───────┬─────────┬───────┘
                            │         │
          (100% Legacy)     │         │ (Shadow / Canary %)
                            ▼         ▼
                ┌───────────────┐   ┌───────────────────────┐
                │ Legacy System │   │  Modern Microservice  │
                └───────┬───────┘   └──────────┬────────────┘
                        │                      │
                        │           ┌──────────▼────────────┐
                        └──────────►│ Anti-Corruption Layer │
                                    │  (Model Translator)   │
                                    └───────────────────────┘
```

---

## 4. Еволюционна Архитектура и Fitness Functions

По дефиницията на Neal Ford, Rebecca Parsons и Patrick Kua (*Building Evolutionary Architectures*), **еволюционната архитектура** поддържа направлявана, инкрементална промяна по множество измерения.

**Architectural Fitness Function** е всеки обективен, автоматизиран тест или метрика, която проверява дали архитектурата спазва ключовите си правила при всеки commit:

1. **Структурни правила (Dependency Rules):**
   * *Пример:* „Слоят `domain` не може да импортира класове от `infrastructure` или `legacy_acl`“ (тества се чрез **ArchUnit** в Java, **NetArchTest** в C#, **import-linter** в Python, **dependency-cruiser** в JS/TS).
2. **Производителност и латентност (Performance Budgets):**
   * *Пример:* „99-ият персентил (p99) на новата услуга през ACL не надвишава 50 ms“.
3. **Надеждност и сигурност (Resilience & Chaos):**
   * *Пример:* „При отпадане на Legacy зависимостта, ACL задейства Circuit Breaker и връща деградирал отговор без каскаден срив“.

---

## 5. Стратегия за Миграция на Данни (Expand & Contract / Parallel Change)

Преместването на базата данни е най-трудната част от модернизацията и се извършва в **3 фази без престой (Zero-Downtime)**:

1. **Expand (Разширяване):** Добавяме новите колони/таблици или новата БД редом до старите; приложението чете от старата схема, но пише и в двете (*Dual Write*) или синхронизира чрез **CDC (Change Data Capture / Debezium)**.
2. **Migrate & Verify (Миграция и верификация):** Попълваме историческите данни (*backfill*) и пускаме автоматичен одит скрипт за сравнение между старата и новата база.
3. **Contract (Свиване):** Превключваме четенето към новата схема, спираме записа в старата и безопасно премахваме остарелите колони/таблици.

---

## 6. Навигация към Имплементациите по Езици

* 🐍 **Python 3.11+:** [20-01-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Python.md](20-01-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Python.md) — Strangler Fig Router с процентно канари пренасочване, Branch by Abstraction, Anti-Corruption Layer (ACL), Parallel Shadow Runner с Diff отчитане и Architectural Fitness Functions + `pytest` тестове.
* 🔷 **C# / .NET 8+:** [20-02-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-CSharp.md](20-02-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-CSharp.md) — Strangler Fig Router, Branch by Abstraction, Anti-Corruption Layer (ACL), Shadow Execution Runner и Architectural Fitness Functions + xUnit тестове.
* 🟨 **JavaScript / Node.js 20+:** [20-03-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-JavaScript.md](20-03-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-JavaScript.md) — Strangler Fig Router, Branch by Abstraction, Anti-Corruption Layer (ACL), Shadow Execution Runner и Architectural Fitness Functions + `node:test` тестове.
* ☕ **Java 21+:** [20-04-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Java.md](20-04-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Java.md) — Strangler Fig Router, Branch by Abstraction, Anti-Corruption Layer (ACL), Shadow Execution Runner и Architectural Fitness Functions + JUnit 5 тестове.

---

[⬅️ Предишна](19-04-Real-Time-Simulation-Spatial-Computing-And-Game-Engine-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-01-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
