[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 01-00. Анатомия на GitHub Actions Workflow](01-00-GitHub-Actions-Anatomy.md) | [➡️ Следваща: 02-00. Автоматично Опаковане в Docker Image](02-00-Docker-Build-And-Registry-CI.md)

---

# 🔄 01-01. Първи CI Workflow за .NET — Syntax (`.github/workflows/ci.yml`)

> **Резюме:** Пълен, готов за директно поставяне в репото **`.github/workflows/ci.yml`** файл за **ASP.NET Core / .NET 9** проект, който автоматично компилира решението (`.sln`), проверява форматирането и пуска всички тестове при всеки Pull Request или `push` към `main`.

---

## 1. Къде Точно се Създава Файлът?

В главната папка на вашия проект създайте папка **`.github`**, вътре в нея папка **`workflows`**, и вътре файла **`ci.yml`**:

```text
MyShopSolution/
├── .github/
│   └── workflows/
│       └── ci.yml          <-- Точно тук!
├── src/
│   └── ShopApp.WebApi/
├── tests/
│   └── ShopApp.UnitTests/
└── MyShopSolution.sln
```

---

## 2. Пълен Код на `.github/workflows/ci.yml` с Подробни Коментари

```yaml
# Файл: .github/workflows/ci.yml
name: .NET CI (Build & Test)

# ==============================================================================
# 1. КОГА ДА СЕ СТАРТИРА ТОЗИ WORKFLOW? (Triggers)
# ==============================================================================
on:
  push:
    branches: [ "main", "develop" ]   # При директен push в main или develop
  pull_request:
    branches: [ "main", "develop" ]   # При отваряне или обновяване на Pull Request към тях
  workflow_dispatch:                  # Добавя бутон "Run workflow" в GitHub за ръчно пускане!

# Права на автоматичния GITHUB_TOKEN (Добра практика за сигурност: минимални права)
permissions:
  contents: read

# ==============================================================================
# 2. ЗАДАЧИ (Jobs)
# ==============================================================================
jobs:
  build-and-test:
    name: Build & Run Unit Tests
    runs-on: ubuntu-latest            # Пуска чиста Ubuntu Linux виртуална машина

    steps:
      # Стъпка 1: Изтегля изходния код на проекта върху Runner машината
      - name: 1. Checkout repository code
        uses: actions/checkout@v4

      # Стъпка 2: Инсталира .NET 9 SDK (и автоматично кешира NuGet пакетите за бързина!)
      - name: 2. Setup .NET 9 SDK
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '9.0.x'
          cache: true                 # Включва автоматично кеширане на NuGet пакетите!

      # Стъпка 3: Възстановява всички NuGet пакети за целия Solution
      - name: 3. Restore NuGet dependencies
        run: dotnet restore

      # Стъпка 4: Компилира проекта в Release режим (--no-restore пести време, защото вече ги свалихме)
      - name: 4. Build solution
        run: dotnet build --configuration Release --no-restore

      # Стъпка 5: Изпълнява всички тестови проекти (*.Tests.csproj)
      # Ако дори 1 тест падне, целият Workflow светва в ЧЕРВЕНО и блокира Pull Request-а!
      - name: 5. Run automated tests
        run: dotnet test --configuration Release --no-build --verbosity normal
```

---

## 3. Как да Проверите Резултата в GitHub?

1. Направете `git add .github/workflows/ci.yml`, `git commit -m "Add .NET CI workflow"` и `git push`.
2. Отворете вашето репозитори в браузъра и кликнете върху таба **Actions** най-отгоре.
3. Ще видите изпълнението в реално време:
   * 🟡 **Жълто въртящо се кръгче:** В момента се компилира или тества.
   * 🟢 **Зелена отметка:** Всички тестове са минали успешно.
   * 🔴 **Червен хикс:** Компилацията или някой тест е се провалил (кликнете върху стъпката, за да видите точната грешка).

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 01-00. Анатомия на GitHub Actions Workflow](01-00-GitHub-Actions-Anatomy.md) | [➡️ Следваща: 02-00. Автоматично Опаковане в Docker Image](02-00-Docker-Build-And-Registry-CI.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
