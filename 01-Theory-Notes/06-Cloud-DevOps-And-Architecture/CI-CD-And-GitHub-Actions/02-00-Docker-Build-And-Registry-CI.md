[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 01-01. Първи CI Workflow за .NET — Syntax](01-01-Syntax-DotNet-CI-Workflow.md) | [➡️ Следваща: 02-01. Workflow за Build & Push към GHCR — Syntax](02-01-Syntax-Docker-Push-Workflow.md)

---

# 🔄 02-00. Автоматично Опаковане в Docker Image и Версиониране (Теория)

> **Резюме:** След като тестовете преминат успешно, следващата стъпка в CI конвейера е да опаковаме приложението в **Docker Image** и да го качим в облачен регистър — най-удобно в **GitHub Container Registry (`ghcr.io`)**, който е вграден директно в GitHub и използва вградения **`GITHUB_TOKEN`** без да управлявате външни пароли.

---

## 1. Как Работи Автоматичният Docker Build & Push? (Схема)

```text
  [ GitHub Runner (ubuntu-latest) ]                  [ GitHub Container Registry ]
                                                             (ghcr.io)
  ┌───────────────────────────────┐
  │ 1. Изпълнява:                 │   2. Качва образа    ┌──────────────────────────┐
  │    docker build -f Dockerfile ├─────────────────────►│ ghcr.io/user/shop-api    │
  │                               │   с два тага:        │  • :sha-9f2a1b4 (уникален)│
  │    (Ползва слойния кеш на     │                      │  • :latest (най-новият)  │
  │     GitHub Actions за бързина)│                      └────────────┬─────────────┘
  └───────────────────────────────┘                                   │
                                                                      ▼
                                                       Готов за изтегляне от
                                                       Kubernetes или Azure!
```

---

## 2. Защо Никога Не Разчитаме Само на Таг `:latest`?

Когато CI системата строи нов образ при всеки `git push`, тя му слага **уникален етикет (Tag)** — най-често първите 7 символа от Git Commit Hash-а (напр. `sha-9f2a1b4`) или номера на версията (`v1.2.0`):
1. **Проследимост:** Винаги знаете точно кой ред код върви в продукция в момента.
2. **Мигновен Rollback:** Ако версия `sha-9f2a1b4` има проблем, в Kubernetes казвате *„Върни предишния таг `sha-8c1d0e2`“* — и старият образ стои непокътнат в регистъра!
3. **Кеширане на слоевете (`cache-from: type=gha`):** Сграждането на Docker образ на празна машина иначе би отнело 3–4 минути всеки път. С вградения GitHub Actions Cache (`type=gha`) непроменените слоеве (като `dotnet restore`) се зареждат за **10–15 секунди**.

---

## 3. Защо Избираме GitHub Container Registry (`ghcr.io`)?

* **Нулева конфигурация на пароли:** Във всеки Workflow GitHub автоматично създава временен токен **`${{ secrets.GITHUB_TOKEN }}`**. Когато му дадете право `packages: write`, той може директно да качва образи във вашия акаунт в `ghcr.io`.
* **Всичко на едно място:** Образите се появяват в секция **Packages** на вашето GitHub репозитори, веднага до кода ви.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 01-01. Първи CI Workflow за .NET — Syntax](01-01-Syntax-DotNet-CI-Workflow.md) | [➡️ Следваща: 02-01. Workflow за Build & Push към GHCR — Syntax](02-01-Syntax-Docker-Push-Workflow.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
