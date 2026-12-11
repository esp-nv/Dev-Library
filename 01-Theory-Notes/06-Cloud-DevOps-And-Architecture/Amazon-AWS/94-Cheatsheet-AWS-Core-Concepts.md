[⬅️ Предишна: 04-01. Синтаксис: Опашки в C# с Amazon SQS (AWSSDK.SQS)](04-01-Syntax-CSharp-SQS-Messaging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 95-Cheatsheet. AWS CLI v2 Команди (S3, EC2, ECR, IAM, ECS, Lambda)](95-Cheatsheet-AWS-CLI-Commands.md)

---

# 🟠 94-Cheatsheet. Архитектура, Региони и Основни Услуги в AWS

> **Резюме:** Бърз архитектурен справочник за глобалната инфраструктура на **Amazon Web Services**, най-важните облачни услуги по категории и избор на правилния инструмент за .NET и микросървисни проекти.

---

## 1. Глобална Инфраструктура на AWS

```text
AWS Global Infrastructure
 ├── Regions (Географски региони, напр. eu-central-1 Франкфурт, eu-west-1 Ирландия)
 │    └── Availability Zones / AZ (Минимум 3 изолирани дата центъра в регион: eu-central-1a, 1b, 1c)
 └── Edge Locations (400+ точки по света за Amazon CloudFront CDN и Route 53 DNS)
```

* **Регионът за България/Европа:** Най-ниска латентност от България дават **`eu-central-1` (Франкфурт)** и **`eu-south-2` / `eu-central-2`**.
* **Scope (Обхват на услугите):**
  * **Global (Глобални):** IAM, Route 53, CloudFront, S3 (имената на кофите са глобални, но данните живеят в избрания регион).
  * **Regional (Регионални):** EC2, ECS, Lambda, RDS, SQS, SNS, Secrets Manager, VPC.

---

## 2. Бърза Карта на Основните Услуги в AWS

| Категория | Услуга | Какво прави с едно изречение | Еквивалент (Azure / On-Prem) |
| :--- | :--- | :--- | :--- |
| **Compute** | **Amazon EC2** | Виртуални машини (Linux / Windows) с пълен root достъп. | Azure VM / VMware |
| **Containers** | **Amazon ECS + Fargate** | Безсървърно пускане на Docker контейнери без управление на VM. | Azure Container Apps |
| **Serverless** | **AWS Lambda** | Изпълнение на код при събитие с плащане на милисекунда. | Azure Functions |
| **Storage** | **Amazon S3** | Обектно хранилище за файлове, снимки и бекъпи (11 деветки). | Azure Blob Storage |
| **Database** | **Amazon RDS / Aurora** | Управлявани релационни бази (PostgreSQL, SQL Server, MySQL). | Azure SQL Database |
| **NoSQL** | **Amazon DynamoDB** | Свръхбърза Key-Value / Document NoSQL база с едноцифрена ms латентност. | Azure Cosmos DB |
| **Networking** | **Amazon VPC** | Изолирана виртуална частна мрежа (Public и Private Subnets). | Azure VNet |
| **DNS & CDN** | **Route 53 & CloudFront** | Управляван DNS сървър и глобална CDN мрежа за кеширане. | Cloudflare / Azure CDN |
| **Security** | **AWS IAM** | Управление на потребители, групи, роли и JSON политики за достъп. | Microsoft Entra ID (RBAC) |
| **Secrets** | **Secrets Manager** | Криптирано съхранение и автоматична ротация на пароли. | Azure Key Vault |
| **Messaging** | **SQS & SNS** | Опашки за съобщения (SQS) и Pub/Sub известия (SNS). | RabbitMQ / Service Bus |
| **Monitoring** | **Amazon CloudWatch** | Централизирани логове, метрики и аларми. | Application Insights |

---

## 3. Матрица за Избор на Архитектура (.NET / C#)

* **Уеб API с предвидим трафик и Docker:** **ECS Fargate** + **Application Load Balancer (ALB)** + **RDS PostgreSQL**.
* **Фонови задачи, PDF генератори и Webhooks:** **Amazon SQS** + **AWS Lambda** (или `BackgroundService` в ECS).
* **Статичен SPA фронтенд (React / Angular / Blazor WASM):** **Amazon S3** (Private Bucket) + **Amazon CloudFront** + **Route 53**.
* **Качване и сваляне на потребителски файлове:** **Amazon S3** + **Pre-Signed URLs** от ASP.NET Core.

---

[⬅️ Предишна: 04-01. Синтаксис: Опашки в C# с Amazon SQS (AWSSDK.SQS)](04-01-Syntax-CSharp-SQS-Messaging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 95-Cheatsheet. AWS CLI v2 Команди (S3, EC2, ECR, IAM, ECS, Lambda)](95-Cheatsheet-AWS-CLI-Commands.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
