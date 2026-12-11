[⬅️ Предишна: 02-01. Синтаксис: Работа с Amazon S3 от C# (AWSSDK.S3) & AWS CLI](02-01-Syntax-CSharp-S3-Bucket.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 03-01. Синтаксис: IAM Policies & C# AWS Secrets Manager](03-01-Syntax-IAM-Policies-And-Secrets.md)

---

# 🟠 03-00. Сигурност и Достъп: AWS IAM & Secrets Manager

> **Резюме:** В AWS сигурността се управлява централно от **AWS IAM (Identity and Access Management)**. Златното правило в облака е: **никога не записвайте Access Keys, пароли за бази данни или API ключове в кода или `appsettings.json`** — вместо това използвайте **IAM Roles** и **AWS Secrets Manager**.

---

## 1. Четирите Стълба на AWS IAM

```text
┌─────────────────────────────────────────────────────────────────────────┐
│                          AWS IAM Архитектура                            │
├────────────────────┬────────────────────┬───────────────────────────────┤
│     IAM Users      │     IAM Groups     │          IAM Roles            │
│  (Реални хора)     │  (Екипи/Отдели)    │    (Услуги и Контейнери)      │
├────────────────────┼────────────────────┼───────────────────────────────┤
│ • Програмисти      │ • Developers       │ • EC2 / ECS Fargate Task      │
│ • DevOps инженери  │ • DevOpsAdmins     │ • AWS Lambda функция          │
│ • Задължителен MFA │ • ReadOnlyAuditors │ • Временни токени (без ключове)│
└────────────────────┴────────────────────┴───────────────────────────────┘
                                  │
                                  ▼ Прикачва се към всички:
                     ┌─────────────────────────┐
                     │      IAM Policies       │
                     │  (JSON правила Allow /  │
                     │   Explicit Deny)        │
                     └─────────────────────────┘
```

### Принцип на най-малките привилегии (Principle of Least Privilege)
* **По подразбиране:** Всяко действие в AWS е **забранено (Implicit Deny)**.
* **Explicit Deny винаги печели:** Ако една политика разрешава действие (`Allow`), но друга изрично го забранява (`Deny`), AWS винаги блокира заявката.
* **IAM Roles срещу IAM Users:** Когато вашето ASP.NET Core приложение работи в **ECS Fargate** или **EC2**, вие прикачвате **IAM Role** директно към контейнера/сървъра. AWS SDK автоматично взима временни ротиращи се ключове от метаданните на инстанцията — без да пазите никакви секрети на диска!

---

## 2. AWS Secrets Manager срещу Systems Manager Parameter Store

| Критерий | AWS Secrets Manager | AWS Systems Manager Parameter Store |
| :--- | :--- | :--- |
| **Основно предназначение** | Чувствителни пароли, Connection Strings, API ключове | Конфигурационни настройки (Feature Flags, URL адреси) |
| **Автоматична ротация** | **Да** (сменя паролата в Amazon RDS автоматично на 30 дни) | Не (изисква ръчна Lambda логика) |
| **Криптиране (KMS)** | Винаги криптирано с AWS KMS | По избор (Standard / SecureString) |
| **Цена** | \$0.40 на тайна/месец + \$0.05 на 10 000 заявки | **Безплатно** за стандартни параметри (до 10 000) |

---

[⬅️ Предишна: 02-01. Синтаксис: Работа с Amazon S3 от C# (AWSSDK.S3) & AWS CLI](02-01-Syntax-CSharp-S3-Bucket.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 03-01. Синтаксис: IAM Policies & C# AWS Secrets Manager](03-01-Syntax-IAM-Policies-And-Secrets.md)

© 2026 Dev-Library / 🟠 Amazon Web Services

