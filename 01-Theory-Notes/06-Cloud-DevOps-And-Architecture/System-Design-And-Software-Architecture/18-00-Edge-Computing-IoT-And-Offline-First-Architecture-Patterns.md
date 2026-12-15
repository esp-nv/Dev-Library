[⬅️ Предишна](17-04-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-01-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Python.md)

---

# 📡 18-00. Edge Computing, IoT & Offline-First Architecture Patterns (Теория и Архитектура)

**Резюме:** Архитектурно ръководство за проектиране на системи работещи извън централизирания облак — при прекъсваща мрежова свързаност, висока латентност, ограничени хардуерни ресурси и хиляди разпределени устройства. Разглежда **Offline-First & Local-First Архитектура**, **Sync Engines (Delta Sync, Checkpoints, Idempotent Mutation Queues)**, **Conflict-Free Replicated Data Types (CRDTs — LWW-Register, G-Counter, OR-Set)** и **Hybrid Logical Clocks (HLC)**, **IoT Messaging & Telemetry Pipelines (MQTT QoS 0/1/2, Edge Store-and-Forward Ring Buffers, Backpressure)**, **Device Shadow / Digital Twin** и **Edge Security (mTLS, X.509 Device Provisioning, Hardware Secure Elements)**.

---

## 1. Основна Идея: Защо Cloud-Only Архитектурата Се Проваля на Ръба (Edge)

Приложенията за индустриален IoT, мобилни полеви екипи, автономни машини, POS терминали и локални AI/Edge шлюзове работят в среда, в която мрежата не е надеждна:
1. **Мрежата е прекъсваща (Intermittent Connectivity):** Тунели, мини, кораби, фабрики и мобилни зони губят връзка за секунди, часове или дни. Приложението **не може** да блокира потребителя в очакване на HTTP `200 OK` от облака.
2. **Ограничения на честотната лента и цената (Bandwidth & Cost):** Изпращането на сурови сензорни потоци (напр. 1 kHz вибрации или видео) директно към облака е скъпо и бавно. Филтрирането, агрегацията и бързите реакции (< 10 ms) трябва да се случват **локално на Edge възела**.
3. **Едновременни офлайн промени (Concurrent Offline Edits):** Два или повече клиента модифицират едни и същи данни, докато са офлайн. Когато се свържат отново, системата трябва да слее състоянията **детерминистично и без загуба на данни**.

---

## 2. Offline-First & Sync Engine Архитектура

### 2.1. Local-First Data Flow
В **Offline-First** модела локалната база данни (SQLite, IndexedDB, RocksDB) е **първичният източник на истина за UI и локалната бизнес логика**, а синхронизацията с облака протича асинхронно във фонов режим:

