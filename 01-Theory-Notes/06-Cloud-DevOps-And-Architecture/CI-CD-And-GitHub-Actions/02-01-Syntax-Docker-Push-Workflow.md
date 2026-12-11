[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 02-00. Автоматично Опаковане в Docker Image](02-00-Docker-Build-And-Registry-CI.md) | [➡️ Следваща: 03-00. Стратегии за Continuous Deployment (CD)](03-00-Continuous-Deployment-Strategies.md)

---

# 🔄 02-01. Workflow за Build & Push към GHCR — Syntax

> **Резюме:** Готов за копиране GitHub Actions Workflow, който първо пуска тестовете, а след това (само при `push` в `main`) компилира вашия `Dockerfile` с кеширане и качва готовия образ в **GitHub Container Registry (`ghcr.io`)**.

---

## 1. Пълен Код на `.github/workflows/docker-ci.yml` с Коментари

```yaml
# Файл: .github/workflows/docker-ci.yml
name: CI — Test & Push Docker Image

on:
  push:
    branches: [ "main" ]              # Качваме нов образ в регистъра само от главния клон!
  pull_request:
    branches: [ "main" ]              # При Pull Request само тестваме и проверяваме билда (без push)

# Променливи, достъпни за всички стъпки във файла
env:
  REGISTRY: ghcr.io
  # Автоматично взима името на вашето репозитори с малки букви (напр. ivan/myshop-api)
  IMAGE_NAME: \${{ github.repository }}

jobs:
  # ============================================================================
  # JOB 1: Компилиране и автоматични тестове
  # ============================================================================
  test:
    name: Run .NET Tests
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '9.0.x'
          cache: true
      - run: dotnet test --configuration Release

  # ============================================================================
  # JOB 2: Изграждане и качване на Docker Image (чака Job 1 да е зелен!)
  # ============================================================================
  build-and-push-docker:
    name: Build & Push Docker Image
    needs: test                       # ВАЖНО: Не строи Docker образ, ако тестовете са паднали!
    runs-on: ubuntu-latest

    # Разрешения, необходими на вградения GITHUB_TOKEN да качва пакети в ghcr.io
    permissions:
      contents: read
      packages: write

    steps:
      - name: 1. Checkout code
        uses: actions/checkout@v4

      # Настройва Docker Buildx (нужен за модерно кеширане и multi-platform образи)
      - name: 2. Set up Docker Buildx
        uses: docker/setup-buildx-action@v3

      # Влиза в ghcr.io с автоматичния токен на GitHub (не се изискват ръчни пароли!)
      - name: 3. Log in to GitHub Container Registry
        if: github.event_name != 'pull_request'
        uses: docker/login-action@v3
        with:
          registry: \${{ env.REGISTRY }}
          username: \${{ github.actor }}
          password: \${{ secrets.GITHUB_TOKEN }}

      # Автоматично генерира интелигентни тагове за образа (напр. :sha-a1b2c3d и :latest)
      - name: 4. Extract Docker metadata (tags & labels)
        id: meta
        uses: docker/metadata-action@v5
        with:
          images: \${{ env.REGISTRY }}/\${{ env.IMAGE_NAME }}
          tags: |
            type=sha,prefix=sha-
            type=raw,value=latest,enable={{is_default_branch}}

      # Компилира Dockerfile и качва образа в регистъра (при PR само тества компилацията!)
      - name: 5. Build and push Docker image
        uses: docker/build-push-action@v6
        with:
          context: .
          file: ./Dockerfile
          # Качва образа САМО ако не е Pull Request
          push: \${{ github.event_name != 'pull_request' }}
          tags: \${{ steps.meta.outputs.tags }}
          labels: \${{ steps.meta.outputs.labels }}
          # Използва вградения кеш на GitHub Actions за светкавично компилиране
          cache-from: type=gha
          cache-to: type=gha,mode=max
```

---

## 2. Как да Изтеглите Готовия Образ на Вашия Компютър или Сървър?

След като Workflow-ът приключи успешно, можете да изтеглите и стартирате образа навсякъде:

```bash
# Изтегляне на най-новия образ от GitHub Container Registry
docker pull ghcr.io/<вашето-потребителско-име>/<име-на-репото>:latest

# Или изтегляне на точно определен commit по неговия SHA таг
docker pull ghcr.io/<вашето-потребителско-име>/<име-на-репото>:sha-a1b2c3d
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 02-00. Автоматично Опаковане в Docker Image](02-00-Docker-Build-And-Registry-CI.md) | [➡️ Следваща: 03-00. Стратегии за Continuous Deployment (CD)](03-00-Continuous-Deployment-Strategies.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
