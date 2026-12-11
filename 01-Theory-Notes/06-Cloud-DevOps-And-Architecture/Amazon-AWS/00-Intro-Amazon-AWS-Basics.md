[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 01-00. Хостинг в AWS: EC2, ECS Fargate & AWS Lambda](01-00-AWS-Compute-EC2-ECS-Lambda.md)

---

# 🟠 00-Intro. Какво е Amazon Web Services (AWS)?

> **Резюме:** **Amazon Web Services (AWS)** е първата и най-широко използвана облачна платформа в света (с най-голям пазарен дял). За разлика от Microsoft Azure, където ресурсите се групират в *Resource Groups*, в AWS ресурсите живеят в конкретен **Регион (Region)**, свързани са в собствена виртуална мрежа (**VPC**) и се управляват чрез строга система за права (**IAM**).

---

## 1. Глобална Инфраструктура: Regions и Availability Zones (AZ)

За да гарантира, че ако в един дата център спре токът или има наводнение, сайтът ви няма да падне, AWS разделя света на **Региони** и **Зони на достъпност**:

```text
┌─────────────────────────────────────────────────────────────────────────────┐
│ AWS REGION: "eu-central-1" (Франкфурт, Германия — най-близкият до България) │
│                                                                             │
│  ┌──────────────────────┐  ┌──────────────────────┐  ┌───────────────────┐  │
│  │ Availability Zone A  │  │ Availability Zone B  │  │ Availability Zone │  │
│  │ (eu-central-1a)      │  │ (eu-central-1b)      │  │ (eu-central-1c)   │  │
│  │ • Отделна сграда     │  │ • На 20–50 км разст. │  │ • Отделно захр.   │  │
│  │ • [ ECS Container 1 ]│  │ • [ ECS Container 2 ]│  │ • [ RDS Standby ] │  │
│  └──────────┬───────────┘  └──────────┬───────────┘  └─────────┬─────────┘  │
│             └─────────────────────────┼────────────────────────┘            │
│                      Свързани със свръхбърза оптична мрежа (< 2ms)          │
└─────────────────────────────────────────────────────────────────────────────┘
```

* **Region (Регион):** Географска област (напр. `eu-central-1` Франкфурт, `eu-west-1` Ирландия, `us-east-1` Вирджиния). Винаги избирайте европейски регион заради GDPR и ниското закъснение (Latency) от България.
* **Availability Zone (AZ):** Всеки регион има поне 3 отделни дата центъра (с независими електроцентрали и интернет доставчици). Когато пускате приложение в **Multi-AZ** режим, AWS автоматично прехвърля трафика към здравата сграда при авария!

---

## 2. Речник-Мост: Microsoft Azure срещу Amazon AWS

Ако вече познавате основните услуги в **Microsoft Azure**, в AWS ще срещнете същите идеи, но с различни имена:

| Категория | Microsoft Azure | Amazon Web Services (AWS) | Какво прави услугата? |
| :--- | :--- | :--- | :--- |
| **Виртуални сървъри (IaaS)** | Azure Virtual Machines (VM) | **Amazon EC2** *(Elastic Compute Cloud)* | Виртуални Linux / Windows сървъри под наем |
| **Контейнери без K8s (PaaS)** | Azure Container Apps | **Amazon ECS с AWS Fargate** | Пуска Docker контейнери без да управлявате сървъри |
| **Управляван Kubernetes** | Azure Kubernetes Service (AKS) | **Amazon EKS** *(Elastic Kubernetes Service)* | Пълен Kubernetes клъстер в облака |
| **Безсървърни функции (FaaS)** | Azure Functions | **AWS Lambda** | Изпълнява малки парчета C# / Python / Node код при събитие |
| **Файлово хранилище** | Azure Blob Storage | **Amazon S3** *(Simple Storage Service)* | Неограничено съхранение на снимки, файлове и бекъпи |
| **Управлявани SQL бази** | Azure SQL / Azure PostgreSQL | **Amazon RDS** *(Relational Database Service)* | Управляван PostgreSQL, SQL Server, MySQL |
| **Права и сигурност** | Microsoft Entra ID & RBAC | **AWS IAM** *(Identity & Access Management)* | Управление на потребители, роли и JSON политики за достъп |
| **Сейф за пароли** | Azure Key Vault | **AWS Secrets Manager** | Сигурно съхранение и автоматична смяна на пароли |
| **Мониторинг и логове** | Azure Application Insights | **Amazon CloudWatch** | Събиране на логове, метрики и изпращане на аларми |

---

## 3. Важна Особеност за AWS Free Tier (Безплатният План)

При регистрация в AWS получавате **12-месечен Free Tier** (например 750 часа месечно за малък сървър `t2.micro` / `t3.micro`, 5 GB в Amazon S3 и 750 часа база данни в RDS), както и **Always Free** услуги (като **AWS Lambda** с 1 милион безплатни заявки на месец завинаги).

* **Златно правило:** Още в първите 5 минути след регистрация настройте **MFA (двуфакторна автентикация)** на вашия `Root` акаунт и задайте **AWS Budget Alert** за `$5`!

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 01-00. Хостинг в AWS: EC2, ECS Fargate & AWS Lambda](01-00-AWS-Compute-EC2-ECS-Lambda.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
