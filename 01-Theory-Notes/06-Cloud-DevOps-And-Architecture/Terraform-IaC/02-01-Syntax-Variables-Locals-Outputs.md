[⬅️ Предишна: 02-00. Теория: Типове Променливи, tfvars Файлове и data Източници](02-00-Terraform-Variables-And-Data.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 03-00. Теория: Защо Terraform Пази State, State Locking и Екипна Работа](03-00-Terraform-State-And-Backends.md)

---

# 🏗️ 02-01. Синтаксис: Динамични Конфигурации с `variables.tf`, `locals` и `outputs.tf`

> **Резюме:** Пълен практически пример с разделяне на кода на стандартните файлове **`variables.tf`**, **`prod.tfvars`**, **`main.tf`** (с `locals` и `data` източници) и **`outputs.tf`**.

---

## 1. Дефиниране на Входни Параметри (`variables.tf`)

```hcl
variable "project_name" {
  description = "Име на проекта (използва се като префикс за всички ресурси)"
  type        = string
  default     = "student-api"
}

variable "environment" {
  description = "Среда на изпълнение (dev, staging или prod)"
  type        = string

  # Вградена валидация — спира terraform plan веднага при грешна стойност!
  validation {
    condition     = contains(["dev", "staging", "prod"], var.environment)
    error_message = "Стойността на environment трябва да бъде dev, staging или prod."
  }
}

variable "instance_type" {
  description = "Размер на EC2 инстанцията"
  type        = string
  default     = "t3.micro"
}

variable "allowed_ssh_cidrs" {
  description = "Списък от IP адреси, на които е разрешен SSH достъп"
  type        = list(string)
  default     = ["203.0.113.10/32"]
}

variable "db_password" {
  description = "Парола за базата данни"
  type        = string
  sensitive   = true # Скрива стойността в конзолата на Terraform
}
```

### Файл със стойности за продукция (`prod.tfvars`)
```hcl
environment       = "prod"
instance_type     = "t3.medium"
allowed_ssh_cidrs = ["198.51.100.25/32"]
```
*(Подава се с командата: `terraform apply -var-file="prod.tfvars"`)*

---

## 2. Използване на `locals`, `data` и `resource` (`main.tf`)

```hcl
provider "aws" {
  region = "eu-central-1"
}

# 1. Вътрешни изчислени стойности и общи тагове
locals {
  name_prefix = "\({var.project_name}-\){var.environment}"

  common_tags = {
    Project     = var.project_name
    Environment = var.environment
    ManagedBy   = "Terraform"
  }
}

# 2. DATA SOURCE: Намираме автоматично най-новия официален Ubuntu 24.04 AMI образ в региона
data "aws_ami" "ubuntu_2404" {
  most_recent = true
  owners      = ["099720109477"] # Официалният AWS Account ID на Canonical (Ubuntu)

  filter {
    name   = "name"
    values = ["ubuntu/images/hvm-ssd-gp3/ubuntu-noble-24.04-amd64-server-*"]
  }
}

# 3. RESOURCE: Създаваме EC2 инстанция, комбинирайки variable, locals и data!
resource "aws_instance" "web_server" {
  ami           = data.aws_ami.ubuntu_2404.id
  instance_type = var.instance_type

  tags = merge(local.common_tags, {
    Name = "\${local.name_prefix}-web"
  })
}
```

---

## 3. Извеждане на Резултати (`outputs.tf`)

```hcl
output "web_server_id" {
  description = "ID на създадената EC2 инстанция"
  value       = aws_instance.web_server.id
}

output "web_server_public_ip" {
  description = "Публичният IP адрес на сървъра"
  value       = aws_instance.web_server.public_ip
}

output "ubuntu_ami_used" {
  description = "Точният AMI ID на Ubuntu образа, избран от data source"
  value       = data.aws_ami.ubuntu_2404.id
}
```

---

[⬅️ Предишна: 02-00. Теория: Типове Променливи, tfvars Файлове и data Източници](02-00-Terraform-Variables-And-Data.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 03-00. Теория: Защо Terraform Пази State, State Locking и Екипна Работа](03-00-Terraform-State-And-Backends.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
