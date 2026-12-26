[⬅️ 08-02-01. OpenTelemetry, Metrics & Health Checks CheatSheet](08-02-01-OpenTelemetry-Metrics-And-Health-Checks-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-03-01. Redis Cache Strategies & Stampede Protection CheatSheet](08-03-01-Redis-Cache-Strategies-And-Stampede-Protection-CheatSheet.md)

---

# 08-03-00. Redis Cache Strategies & Stampede Protection: Концепции

**Цел:** Проектиране на предвидим кеш слой с **Redis**, който сваля натоварването от базата данни, инвалидира групи от ключове без блокиращи команди и не допуска срив при изтичане на горещи записи (*cache stampede*), атаки с несъществуващи ID-та (*penetration*) или масово едновременно изтичане (*avalanche*).

## 1. Трите класически отказа на кеш слоя

| Явление | Как възниква | Защитен механизъм |
| :--- | :--- | :--- |
| **Cache Stampede (Dogpile)** | Един много търсен ключ изтича и стотици паралелни заявки го преизчисляват едновременно | Single-flight `NX PX` lock или ранно вероятностно обновяване (XFetch) |
| **Cache Avalanche** | Хиляди ключове са записани с еднакъв TTL (напр. при рестарт) и изтичат в една секунда | Случаен **TTL jitter** (`+ 5%..15%` върху базовия TTL) |
| **Cache Penetration** | Поток от заявки за несъществуващи ID-та винаги пропуска кеша и удря БД | Кратко отрицателно кеширане (`30–60 s`) със специален маркер (`__NULL__`) |

## 2. Инвалидация чрез версионирани ключове (Namespace Versioning)

```text
❌ БАВНО И ОПАСНО:
   KEYS catalog:category:12:*   ──► блокира Redis при милиони ключове

✅ O(1) ИНВАЛИДАЦИЯ ЧРЕЗ ВЕРСИЯ:
   1. Ключ за версия:   ver:category:12  = "7"
   2. Ключ на данните:  catalog:category:12:v7:page:1
   3. При промяна:      INCR ver:category:12  ──► става "8"
      Старите v7 ключове просто остават неизползвани до изтичане на TTL!
```

## 3. Проектиране на ключове и сериализация
* **Ясна йерархия:** `{app}:{domain}:{entity}:{id}:v{schema}` (напр. `shop:catalog:product:4812:v2`). При промяна на формата на JSON увеличаваш `:v2` -> `:v3` и избягваш конфликт между стар и нов контейнер по време на rollout.
* **JSON вместо PHP `serialize()`:** JSON е четим в `redis-cli`, по-малък, не чупи десериализацията при преименуване на private полета и не носи риск от PHP object injection.
* **Отделна инстанция за кеш:** Конфигурирай кешовия Redis с `maxmemory` и `maxmemory-policy allkeys-lru` (или `allkeys-lfu`), отделно от опашки и заключвания (`noeviction`).

---

[⬅️ 08-02-01. OpenTelemetry, Metrics & Health Checks CheatSheet](08-02-01-OpenTelemetry-Metrics-And-Health-Checks-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-03-01. Redis Cache Strategies & Stampede Protection CheatSheet](08-03-01-Redis-Cache-Strategies-And-Stampede-Protection-CheatSheet.md)

© 2026 Dev-Library / 08-03-00. Redis Cache Strategies & Stampede Protection: Концепции
