[⬅️ 08-03-01. Redis Cache Strategies & Stampede Protection CheatSheet](08-03-01-Redis-Cache-Strategies-And-Stampede-Protection-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-04-01. OPcache, JIT & Production Tuning CheatSheet](08-04-01-OPcache-JIT-And-Production-Tuning-CheatSheet.md)

---

# 08-04-00. OPcache, JIT & Production Tuning: Концепции

**Цел:** Разбиране как **Zend OPcache** и **JIT** работят в споделената памет на **PHP 8.3+**, как се оразмеряват буферите без рестарти на кеша и кога JIT реално ускорява изпълнението.

## 1. Път на PHP файла при изпълнение с OPcache и Preloading

```text
Без OPcache:
   HTTP заявка ──► четене от диск ──► Lexer ──► Parser (AST) ──► Opcodes ──► Zend VM

С OPcache (validate_timestamps=0 + preload):
   Старт на PHP-FPM ──► preload.php зарежда основните класове в споделената RAM (SHM)
   HTTP заявка      ──► директно изпълнение на готовите Opcodes в Zend VM!
```

## 2. Какво трябва да следиш в `opcache_get_status(false)`

| Метрика | Здрава стойност | Какво означава проблем |
| :--- | :--- | :--- |
| **`opcache_hit_rate`** | `>= 99.5%` | Нисък дял означава препълнен кеш или чести рестарти |
| **`memory_usage.free_memory`** | `> 15%` свободна | При изчерпване OPcache започва да рестартира кеша и вдига CPU |
| **`interned_strings_usage.free_memory`** | `> 15%` свободна | Малък `interned_strings_buffer` фрагментира споделените низове |
| **`oom_restarts` / `hash_restarts`** | `0` | Положителна стойност изисква по-голям `memory_consumption` или `max_accelerated_files` |

## 3. Кога да включиш JIT (`opcache.jit = tracing`)
* **Добра полза:** Дълги CPU-интензивни изчисления, математически модели, парсери, обработка на изображения и CLI алгоритми.
* **Минимална или нулева полза:** Типично уеб API, където 80–95% от времето минава в чакане на PostgreSQL, Redis и външни HTTP услуги. Ако включваш JIT, задели отделен `opcache.jit_buffer_size` (напр. `64M`–`128M`) и измери латентността и RSS паметта под реален товар.

---

[⬅️ 08-03-01. Redis Cache Strategies & Stampede Protection CheatSheet](08-03-01-Redis-Cache-Strategies-And-Stampede-Protection-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-04-01. OPcache, JIT & Production Tuning CheatSheet](08-04-01-OPcache-JIT-And-Production-Tuning-CheatSheet.md)

© 2026 Dev-Library / 08-04-00. OPcache, JIT & Production Tuning: Концепции
