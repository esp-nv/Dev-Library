[⬅️ Предишна: 03-00. Теория: Защо Terraform Пази State, State Locking и Екипна Работа](03-00-Terraform-State-And-Backends.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 04-00. Теория: Изграждане на Модулна Архитектура (Dev / Staging / Prod)](04-00-Terraform-Modules-And-Loops.md)

---

# 🏗️ 03-01. Синтаксис: Настройка на Remote Backend в Amazon S3 и Azure Blob Storage

> **Резюме:** Коментирани конфигурации за съхранение на **`terraform.tfstate`** в облака с криптиране, версиониране и заключване (**State Locking**) за **AWS** и **Microsoft Azure**, както и основните команди `terraform state` и `terraform import`.

---

## 1. Remote Backend в Amazon S3 + DynamoDB (`backend.tf`)

*(Забележка: S3 кофата и DynamoDB таблицата трябва да бъдат създадени предварително преди да конфигурирате `backend "s3"`.)*

```hcl
terraform {
  required_version = ">= 1.6.0"

  backend "s3" {
    bucket         = "my-company-terraform-state-eu-2026" # Криптирана S3 кофа с Versioning
    key            = "prod/student-api/terraform.tfstate" # Пътят до файла вътре в кофата
    region         = "eu-central-1"
    dynamodb_table = "terraform-state-locks"              # Таблица с Partition Key "LockID" (String)
    encrypt        = true                                 # Задължително криптиране на диска
  }
}
```

### Команди за създаване на S3 + DynamoDB за Backend (еднократно чрез AWS CLI):
```bash
# 1. Създаване на S3 кофа и включване на Versioning (пази история при инцидент)
aws s3api create-bucket --bucket my-company-terraform-state-eu-2026 --region eu-central-1 \
  --create-bucket-configuration LocationConstraint=eu-central-1

aws s3api put-bucket-versioning --bucket my-company-terraform-state-eu-2026 \
  --versioning-configuration Status=Enabled

# 2. Създаване на DynamoDB таблица за State Locking (изисква Partition Key: LockID)
aws dynamodb create-table \
  --table-name terraform-state-locks \
  --attribute-definitions AttributeName=LockID,AttributeType=S \
  --key-schema AttributeName=LockID,KeyType=HASH \
  --billing-mode PAY_PER_REQUEST \
  --region eu-central-1
```

---

## 2. Remote Backend в Azure Blob Storage (`backend.tf`)

```hcl
terraform {
  required_version = ">= 1.6.0"

  backend "azurerm" {
    resource_group_name  = "rg-terraform-state"
    storage_account_name = "sttfstateprod2026"
    container_name       = "tfstate"
    key                  = "prod.student-api.tfstate"
    # Azure Blob Storage поддържа State Locking автоматично без допълнителна база!
  }
}
```

*(След добавяне на `backend` блока изпълнете **`terraform init -migrate-state`**, за да прехвърлите локалния файл в облака.)*

---

## 3. Команди за Инспекция на State и Импортиране (`terraform state` & `import`)

```bash
# Списък на всички ресурси, които Terraform следи в момента
terraform state list

# Подробен преглед на атрибутите на конкретен ресурс от State файла
terraform state show aws_s3_bucket.app_reports

# Преместване/преименуване на ресурс в State файла БЕЗ да го трие и създава наново в облака!
terraform state mv aws_s3_bucket.old_name aws_s3_bucket.new_name

# Импортиране на ръчно създаден в конзолата ресурс към Terraform (нов декларативен блок от v1.5+)
# Пример: terraform import aws_s3_bucket.legacy existing-bucket-name
```

---

[⬅️ Предишна: 03-00. Теория: Защо Terraform Пази State, State Locking и Екипна Работа](03-00-Terraform-State-And-Backends.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 04-00. Теория: Изграждане на Модулна Архитектура (Dev / Staging / Prod)](04-00-Terraform-Modules-And-Loops.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code