```text
┌─────────────────────────────────────────────────────────────┐
│                    Edge / Mobile Client                     │
│                                                             │
│  ┌──────────┐   1. Read/Write    ┌───────────────────────┐  │
│  │  UI /    │ ◀────────────────▶ │  Local Store (SQLite) │  │
│  │  Sensors │   (Instant < 5ms)  └───────────┬───────────┘  │
│  └──────────┘                                │ 2. Append    │
│                                              ▼              │
│                                  ┌───────────────────────┐  │
│                                  │  Outbox / Mutation    │  │
│                                  │  Queue (Persistent)   │  │
│                                  └───────────┬───────────┘  │
└──────────────────────────────────────────────┼──────────────┘
                                               │ 3. Push Mutations (Idempotent)
                                               │    & Pull Delta Changes (Checkpoint)
                                               ▼
┌─────────────────────────────────────────────────────────────┐
│                      Cloud Sync Gateway                     │
│  ┌─────────────────────┐      ┌──────────────────────────┐  │
│  │  CRDT / HLC Merge   │ ───▶ │  Central Event Log &     │  │
│  │  Conflict Resolver  │      │  Primary Cloud Database  │  │
│  └─────────────────────┘      └──────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

### 2.2. Ключови Компоненти на Sync Engine
* **Persistent Mutation Outbox:** Всяка локална промяна записва команда с глобално уникален `mutation_id` (UUIDv7 / ULID) и логически времеви печат в локална опашка. При повторен опит (retry) след прекъсване на връзката сървърът дедупликира по `mutation_id`.
* **Delta Sync с Monotonic Checkpoints (Server Sequence Number):** Клиентът изпраща последния получен `last_synced_seq` и изтегля само промените (`delta`), настъпили след този маркер — **никога** не разчита на локалния часовник на клиента за проследяване на курсора.
* **Adaptive Backoff & Batching:** При възстановяване на връзката стотици натрупани офлайн записи се групират на пакети (batches) с Exponential Backoff + Jitter, за да не предизвикат *Thundering Herd* върху облачния сървър.

---

## 3. Конфликти и CRDTs (Conflict-Free Replicated Data Types)

Когато два офлайн възела променят едно и също състояние независимо, стандартните физически часовници (`Date.now()` / `System.currentTimeMillis()`) са опасни заради **Clock Skew** (разминаване на системните часовници).

### 3.1. Hybrid Logical Clocks (HLC)
**HLC** комбинира физическото време ($pt$) с монотонен логически брояч ($c$) и идентификатор на възела ($\text{node\_id}$):
* Гарантира, че ако събитие $A$ причинно предхожда събитие $B$ ($A \rightarrow B$), то $\text{HLC}(A) < \text{HLC}(B)$, дори ако физическият часовник на $B$ изостава.
* Осигурява **строга пълна наредба (Total Order)** чрез сравняване на кортежа `(physical_time, logical_counter, node_id)`.

### 3.2. Основни State-Based CRDT Структури

| CRDT Тип | Математически свойства (Join-Semilattice) | Как работи `merge(A, B)` | Приложение |
| :--- | :--- | :--- | :--- |
| **G-Counter** *(Grow-Only Counter)* | Комутативност, Асоциативност, Идемпотентност | Вектор по възли; за всеки възел $i$ взима $\max(A[i], B[i])$. | Брояч на събития, телеметрия, преглеждания. |
| **PN-Counter** *(Positive-Negative)* | Два G-Counter-а ($P$ и $N$); стойност $\sum P - \sum N$ | Поелементен $\max$ за $P$ и за $N$. | Наличности в склад, лайкове, квоти. |
| **LWW-Register** *(Last-Write-Wins)* | Пълна наредба чрез HLC времеви печат | Запазва стойността с по-голям $\text{HLC}$ печат. | Профилни полета, настройки, статус на устройство. |
| **OR-Set** *(Observed-Removed Set)* | Добавянията маркират елемента с уникален таг; премахването трие само наблюдаваните тагове | Обединение на активните `(element, tag)` двойки минус премахнатите тагове (*Add-Wins* семантика). | Кошница за пазаруване, списък със задачи, тагове. |

---

## 4. IoT Messaging, Edge Store-and-Forward & Device Shadows

### 4.1. MQTT & Семантика за Доставка (QoS)
Протоколът **MQTT** (Message Queuing Telemetry Transport) е стандартът за IoT благодарение на минималния си заглавен пакет (2 байта) и вградената поддръжка за нестабилни връзки:
* **QoS 0 (At Most Once):** *Fire-and-forget*. Подходящо за високочестотни сензори, където загубата на 1 измерване е приемлива.
* **QoS 1 (At Least Once):** Гарантира доставка чрез `PUBACK`, но може да доведе до дубликати (изисква идемпотентна обработка).
* **QoS 2 (Exactly Once):** Четиристъпково ръкостискане (`PUBLISH -> PUBREC -> PUBREL -> PUBCOMP`). Използва се само за критични команди заради по-високата латентност.
* **Last Will and Testament (LWT):** Предварително регистрирано съобщение в брокера, което се публикува автоматично, ако устройството загуби връзка без коректен `DISCONNECT`.

### 4.2. Edge Store-and-Forward & Backpressure
Когато връзката с облака падне, Edge шлюзът записва телеметрията в локален **Bounded Ring Buffer** (ограничен по размер дискови/паметови буфер). При запълване на буфера се прилага детерминистична **Eviction Policy** (напр. изхвърляне на най-старите нископриоритетни измервания, докато критичните аларми се пазят).

### 4.3. Device Shadow (Digital Twin)
**Device Shadow** е JSON документ в облака, който съхранява две състояния за всяко устройство:
* **`desired` (Желано състояние):** Зададено от облачното приложение (напр. `{"targetTemp": 21.5}`), дори когато устройството е офлайн.
* **`reported` (Докладвано състояние):** Последното състояние, изпратено от самото устройство (напр. `{"targetTemp": 19.0}`).
* **`delta` (Разлика):** Изчислява се автоматично от облака (`desired - reported`). При повторно свързване устройството получава само `delta`, прилага промяната и докладва новото състояние.

---

## 5. Сигурност на Edge & IoT Ниво

* **Hardware Root of Trust (TPM 2.0 / Secure Element):** Частните ключове на устройството се генерират и съхраняват в защитен хардуерен чип и никога не могат да бъдат експортирани в чист вид.
* **X.509 Certificates & Mutual TLS (mTLS):** Всяко устройство се автентикира с уникален клиентски сертификат (Zero-Touch Provisioning), без твърдо кодирани пароли или API ключове във фърмуера.
* **Signed OTA (Over-The-Air) Updates & A/B Partitions:** Актуализациите на фърмуера са криптографски подписани (Ed25519 / ECDSA) и се инсталират върху неактивен дял с автоматичен rollback при неуспешно стартиране.

---

## 6. Навигация към Имплементациите по Езици

* 🐍 **Python 3.11+:** [18-01-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Python.md](18-01-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Python.md) — Hybrid Logical Clock (HLC), State-Based CRDTs (G-Counter, LWW-Register, OR-Set), Bounded Store-and-Forward Outbox Buffer и Device Shadow Delta Engine + `pytest` тестове.
* 🔷 **C# / .NET 8+:** [18-02-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-CSharp.md](18-02-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-CSharp.md) — HLC, CRDTs (G-Counter, LWW-Register, OR-Set), Bounded Store-and-Forward Buffer и Device Shadow Engine + xUnit тестове.
* 🟨 **JavaScript / Node.js 20+:** [18-03-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-JavaScript.md](18-03-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-JavaScript.md) — HLC, CRDTs (G-Counter, LWW-Register, OR-Set), Bounded Store-and-Forward Buffer и Device Shadow Engine + `node:test` тестове.
* ☕ **Java 21+:** [18-04-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Java.md](18-04-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Java.md) — HLC, CRDTs (G-Counter, LWW-Register, OR-Set), Bounded Store-and-Forward Buffer и Device Shadow Engine + JUnit 5 тестове.

---

[⬅️ Предишна](17-04-AI-Agents-RAG-And-LLM-System-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](18-01-Edge-Computing-IoT-And-Offline-First-Architecture-Patterns-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
