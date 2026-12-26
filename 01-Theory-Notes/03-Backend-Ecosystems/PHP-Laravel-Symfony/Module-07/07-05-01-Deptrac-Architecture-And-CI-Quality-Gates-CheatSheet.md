[⬅️ 07-05-00. Deptrac & CI Quality Gates: Концепции](07-05-00-Deptrac-And-CI-Quality-Gates-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-96. PHP Testing, Static Analysis & Quality Gates Оптимизации](07-96-Performance-And-Optimizations.md)

---

# 07-05-01. Deptrac Architecture & CI Quality Gates CheatSheet

**Цел:** Готова конфигурация `deptrac.yaml`, обединени `composer.json` скриптове и GitHub Actions workflow с кеш за Composer и PHPStan плюс PostgreSQL service контейнер.

## 1. Конфигурация `deptrac.yaml`

```yaml
deptrac:
  paths:
    - ./src
  layers:
    - name: Domain
      collectors:
        - type: directory
          value: src/Domain/.*
    - name: Application
      collectors:
        - type: directory
          value: src/Application/.*
    - name: Infrastructure
      collectors:
        - type: directory
          value: src/Infrastructure/.*
  ruleset:
    Domain:
    Application:
      - Domain
    Infrastructure:
      - Application
      - Domain
```

## 2. Единни quality gate скриптове в `composer.json`

```json
{
  "scripts": {
    "cs:check": "php-cs-fixer fix --dry-run --diff",
    "stan": "phpstan analyse --memory-limit=512M",
    "rector:check": "rector process --dry-run",
    "arch": "deptrac analyse --fail-on-uncovered",
    "test:unit": "phpunit --testsuite=unit --order-by=random",
    "test:integration": "paratest --testsuite=integration --processes=4",
    "check": [
      "@cs:check",
      "@stan",
      "@rector:check",
      "@arch",
      "@test:unit"
    ]
  }
}
```

## 3. GitHub Actions workflow (`.github/workflows/ci.yml`)

```yaml
name: CI

on:
  push:
    branches: [main]
  pull_request:

jobs:
  quality:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: shivammathur/setup-php@v2
        with:
          php-version: '8.3'
          extensions: pdo_pgsql, intl
          coverage: none
      - uses: actions/cache@v4
        with:
          path: |
            vendor
            var/cache/phpstan
          key: php83-\${{ hashFiles('composer.lock', 'phpstan.neon') }}
      - run: composer install --prefer-dist --no-progress
      - run: composer check

  integration:
    runs-on: ubuntu-latest
    services:
      postgres:
        image: postgres:16-alpine
        env:
          POSTGRES_PASSWORD: postgres
          POSTGRES_DB: app_test
        ports:
          - 5432:5432
        options: >-
          --health-cmd="pg_isready -U postgres"
          --health-interval=5s
          --health-timeout=3s
          --health-retries=10
    env:
      TEST_DB_HOST: 127.0.0.1
      TEST_DB_PORT: '5432'
      TEST_DB_USER: postgres
      TEST_DB_PASS: postgres
    steps:
      - uses: actions/checkout@v4
      - uses: shivammathur/setup-php@v2
        with:
          php-version: '8.3'
          extensions: pdo_pgsql
          coverage: none
      - run: composer install --prefer-dist --no-progress
      - run: vendor/bin/phpunit --testsuite=integration
```

---

[⬅️ 07-05-00. Deptrac & CI Quality Gates: Концепции](07-05-00-Deptrac-And-CI-Quality-Gates-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-96. PHP Testing, Static Analysis & Quality Gates Оптимизации](07-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / 07-05-01. Deptrac Architecture & CI Quality Gates CheatSheet
