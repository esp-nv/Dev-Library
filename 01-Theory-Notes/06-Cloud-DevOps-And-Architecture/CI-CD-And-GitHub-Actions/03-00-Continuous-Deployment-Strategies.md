[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 02-01. Workflow за Build & Push към GHCR — Syntax](02-01-Syntax-Docker-Push-Workflow.md) | [➡️ Следваща: 03-01. Автоматичен Deploy в Kubernetes / Azure — Syntax](03-01-Syntax-CD-Deploy-Workflow.md)

---

# 🔄 03-00. Continuous Deployment (CD), Среди и Approval Gates (Теория)

> **Резюме:** След като **CI** конвейерът е компилирал кода, пуснал е тестовете и е качил новия Docker Image в регистъра (`ghcr.io`), идва ред на **CD (Continuous Delivery / Deployment)** — автоматичното качване на новата версия върху реалните сървъри. За да не рискуваме реалните клиенти, използваме **GitHub Environments** (`Staging` и `Production`) с ръчно одобрение (**Approval Gate**) и автоматична проверка на здравето (**Smoke Test**).

---

## 1. Пътят на Новата Версия през Средите (Environments)

```text
  [ Docker Image качен в ghcr.io (:sha-9f2a1b4) ]
                        │
                        ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│ ЕТАП 1: ENVIRONMENT "staging" (Автоматично качване без чакане)              │
│  • Качва версия sha-9f2a1b4 на тестовия сървър                              │
│  • Изпълнява Smoke Test (проверява дали GET /health връща 200 OK)           │
└──────────────────────────────────────┬──────────────────────────────────────┘
                                       │
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│ ЕТАП 2: APPROVAL GATE (Защита на Production в GitHub Environments)          │
│  • Pipeline-ът спира на пауза и изпраща известие на Team Lead / DevOps      │
│  • Човек преглежда Staging и натиска бутон "Review deployments -> Approve"  │
└──────────────────────────────────────┬──────────────────────────────────────┘
                                       │ След натискане на Approve
                                       ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│ ЕТАП 3: ENVIRONMENT "production" (Живият сървър с реални клиенти)           │
│  • Обновява Kubernetes Deployment или Azure App Service без прекъсване      │
│  • Ако Smoke Test-ът в Production се провали ──► Автоматичен Rollback!      │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. Какво Представляват `GitHub Environments`?

В настройките на вашето GitHub репозитори (**Settings $\rightarrow$ Environments**) можете да създадете логически среди като `staging` и `production`. Всяка среда ви дава три огромни предимства:
1. **Изолирани тайни (Environment Secrets):** Средата `staging` има своя `DATABASE_URL` (към тестовата база), а средата `production` има своята реална `DATABASE_URL` (към клиентската база) — без да сменяте нито един ред в YAML кода!
2. **Required Reviewers (Ръчно одобрение):** За среда `production` слагате отметка, че само определени хора от екипа могат да одобрят пускането.
3. **Deployment History:** Виждате точна история коя версия кога е била пусната в `production` и от кого.

---

## 3. Push-Based CD срещу Pull-Based GitOps (ArgoCD / Flux)

В индустрията има два начина да обновите Kubernetes клъстер:

| Подход | Как работи? | Кога се използва? |
| :--- | :--- | :--- |
| **Push-Based CD** *(GitHub Actions)* | GitHub Actions се свързва директно с клъстера и изпълнява `kubectl set image` или `helm upgrade` | За малки и средни екипи, бърз старт и директна интеграция с Azure/AWS |
| **Pull-Based GitOps** *(ArgoCD / Flux)* | GitHub Actions само сменя номера на версията в един Git файл (`values.yaml`), а агент вътре в Kubernetes (**ArgoCD**) сам дърпа промяната | За големи продукционни клъстери (по-висока сигурност, защото GitHub няма директен достъп до клъстера) |

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 02-01. Workflow за Build & Push към GHCR — Syntax](02-01-Syntax-Docker-Push-Workflow.md) | [➡️ Следваща: 03-01. Автоматичен Deploy в Kubernetes / Azure — Syntax](03-01-Syntax-CD-Deploy-Workflow.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
