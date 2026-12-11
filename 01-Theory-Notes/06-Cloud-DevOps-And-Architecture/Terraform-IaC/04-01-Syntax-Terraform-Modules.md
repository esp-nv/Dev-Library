[⬅️ Предишна: 04-00. Теория: Изграждане на Модулна Архитектура (Dev / Staging / Prod)](04-00-Terraform-Modules-And-Loops.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 94-Cheatsheet. Жизнен Цикъл, Структура на Проект и Архитектура на Terraform](94-Cheatsheet-Terraform-Architecture.md)

---

# 🏗️ 04-01. Синтаксис: Създаване и Извикване на Собствен Terraform Модул

> **Резюме:** Пълен практически пример как да създадете преизползваем модул **`modules/s3-secure-bucket/`** и как да го извикате за множество кофи наведнъж чрез **`for_each`** в продукционната среда.

---

## 1. Дефиниране на Модула (`modules/s3-secure-bucket/`)

### `modules/s3-secure-bucket/variables.tf`
```hcl
variable "bucket_name" {
  description = "Глобално уникално име на S3 кофата"
  type        = string
}

variable "enable_versioning" {
  description = "Дали да се пазят стари версии на файловете"
  type        = bool
  default     = true
}

variable "tags" {
  description = "Тагове за ресурса"
  type        = map(string)
  default     = {}
}
```

### `modules/s3-secure-bucket/main.tf`
```hcl
resource "aws_s3_bucket" "this" {
  bucket = var.bucket_name
  tags   = var.tags
}

resource "aws_s3_bucket_public_access_block" "this" {
  bucket                  = aws_s3_bucket.this.id
  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

resource "aws_s3_bucket_versioning" "this" {
  bucket = aws_s3_bucket.this.id

  versioning_configuration {
    status = var.enable_versioning ? "Enabled" : "Suspended"
  }
}
```

### `modules/s3-secure-bucket/outputs.tf`
```hcl
output "bucket_id" {
  description = "Името (ID) на създадената S3 кофа"
  value       = aws_s3_bucket.this.id
}

output "bucket_arn" {
  description = "ARN адресът на кофата (за IAM политики)"
  value       = aws_s3_bucket.this.arn
}
```

---

## 2. Извикване на Модула с `for_each` (`environments/prod/main.tf`)

```hcl
provider "aws" {
  region = "eu-central-1"
}

locals {
  buckets = {
    invoices = {
      name       = "devlib-prod-invoices-2026"
      versioning = true
    }
    temp_uploads = {
      name       = "devlib-prod-temp-uploads-2026"
      versioning = false
    }
  }
}

# Създава 2 напълно защитени S3 кофи с един блок чрез for_each!
module "storage_buckets" {
  source   = "../../modules/s3-secure-bucket"
  for_each = local.buckets

  bucket_name       = each.value.name
  enable_versioning = each.value.versioning

  tags = {
    Environment = "Production"
    Purpose     = each.key
    ManagedBy   = "Terraform"
  }
}

# Достъп до outputs на модула за конкретен ключ:
output "invoices_bucket_arn" {
  value = module.storage_buckets["invoices"].bucket_arn
}
```

*(Забележка: Всеки път, когато добавите нов `module` блок или промените `source`, трябва да пуснете **`terraform init`**, за да го регистрира Terraform.)*

---

[⬅️ Предишна: 04-00. Теория: Изграждане на Модулна Архитектура (Dev / Staging / Prod)](04-00-Terraform-Modules-And-Loops.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 94-Cheatsheet. Жизнен Цикъл, Структура на Проект и Архитектура на Terraform](94-Cheatsheet-Terraform-Architecture.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code

