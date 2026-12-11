[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 04-00. Сигурност на CI/CD, GitHub Secrets & OIDC](04-00-CICD-Security-And-Secrets.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

---

# 🔄 04-01. Работа със `secrets.*`, OIDC, Caching & Matrix Builds — Syntax

> **Резюме:** Практически синтаксис за използване на **GitHub Secrets & Variables**, влизане в **Azure** чрез **OIDC без пароли**, ускоряване на билда чрез **`actions/cache`** и тестване на няколко версии едновременно с **Matrix Strategy**.

---

## 1. Влизане в Azure чрез OIDC (Без Пароли в Secrets)

За да използвате OIDC, трябва да зададете разрешение **`id-token: write`** в YAML файла и да използвате стандартния `azure/login@v2`:

```yaml
# Откъс от .github/workflows/azure-oidc-deploy.yml
permissions:
  id-token: write               # ЗАДЪЛЖИТЕЛНО за OIDC автентикация без пароли!
  contents: read

jobs:
  deploy-to-azure:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      # Влиза в Azure само чрез ID-тата (без Client Secret / парола!)
      - name: Azure Login via OIDC
        uses: azure/login@v2
        with:
          client-id: \${{ secrets.AZURE_CLIENT_ID }}
          tenant-id: \${{ secrets.AZURE_TENANT_ID }}
          subscription-id: \${{ secrets.AZURE_SUBSCRIPTION_ID }}

      # Пример: Изпълняване на Azure CLI команда с нечувствителна променлива (vars.*)
      - name: Verify Azure Web App status
        run: |
          az webapp show --name "\({{ vars.AZURE_WEBAPP_NAME }}" --resource-group "\){{ vars.AZURE_RG }}" --query state
```

---

## 2. Подаване на Тайни към Тестове (`env:` + `secrets.*`)

Никога не слагайте пароли директно в командата `run: dotnet test --password ...`, защото аргументите могат да се видят в списъка с процеси. Подавайте ги като **Environment Variables**:

```yaml
      - name: Run Integration Tests with Secret Connection String
        env:
          # Стойността се маскира автоматично с '***' в логовете на GitHub!
          ConnectionStrings__DefaultConnection: \${{ secrets.TEST_DB_CONNECTION_STRING }}
          JwtSettings__SecretKey: \${{ secrets.TEST_JWT_KEY }}
        run: dotnet test tests/ShopApp.IntegrationTests --configuration Release
```

---

## 3. Matrix Builds (Тестване на Няколко Версии и ОС Едновременно)

Ако създавате библиотека (NuGet или npm пакет) и искате да сте сигурни, че работи на **Linux и Windows**, както и на **.NET 8 и .NET 9**, не копирайте Job-а 4 пъти — използвайте **`strategy.matrix`**:

```yaml
jobs:
  multi-platform-test:
    # Този блок автоматично ще стартира 4 паралелни машини (2 ОС x 2 версии на .NET)!
    strategy:
      fail-fast: false          # Ако една комбинация падне, останалите продължават, за да видим всички грешки
      matrix:
        os: [ ubuntu-latest, windows-latest ]
        dotnet-version: [ '8.0.x', '9.0.x' ]

    runs-on: \${{ matrix.os }}

    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET  matrix.dotnet-version on {{ matrix.os }}
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: \${{ matrix.dotnet-version }}

      - name: Run Tests
        run: dotnet test --configuration Release
```

---

## 4. Кеширане на Зависимости (`actions/cache@v4`)

За .NET и Node.js вграденият параметър `cache: true` в `setup-dotnet` и `setup-node` върши чудесна работа, но ако искате да кеширате произволна папка (напр. Playwright браузъри за E2E тестове), използвайте `actions/cache@v4`:

```yaml
      - name: Cache Playwright browsers
        uses: actions/cache@v4
        with:
          path: ~/.cache/ms-playwright
          # Ключът се променя само когато се промени .csproj файлът!
          key:  runner.os -playwright-{{ hashFiles('**/*.csproj') }}
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 04-00. Сигурност на CI/CD, GitHub Secrets & OIDC](04-00-CICD-Security-And-Secrets.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
