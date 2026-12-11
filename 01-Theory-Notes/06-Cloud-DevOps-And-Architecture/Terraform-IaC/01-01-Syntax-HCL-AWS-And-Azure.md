[⬅️ Предишна: 01-00. Теория: Блокове в HCL, Providers и Дърво на Зависимостите](01-00-Terraform-HCL-And-Lifecycle.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 02-00. Теория: Типове Променливи, tfvars Файлове и data Източници](02-00-Terraform-Variables-And-Data.md)

---

# 🏗️ 01-01. Синтаксис: Първи Конфигурации за AWS (S3) и Azure (Resource Group)

> **Резюме:** Пълни, готови за изпълнение `main.tf` примери с подробни коментари за създаване на защитена **S3 кофа в AWS** и **Resource Group + Storage Account в Microsoft Azure**.

---

## 1. Първи Проект за Amazon Web Services (`aws/main.tf`)

```hcl
# 1. Декларираме изискваната версия на Terraform и плъгина за AWS
terraform {
  required_version = ">= 1.6.0"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 5.0" # Позволява всички 5.x версии (5.1, 5.40), но не 6.0
    }
  }
}

# 2. Конфигурираме AWS региона (автентикацията идва от aws configure или ENV променливи)
provider "aws" {
  region = "eu-central-1" # Франкфурт
}

# 3. Създаваме S3 кофа
resource "aws_s3_bucket" "app_reports" {
  bucket = "dev-library-reports-prod-2026" # Глобално уникално име в целия свят

  tags = {
    Environment = "Production"
    ManagedBy   = "Terraform"
  }
}

# 4. Заключваме всякакъв публичен достъп (Неявна зависимост към aws_s3_bucket.app_reports!)
resource "aws_s3_bucket_public_access_block" "app_reports_block" {
  bucket = aws_s3_bucket.app_reports.id

  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}
```

### Команди за изпълнение в терминала:
```bash
terraform init                  # Сваля hashicorp/aws плъгина
terraform fmt                   # Форматира красиво HCL кода
terraform validate              # Проверява за правописни грешки в атрибутите
terraform plan                  # Показва: "Plan: 2 to add, 0 to change, 0 to destroy"
terraform apply -auto-approve   # Създава реалната кофа в AWS
```

---

## 2. Първи Проект за Microsoft Azure (`azure/main.tf`)

```hcl
# 1. Декларираме плъгина за Microsoft Azure (azurerm)
terraform {
  required_version = ">= 1.6.0"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 3.100"
    }
  }
}

# 2. Задължителен блок features {} за AzureRM Provider (ползва сесията от az login)
provider "azurerm" {
  features {}
}

# 3. Създаваме Azure Resource Group (логическа папка за всички ресурси)
resource "azurerm_resource_group" "rg" {
  name     = "rg-devlibrary-prod-weu"
  location = "West Europe"

  tags = {
    Environment = "Production"
    ManagedBy   = "Terraform"
  }
}

# 4. Създаваме Storage Account вътре в Resource Group (ползва атрибутите на azurerm_resource_group.rg)
resource "azurerm_storage_account" "storage" {
  name                     = "stdevlibraryprod2026" # Само малки букви и цифри, 3-24 знака
  resource_group_name      = azurerm_resource_group.rg.name
  location                 = azurerm_resource_group.rg.location
  account_tier             = "Standard"
  account_replication_type = "LRS"
  min_tls_version          = "TLS1_2"
}
```

---

[⬅️ Предишна: 01-00. Теория: Блокове в HCL, Providers и Дърво на Зависимостите](01-00-Terraform-HCL-And-Lifecycle.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 02-00. Теория: Типове Променливи, tfvars Файлове и data Източници](02-00-Terraform-Variables-And-Data.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
