[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 04-01. Работа със `secrets.*`, OIDC, Caching & Matrix Builds — Syntax](04-01-Syntax-Secrets-And-Caching.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

---

# ✅ 94. Етапи на Разработка и Чеклист за CI/CD Pipeline (Step-by-Step)

> **Резюме:** Практически наръчник стъпка по стъпка: как да изградите сигурен, бърз и напълно автоматизиран CI/CD конвейер в GitHub Actions — от първия Pull Request тест до защитено внедряване в Production.

---

## 1. Шестте Етапа на Изграждане на CI/CD

### Етап 1: Базов CI за Pull Requests (`.github/workflows/ci.yml`)
1. Създайте папка `.github/workflows/` в корена на репозиторито.
2. Добавете `ci.yml`, който при всеки `pull_request` към `main` изпълнява `dotnet restore`, `dotnet build --configuration Release` и `dotnet test`.
3. Включете кеширане на пакетите (`cache: true`), за да падне времето за изпълнение под 1 минута.

### Етап 2: Защита на Главния Клон (`Branch Protection`)
1. В GitHub отворете **Settings $\rightarrow$ Branches $\rightarrow$ Add branch protection rule** за `main`.
2. Включете **Require a pull request before merging** и **Require status checks to pass before merging** (изберете вашия CI Job).

### Етап 3: Автоматично Опаковане в Docker Image
1. Добавете `Dockerfile` и `.dockerignore` в проекта.
2. Добавете Job с `docker/build-push-action@v6`, който качва образа в **GHCR (`ghcr.io`)** само при `push` в `main`, маркиран с уникален `:sha-...` таг.

### Етап 4: Настройка на Среди (`GitHub Environments`) и Тайни
1. Създайте среди `staging` и `production` в **Settings $\rightarrow$ Environments**.
2. Сложете **Required reviewers** върху `production`, за да не може нито една версия да стигне до реалните клиенти без одобрение.
3. Конфигурирайте **OIDC** връзка с Azure или AWS (или добавете криптирани `secrets.*`).

### Етап 5: Continuous Deployment (CD) + Smoke Test
1. Свържете CD Job-а да качва новия образ първо в `staging`.
2. Добавете автоматична `curl --fail` проверка (Smoke Test) към `/health` ендпойнта след качването.

### Етап 6: Автоматичен Rollback и Известия
1. Добавете `kubectl rollout undo` (или аналог в облака), ако новата версия не стане зелена в рамките на 2 минути.
2. Настройте известия в Slack / Microsoft Teams при неуспешен Deploy.

---

## 2. Финален Чеклист Преди Стартиране на Продукционен Pipeline

- [ ] **Минимални права (`permissions`):** Ограничен ли е `GITHUB_TOKEN` само до нужните права (напр. `contents: read`)?
- [ ] **Фиксирани версии на Actions:** Използват ли всички външни действия стабилна версия (`actions/checkout@v4`), а не `@master`?
- [ ] **Zero Secrets in Logs:** Подават ли се всички пароли през `secrets.*` в секция `env:`, а не като аргументи в командния ред?
- [ ] **Concurrency защита:** Добавен ли е блок `concurrency:`, за да не се блъскат два едновременни Deploy-а в един и същи клон?
- [ ] **Smoke Test след Deploy:** Проверява ли конвейерът автоматично дали приложението отговаря с `200 OK` след обновяване?

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 04-01. Работа със `secrets.*`, OIDC, Caching & Matrix Builds — Syntax](04-01-Syntax-Secrets-And-Caching.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
