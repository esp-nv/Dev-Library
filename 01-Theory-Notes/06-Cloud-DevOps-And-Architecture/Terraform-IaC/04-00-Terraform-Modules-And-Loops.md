[⬅️ Предишна: 03-01. Синтаксис: Настройка на Remote Backend в Amazon S3 и Azure Blob Storage](03-01-Syntax-Remote-State-Backend.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 04-01. Синтаксис: Създаване и Извикване на Собствен Terraform Модул](04-01-Syntax-Terraform-Modules.md)

---

# 🏗️ 04-00. Теория: Изграждане на Модулна Архитектура (Dev / Staging / Prod)

> **Резюме:** В реалните компании никой не копира 500 реда HCL код за всеки нов микросървис. Вместо това инфраструктурата се пакетира в преизползваеми **Terraform Modules** (като класове или NuGet пакети в C#), а множество еднотипни ресурси се генерират динамично чрез **`for_each`** и **`count`**.

---

## 1. Какво е Terraform Module?

Всеки директория с `.tf` файлове всъщност е модул:
* **Root Module:** Главната папка, в която пускате `terraform apply`.
* **Child Modules:** Подпапки (напр. `modules/web-api/` или `modules/postgres-db/`) или готови модули от **Terraform Registry** (`registry.terraform.io`), които извиквате с блока `module "..." { ... }`.

```text
infrastructure/
 ├── modules/                        ◄── Преизползваеми шаблони (пишат се веднъж!)
 │    └── s3-secure-bucket/
 │         ├── main.tf
 │         ├── variables.tf
 │         └── outputs.tf
 └── environments/                   ◄── Отделни среди с изолиран State!
      ├── dev/
      │    └── main.tf               (вика модула с environment = "dev")
      └── prod/
           └── main.tf               (вика модула с environment = "prod", versioning = true)
```

---

## 2. Цикли в HCL: `for_each` срещу `count`

Когато искате да създадете няколко S3 кофи или няколко потребители, имате два мета-аргумента:

| Критерий | `count` (по индекс `0, 1, 2...`) | `for_each` (по уникален ключ `map` / `set`) |
| :--- | :--- | :--- |
| **Как идентифицира ресурса** | По позиция в списък: `aws_s3_bucket.logs[0]`, `[1]`, `[2]` | По име/ключ: `aws_s3_bucket.logs["audit"]` |
| **Какво става при изтриване на първия елемент от списъка?** | **ОПАСНО!** Индексите се изместват (`[1]` става `[0]`) и Terraform **трие и създава наново** всички следващи ресурси! | **БЕЗОПАСНО!** Изтрива само `"audit"`, без да пипа останалите ресурси. |
| **Кога се използва** | Само за условно създаване на 1 ресурс (`count = var.create_dns ? 1 : 0`). | **Винаги**, когато създавате множество ресурси! |

---

[⬅️ Предишна: 03-01. Синтаксис: Настройка на Remote Backend в Amazon S3 и Azure Blob Storage](03-01-Syntax-Remote-State-Backend.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 04-01. Синтаксис: Създаване и Извикване на Собствен Terraform Модул](04-01-Syntax-Terraform-Modules.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code

