[⬅️ 08-98. PHP Observability, Caching & Profiling Common Errors & Fixes](08-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md)

---

# 08-99. PHP Observability, Caching & Profiling Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Подготовка за Senior интервюта по наблюдаемост, кеширане и производителност на PHP системи, плюс бързи команди за диагностика при инцидент.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани](#2-скрити-капани)
* [3. Debugging & Profiling команди](#3-debugging--profiling-команди)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Как се допълват метрики, логове и traces при реален инцидент?“*
   * **Отговор:** Метриките (RED: Rate, Errors, Duration) вдигат алармата и показват засегнатия маршрут; traces показват в кой span (БД, външно API, сериализация) отива времето; структурираните логове по `request_id` / `trace_id` дават конкретния бизнес контекст на грешката.

2. **Въпрос:** *„Защо средното време на отговор (average) лъже и гледаме `p95` / `p99`?“*
   * **Отговор:** Средната стойност скрива бавната опашка — 98% заявки за 20 ms и 2% за 4 секунди дават средно ~100 ms, докато реални клиенти удрят таймаут.

3. **Въпрос:** *„Как предпазваш базата данни при студен кеш след рестарт или deploy?“*
   * **Отговор:** Комбинация от single-flight заключване при miss, TTL jitter, постепенно загряване на най-горещите ключове и кратко отрицателно кеширане за липсващи записи.

4. **Въпрос:** *„Каква е разликата между cache stampede и cache penetration?“*
   * **Отговор:** Stampede се случва, когато съществуващ горещ ключ изтече и много заявки го преизчисляват едновременно; penetration е поток от заявки за несъществуващи ключове, които винаги пропускат кеша и стигат до БД.

5. **Въпрос:** *„Кога PHP JIT носи реална полза и кога не?“*
   * **Отговор:** Помага при дълги CPU-интензивни изчисления в паметта; при типични уеб API приложения времето минава в I/O (БД, Redis, HTTP), където OPcache, индексите и по-малкото заявки дават несравнимо по-голям ефект.

6. **Въпрос:** *„Защо разделяш Redis инстанцията за кеш от тази за опашки?“*
   * **Отговор:** Кешът е временен и работи с `allkeys-lru` изтласкване, докато опашките и lock-овете изискват `noeviction` и различна политика за устойчивост.

---

## 2. СКРИТИ КАПАНИ

1. **Запис на логове във файл вътре в контейнера без ротация:** Дискът на хоста се пълни тихо и спира процесите; пиши JSON на `php://stdout` / `php://stderr`.
2. **Сериализация с `serialize()` върху PHP обекти в кеша:** При преименуване на свойство при deploy старите кеширани обекти се десериализират като счупени; пази JSON с ясна схема и версия на ключа.
3. **Оптимизация без профилиране:** Винаги измервай преди и след промяната (wall time, брой SQL заявки и пикова RAM).

---

## 3. DEBUGGING & PROFILING КОМАНДИ

```bash
# Наблюдение в реално време на заявки, памет и hit/miss в Redis
redis-cli --stat
redis-cli info stats | grep -E "keyspace_hits|keyspace_misses"

# Търсене на прекалено големи ключове без блокиране
redis-cli --bigkeys

# Проверка на активната OPcache конфигурация в CLI / FPM
php -i | grep -E "opcache\.(enable|memory_consumption|interned_strings_buffer|validate_timestamps)"
```

---

[⬅️ 08-98. PHP Observability, Caching & Profiling Common Errors & Fixes](08-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md)

© 2026 Dev-Library / 08-99. PHP Observability, Caching & Profiling Interview Q&A, Скрити Капани & Debugging Techniques
