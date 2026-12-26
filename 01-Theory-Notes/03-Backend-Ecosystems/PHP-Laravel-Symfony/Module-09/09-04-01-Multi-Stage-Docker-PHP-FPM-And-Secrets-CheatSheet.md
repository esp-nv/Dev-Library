[⬅️ 09-04-00. Multi-Stage Docker, PHP-FPM & Secrets Management: Концепции](09-04-00-Multi-Stage-Docker-PHP-FPM-And-Secrets-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-05-00. Zero-Downtime Migrations & Rollout: Концепции](09-05-00-Zero-Downtime-Migrations-And-Rollout-Concepts.md)

---

# 09-04-01. Multi-Stage Docker, PHP-FPM & Secrets Management CheatSheet

**Цел:** Готов продукционен multi-stage `Dockerfile` за **PHP 8.3 FPM**, конфигурация на `zz-prod.conf` пула и четец на тайни с поддръжка на `*_FILE`.

## 1. Multi-stage `Dockerfile` (непривилегирован потребител UID `10001`)

```dockerfile
# syntax=docker/dockerfile:1.7

FROM php:8.3-fpm-alpine AS ext-builder
RUN apk add --no-cache --virtual .build-deps \$PHPIZE_DEPS icu-dev libpq-dev \
    && docker-php-ext-install -j"\$(nproc)" intl opcache pdo_pgsql \
    && pecl install redis \
    && docker-php-ext-enable redis \
    && apk del .build-deps

FROM composer:2 AS vendor-builder
WORKDIR /srv/app
COPY composer.json composer.lock ./
RUN composer install --no-dev --no-scripts --no-interaction --prefer-dist
COPY src ./src
COPY config ./config
RUN composer dump-autoload --no-dev --classmap-authoritative

FROM php:8.3-fpm-alpine AS runtime
RUN apk add --no-cache icu-libs libpq \
    && addgroup -g 10001 -S app \
    && adduser -u 10001 -S -G app -H -s /sbin/nologin app

COPY --from=ext-builder /usr/local/lib/php/extensions /usr/local/lib/php/extensions
COPY --from=ext-builder /usr/local/etc/php/conf.d /usr/local/etc/php/conf.d
COPY docker/php/99-prod.ini /usr/local/etc/php/conf.d/99-prod.ini
COPY docker/php/zz-prod.conf /usr/local/etc/php-fpm.d/zz-prod.conf

WORKDIR /srv/app
COPY --chown=10001:10001 public ./public
COPY --chown=10001:10001 src ./src
COPY --chown=10001:10001 config ./config
COPY --chown=10001:10001 --from=vendor-builder /srv/app/vendor ./vendor

USER 10001:10001
STOPSIGNAL SIGQUIT
EXPOSE 9000
CMD ["php-fpm", "-F"]
```

## 2. PHP-FPM пул `docker/php/zz-prod.conf`

```ini
[global]
process_control_timeout = 30s
error_log = /proc/self/fd/2

[www]
user = app
group = app
listen = 9000

pm = static
pm.max_children = 16
pm.max_requests = 500

request_terminate_timeout = 30s
catch_workers_output = yes
decorate_workers_output = no
clear_env = yes
```

## 3. Четене на тайна от файл (`*_FILE`) с fallback към runtime env

```php
<?php

declare(strict_types=1);

function readSecret(string \$name): string
{
    filePath = getenv(name . '_FILE');
    if (is_string(\(filePath) &&\)filePath !== '') {
        if (!is_readable(\$filePath)) {
            throw new \RuntimeException(sprintf('Файлът с тайна за %s не е четим.', \$name));
        }

        \(content = file_get_contents(\)filePath);
        if (\(content === false \vert{}\vert{} trim(\)content) === '') {
            throw new \RuntimeException(sprintf('Празен файл с тайна за %s.', \$name));
        }

        return rtrim(\$content, "\(\r\\)n");
    }

    value = getenv(name);
    if (!is_string(\(value) \vert{}\vert{}\)value === '') {
        throw new \RuntimeException(sprintf('Липсва задължителна тайна: %s.', \$name));
    }

    return \$value;
}
```

---

[⬅️ 09-04-00. Multi-Stage Docker, PHP-FPM & Secrets Management: Концепции](09-04-00-Multi-Stage-Docker-PHP-FPM-And-Secrets-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-05-00. Zero-Downtime Migrations & Rollout: Концепции](09-05-00-Zero-Downtime-Migrations-And-Rollout-Concepts.md)

© 2026 Dev-Library / 09-04-01. Multi-Stage Docker, PHP-FPM & Secrets Management CheatSheet
