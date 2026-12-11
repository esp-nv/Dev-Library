[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 03-01. Автоматичен Deploy в Kubernetes / Azure — Syntax](03-01-Syntax-CD-Deploy-Workflow.md) | [➡️ Следваща: 04-01. Работа със `secrets.*`, Caching и Matrix Builds — Syntax](04-01-Syntax-Secrets-And-Caching.md)

---

# 🔄 04-00. Сигурност на CI/CD, GitHub Secrets & OIDC (Теория)

> **Резюме:** Автоматизираният конвейер има нужда от достъп до облака (Azure / AWS), бази данни и регистри за контейнери. Никога не записваме пароли или ключове директно в YAML файловете! За целта използваме **GitHub Secrets**, **Branch Protection Rules** и модерния индустриален стандарт **OIDC (OpenID Connect)**, който позволява на GitHub Actions да влиза в Azure или AWS **без да пазите никакви постоянни пароли**.

---

## 1. Трите Нива на Конфигурация в GitHub

| Вид променлива | Къде се задава? | Вижда ли се в логовете? | За какво се използва? |
| :--- | :--- | :--- | :--- |
| **`env:` в YAML файла** | Директно в `.github/workflows/*.yml` | Да | Публични настройки (напр. `DOTNET_VERSION: '9.0.x'`) |
| **`Variables` (`vars.*`)** | Settings → Secrets and variables → **Variables** | Да | Нечувствителни настройки за средата (напр. `AZURE_WEBAPP_NAME`, `AWS_REGION`) |
| **`Secrets` (`secrets.*`)** | Settings → Secrets and variables → **Secrets** | **НЕ (Маскира се с `***`)** | Пароли, API ключове, Connection Strings, `KUBE_CONFIG` |

---

## 2. Как Работи OIDC (Влизане в Azure / AWS Без Пароли)?

Преди години програмистите генерираха постоянни пароли (Service Principal Secrets / AWS Access Keys) и ги слагаха в GitHub Secrets. Проблемът е, че тези пароли могат да изтекат или да изтекат по давност.

**Модерното решение — OpenID Connect (OIDC):**
GitHub и облакът (Azure / AWS) си изграждат **взаимно доверие (Federated Identity)**. При всяко пускане на Workflow-а GitHub издава временен токен, валиден само за 5 минути:

```text
  [ GitHub Actions Runner ]                                   [ Azure / AWS Cloud ]
             │                                                          │
             │ 1. "Здравей, аз съм repo: ivan/myshop, клон: main"       │
             │    (Изпраща краткотраен криптиран OIDC JWT токен)        │
             ├─────────────────────────────────────────────────────────►│
             │                                                          │ 2. Проверява в Trust Policy:
             │                                                          │    "Наистина ли е ivan/myshop?"
             │ 3. Връща временен Access Token (валиден 10 мин)          │
             │◄─────────────────────────────────────────────────────────┤
             │                                                          │
             │ 4. Качва приложението в облака (0 постоянни пароли!)     │
             ├─────────────────────────────────────────────────────────►│
```

---

## 3. Задължителна Защита на Клоновете (`Branch Protection Rules`)

Ако всеки може да направи `git push` директно в `main`, никой CI тест няма да го спре преди да счупи продукцията. Затова в **Settings $\rightarrow$ Branches** настройваме правило за клон **`main`**:
1. **Require a pull request before merging:** Забранява директен `git push` в `main` — всички промени минават през Pull Request.
2. **Require status checks to pass before merging:** Бутонът **„Merge pull request“** остава заключен, докато CI Workflow-ът (`Build & Run Unit Tests`) не светне в зелено!
3. **Защита срещу опасни Pull Requests от външни хора (Forks):** По подразбиране GitHub **не подава** вашите `secrets.*` към Pull Request-и, отворени от външни форкове, за да не може злонамерен потребител да отпечата паролите ви в логовете.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 03-01. Автоматичен Deploy в Kubernetes / Azure — Syntax](03-01-Syntax-CD-Deploy-Workflow.md) | [➡️ Следваща: 04-01. Работа със `secrets.*`, Caching и Matrix Builds — Syntax](04-01-Syntax-Secrets-And-Caching.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
