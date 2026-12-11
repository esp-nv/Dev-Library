[⬅️ Предишна: 04-01. Синтаксис: Създаване и Извикване на Собствен Terraform Модул](04-01-Syntax-Terraform-Modules.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 95-Cheatsheet. Terraform CLI Команди (init, plan, apply, state, import)](95-Cheatsheet-Terraform-CLI.md)

---

# 🏗️ 94-Cheatsheet. Жизнен Цикъл, Структура на Проект и Архитектура на Terraform

> **Резюме:** Бърз архитектурен справочник за стандартната структура на Terraform хранилище, файловете в един модул и правилата за работа с `.gitignore`.

---

## 1. Стандартна Структура на Terraform Проект

Terraform чете **всички `.tf` файлове в текущата директория едновременно** (обединява ги в един общ граф), но добрата инженерна практика разделя кода по отговорности:

```text
terraform-project/
 ├── .gitignore            # КРИТИЧНО: Игнорира .terraform/, *.tfstate*, *.tfvars с тайни!
 ├── versions.tf           # terraform { required_version = ... required_providers { ... } }
 ├── backend.tf            # terraform { backend "s3" { ... } } (Remote State + Locking)
 ├── providers.tf          # provider "aws" { region = var.aws_region }
 ├── variables.tf          # Всички входни variable "..." декларации
 ├── locals.tf             # Изчислени константи, name_prefix и общи тагове
 ├── main.tf               # Основните resource "..." и module "..." блокове
 ├── data.tf               # Всички data "..." източници (четене на съществуващи ресурси)
 ├── outputs.tf            # Всички output "..." стойности
 └── terraform.tfvars      # Конкретни стойности за текущата среда (или dev.tfvars / prod.tfvars)
```

---

## 2. Задължителен `.gitignore` за Всяко Terraform Хранилище

```gitignore
# Локален кеш на свалените Providers и модули (може да е стотици мегабайти)
**/.terraform/*

# Файлове със състоянието (съдържат пароли и тайни в чист текст!)
*.tfstate
*.tfstate.*

# Файлове с чувствителни променливи и логове при срив
*.tfvars
!example.tfvars
crash.log
crash.*.log
override.tf
override.tf.json
```

> **Забележка за `.terraform.lock.hcl`:** Файлът **`.terraform.lock.hcl` СЕ КАЧВА в Git!** Той заключва точните версии и криптографски хешове на свалените Providers (подобно на `package-lock.json` или `packages.lock.json` в .NET), за да гарантира, че целият екип и CI/CD сървърът използват идентична версия на AWS/Azure плъгина.

---

[⬅️ Предишна: 04-01. Синтаксис: Създаване и Извикване на Собствен Terraform Модул](04-01-Syntax-Terraform-Modules.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 95-Cheatsheet. Terraform CLI Команди (init, plan, apply, state, import)](95-Cheatsheet-Terraform-CLI.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
