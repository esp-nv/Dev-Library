[⬅️ 12-04-00. CI/CD pipeline и Expand–Contract: порти за качество, сглобяване на образа и миграции без прекъсване](12-04-00-CICD-Pipeline-And-Expand-Contract.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-05-00. Production Readiness Checklist, SLO и Runbook](12-05-00-Production-Readiness-SLO-And-Runbook.md)

---

# 12-04-01. CI/CD и Expand–Contract CheatSheet (Синтаксис)

## 1. `.github/workflows/ci-cd.yml`

```yaml
name: ci-cd

on:
  push:
    branches: [main]
  pull_request:

permissions:
  contents: read

jobs:
  verify:
    runs-on: ubuntu-latest
    services:
      postgres:
        image: postgres:16-alpine
        env:
          POSTGRES_DB: orderflow_test
          POSTGRES_USER: postgres
          POSTGRES_PASSWORD: secret
        ports:
          - 5432:5432
        options: >-
          --health-cmd="pg_isready -U postgres"
          --health-interval=5s
          --health-timeout=3s
          --health-retries=10

    steps:
      - uses: actions/checkout@v4
      - uses: shivammathur/setup-php@v2
        with:
          php-version: '8.3'
          extensions: pdo_pgsql, redis, intl
          coverage: none

      - run: composer validate --strict
      - run: composer install --no-interaction --prefer-dist --no-progress
      - run: composer audit --locked
      - run: vendor/bin/phpstan analyse --level=max
      - run: vendor/bin/phpunit --testsuite Unit,Architecture
      - run: vendor/bin/phpunit --testsuite Integration
        env:
          DATABASE_URL: pgsql://postgres:secret@127.0.0.1:5432/orderflow_test

  build:
    needs: verify
    if: github.event_name == 'push' && github.ref == 'refs/heads/main'
    runs-on: ubuntu-latest
    permissions:
      contents: read
      packages: write
    steps:
      - uses: actions/checkout@v4
      - uses: docker/login-action@v3
        with:
          registry: ghcr.io
          username: \${{ github.actor }}
          password: \${{ secrets.GITHUB_TOKEN }}
      - uses: docker/build-push-action@v6
        with:
          context: .
          push: true
          tags: ghcr.io/ github.repository :{{ github.sha }}
```

## 2. Multi-stage `Dockerfile` и `deploy/php/opcache.ini`

```dockerfile
FROM composer:2.8 AS vendor
WORKDIR /app
COPY composer.json composer.lock ./
RUN composer install \
    --no-dev \
    --prefer-dist \
    --no-interaction \
    --optimize-autoloader \
    --classmap-authoritative

FROM php:8.3-fpm-alpine AS runtime
RUN apk add --no-cache libpq icu-libs \
    && apk add --no-cache --virtual .build-deps libpq-dev icu-dev \$PHPIZE_DEPS \
    && docker-php-ext-install pdo_pgsql intl opcache \
    && apk del .build-deps

WORKDIR /app
COPY --from=vendor /app/vendor ./vendor
COPY deploy/php/opcache.ini /usr/local/etc/php/conf.d/opcache.ini
COPY deploy/php/zz-production.conf /usr/local/etc/php-fpm.d/zz-production.conf
COPY bin ./bin
COPY config ./config
COPY migrations ./migrations
COPY public ./public
COPY src ./src

USER www-data
```

```ini
opcache.enable=1
opcache.enable_cli=1
opcache.memory_consumption=192
opcache.interned_strings_buffer=16
opcache.max_accelerated_files=20000
opcache.validate_timestamps=0
```

## 3. Expand–Contract SQL шаблони (PostgreSQL 16+)

```sql
-- Предпазен таймаут, за да не се нареди DDL заявка зад дълга транзакция
SET lock_timeout = '2s';
SET statement_timeout = '5s';

-- 1. Expand: нова nullable колона (само промяна на метаданните)
ALTER TABLE orders
    ADD COLUMN customer_note TEXT;

-- 2. Backfill на малки партиди (повтаря се до row_count = 0)
WITH batch AS (
    SELECT id
    FROM orders
    WHERE customer_note IS NULL
      AND note IS NOT NULL
    ORDER BY id
    LIMIT 1000
    FOR UPDATE SKIP LOCKED
)
UPDATE orders target
SET customer_note = target.note
FROM batch
WHERE target.id = batch.id;

-- 3. Индекс без блокиране на записите (изпълнява се извън транзакция)
CREATE INDEX CONCURRENTLY idx_orders_tenant_customer_note
    ON orders (tenant_id, id)
    WHERE customer_note IS NOT NULL;

-- 4. Ново CHECK ограничение в две стъпки без сканиране под тежка ключалка
ALTER TABLE orders
    ADD CONSTRAINT chk_orders_customer_note_len
    CHECK (char_length(customer_note) <= 1000) NOT VALID;

ALTER TABLE orders
    VALIDATE CONSTRAINT chk_orders_customer_note_len;

-- 5. Contract: отделен release, след като старият код вече не чете и не пише note
ALTER TABLE orders
    DROP COLUMN note;
```

## 4. Проверка за невалиден индекс след `CONCURRENTLY`

```sql
SELECT relname AS index_name,
       indisvalid
FROM pg_index
JOIN pg_class ON pg_class.oid = pg_index.indexrelid
WHERE NOT indisvalid;
```

---

[⬅️ 12-04-00. CI/CD pipeline и Expand–Contract: порти за качество, сглобяване на образа и миграции без прекъсване](12-04-00-CICD-Pipeline-And-Expand-Contract.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-05-00. Production Readiness Checklist, SLO и Runbook](12-05-00-Production-Readiness-SLO-And-Runbook.md)

© 2026 Dev-Library / 12-04-01. CI/CD и Expand–Contract CheatSheet
