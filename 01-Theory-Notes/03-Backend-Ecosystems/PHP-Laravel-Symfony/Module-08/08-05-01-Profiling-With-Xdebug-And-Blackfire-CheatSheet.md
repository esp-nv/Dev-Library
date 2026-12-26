[⬅️ 08-05-00. Profiling with Xdebug & Blackfire: Концепции](08-05-00-Profiling-With-Xdebug-And-Blackfire-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-96. PHP Observability, Caching & Profiling Оптимизации](08-96-Performance-And-Optimizations.md)

---

# 08-05-01. Profiling with Xdebug & Blackfire CheatSheet

**Цел:** Бързи команди за профилиране по заявка с **Xdebug** (`trigger`), сравняване на два профила с **Blackfire CLI** и леко замерване на време и памет директно в CLI скрипт.

## 1. Xdebug профилиране само при изричен trigger (локално)

```ini
; conf.d/99-xdebug-dev.ini
xdebug.mode=profile
xdebug.start_with_request=trigger
xdebug.output_dir=/tmp/xdebug
xdebug.profiler_output_name=cachegrind.out.%p.%u
```

```bash
# Профилиране на единичен CLI скрипт без да се забавят останалите команди
XDEBUG_MODE=profile XDEBUG_TRIGGER=1 php bin/console app:rebuild-catalog

# Профилиране на конкретна HTTP заявка чрез заглавка
curl -H "XDEBUG_TRIGGER: 1" http://127.0.0
```

## 2. Blackfire CLI: профил и сравнение преди / след промяна

```bash
# Профилиране на HTTP endpoint с 5 повторения за по-стабилен резултат
blackfire curl --samples=5 http://127.0.0

# Профилиране на CLI команда
blackfire run php bin/console app:import-prices prices.csv
```

## 3. Бърз микро-бенчмарк с `hrtime(true)` и пикова RAM в PHP

```php
<?php

declare(strict_types=1);

/**
 * @template T
 * @param callable(): T \$task
 * @return array{result: T, wall_ms: float, peak_mib: float}
 */
function measureTask(callable \$task): array
{
    \$startNs = hrtime(true);
    result = task();
    wallMs = (hrtime(true) - startNs) / 1_000_000;
    \$peakMiB = memory_get_peak_usage(true) / (1024 * 1024);

    return [
        'result' => \$result,
        'wall_ms' => round(\(wallMs, 2), 'peak_mib' => round(\)peakMiB, 2),
    ];
}
```

---

[⬅️ 08-05-00. Profiling with Xdebug & Blackfire: Концепции](08-05-00-Profiling-With-Xdebug-And-Blackfire-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-96. PHP Observability, Caching & Profiling Оптимизации](08-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / 08-05-01. Profiling with Xdebug & Blackfire CheatSheet
