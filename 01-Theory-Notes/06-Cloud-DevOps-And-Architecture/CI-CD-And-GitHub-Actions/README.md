[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е CI/CD & GitHub Actions?](00-Intro-CI-CD-Basics.md)

---

# 🔄 CI/CD & GitHub Actions (`CI-CD-And-GitHub-Actions/`)

> **Резюме на модула:** Пълно ръководство за начинаещи по **Continuous Integration (CI)** и **Continuous Delivery / Deployment (CD)** с **GitHub Actions**. Ще научите как при всеки `git push` или Pull Request автоматично да компилирате кода, да пускате Unit/Integration тестове, да строите Docker Image и да го качвате в облака без ръчна намеса.

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Какво е CI/CD & GitHub Actions?](00-Intro-CI-CD-Basics.md)** — Житейската аналогия с поточната линия, разликата между CI, Continuous Delivery и Continuous Deployment, и визуална схема на Pipeline-а.

### Лекции (Теория + Подробно Коментиран YAML Синтаксис)
1. **Анатомия на GitHub Actions Workflow (`Triggers`, `Jobs`, `Steps`, `Runners`)**
   * [01-00. Теория: Как Работят `.github/workflows/*.yml`, Събития и Runners](01-00-GitHub-Actions-Anatomy.md)
   * [01-01. Синтаксис: Първи CI Workflow за .NET (Build, Test & Code Quality)](01-01-Syntax-DotNet-CI-Workflow.md)
2. **Docker Build & Push към Container Registry (GHCR / Docker Hub)**
   * [02-00. Теория: Автоматично Опаковане в Docker Image и Версиониране](02-00-Docker-Build-And-Registry-CI.md)
   * [02-01. Синтаксис: Workflow за Build & Push към GitHub Container Registry (GHCR)](02-01-Syntax-Docker-Push-Workflow.md)
3. **Continuous Deployment (CD) към Azure / Kubernetes & Environments**
   * [03-00. Теория: Среда `Staging` срещу `Production`, Approval Gates и Rollback](03-00-Continuous-Deployment-Strategies.md)
   * [03-01. Синтаксис: Автоматичен Deploy в Azure App Service / AKS](03-01-Syntax-CD-Deploy-Workflow.md)
4. **Сигурност на CI/CD, GitHub Secrets & OIDC (Без Пароли)**
   * [04-00. Теория: Управление на Тайни, OIDC Автентикация и Защита на Клоновете](04-00-CICD-Security-And-Secrets.md)
   * [04-01. Синтаксис: Работа със `secrets.*`, Caching и Matrix Builds](04-01-Syntax-Secrets-And-Caching.md)

### Инженерни Справочници (94–99)
* **[94. Етапи на Разработка и Чеклист за CI/CD Pipeline](94-Development-Stages-And-Checklist.md)** — Стъпка по стъпка от празно репо до напълно автоматизиран Deploy.
* **[95. Блок Схеми и Архитектурни Диаграми (CI/CD & GitOps)](95-Architecture-Diagrams-And-Flowcharts.md)** — Пълният път на един `git push` до продукционния сървър.
* **[96. Стратегии за Пускане (Blue-Green, Canary & Feature Flags)](96-Deployment-Strategies-BlueGreen-Canary.md)** — Как пускаме нови версии с нулев риск.
* **[97. GitHub Actions YAML & Expressions Cheat Sheet](97-Category-Cheat-Sheet.md)** — Бърз справочник с готови блокове и синтаксис.
* **[98. Common Errors, Broken Pipelines & Fixes](98-Common-Errors-And-Fixes.md)** — Най-честите грешки при YAML, права (`permissions`) и кеширане.
* **[99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)** — Въпроси за DevOps и Backend интервюта.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е CI/CD & GitHub Actions?](00-Intro-CI-CD-Basics.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
