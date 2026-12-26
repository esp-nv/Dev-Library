[⬅️ 08-04-00. OPcache, JIT & Production Tuning: Концепции](08-04-00-OPcache-JIT-And-Production-Tuning-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-05-00. Profiling with Xdebug & Blackfire: Концепции](08-05-00-Profiling-With-Xdebug-And-Blackfire-Concepts.md)

---

# 08-04-01. OPcache, JIT & Production Tuning CheatSheet

**Цел:** Готов продукционен `99-prod.ini`, безопасен `preload.php` скрипт и оптимизиран Composer autoloader за контейнерна среда.

## 1. Продукционна конфигурация `conf.d/99-prod.ini`

```ini
; Основна сигурност и грешки в продукция
display_errors=Off
display_startup_errors=Off
log_errors=On
error_log=/proc/self/fd/2
expose_php=Off

; OPcache за неизменим (immutable) Docker образ
opcache.enable=1
opcache.enable_cli=0
opcache.memory_consumption=256
opcache.interned_strings_buffer=32
opcache.max_accelerated_files=20000
opcache.validate_timestamps=0
opcache.save_comments=1
opcache.preload=/srv/app/config/preload.php
opcache.preload_user=www-data

; JIT (включвай само след бенчмарк за конкретното натоварване)
opcache.jit=off
opcache.jit_buffer_size=0

; Realpath кеш за по-бързо разрешаване на пътища
realpath_cache_size=4096K
realpath_cache_ttl=600
```

## 2. Минимален `config/preload.php` (използва `opcache_compile_file`)

```php
<?php

declare(strict_types=1);

\$vendorAutoload = __DIR__ . '/../vendor/autoload.php';
if (is_file(\$vendorAutoload)) {
    require_once \$vendorAutoload;
}

\$preloadDirs = [
    __DIR__ . '/../src/Domain',
    __DIR__ . '/../src/Application',
];

foreach (preloadDirs as dir) {
    if (!is_dir(\$dir)) {
        continue;
    }

    \$iterator = new \RecursiveIteratorIterator(
        new \RecursiveDirectoryIterator(\$dir, \FilesystemIterator::SKIP_DOTS),
    );

    /** @var \SplFileInfo \$file */
    foreach (iterator as file) {
        if (\$file->getExtension() !== 'php') {
            continue;
        }

        opcache_compile_file(\$file->getPathname());
    }
}
```

## 3. Генериране на оптимизиран Composer autoloader при build

```bash
composer dump-autoload --no-dev --classmap-authoritative
```

---

[⬅️ 08-04-00. OPcache, JIT & Production Tuning: Концепции](08-04-00-OPcache-JIT-And-Production-Tuning-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-05-00. Profiling with Xdebug & Blackfire: Концепции](08-05-00-Profiling-With-Xdebug-And-Blackfire-Concepts.md)

© 2026 Dev-Library / 08-04-01. OPcache, JIT & Production Tuning CheatSheet
