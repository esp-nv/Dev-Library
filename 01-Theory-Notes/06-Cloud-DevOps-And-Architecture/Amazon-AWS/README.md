[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Amazon Web Services (AWS)?](00-Intro-Amazon-AWS-Basics.md)

---

# 🟠 Amazon Web Services (`Amazon-AWS/`)

> **Резюме на модула:** Пълно ръководство за начинаещи по **Amazon Web Services (AWS)** — най-големият облачен доставчик в света. Разглежда глобалната инфраструктура (**Regions & Availability Zones**), основните услуги за изчисления (**EC2**, **ECS / Fargate**, **AWS Lambda**), съхранение и бази данни (**Amazon S3**, **Amazon RDS**), управлението на права (**IAM**) и паралелно сравнение с **Microsoft Azure**.

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Какво е Amazon Web Services (AWS)? (Regions, AZs & Azure Сравнение)](00-Intro-Amazon-AWS-Basics.md)** — Житейската аналогия, глобалната структура на AWS, безплатният план (Free Tier) и паралелна таблица „AWS срещу Microsoft Azure“.

### Лекции (Теория + Подробно Коментиран AWS CLI & C# SDK Синтаксис)
1. **Хостинг на Приложения: Amazon EC2, ECS Fargate & AWS Lambda**
   * [01-00. Теория: EC2 срещу ECS Fargate срещу AWS Lambda (Кога Кое да Изберем?)](01-00-AWS-Compute-EC2-ECS-Lambda.md)
   * [01-01. Синтаксис: Управление на EC2, ECS & Lambda с AWS CLI (`aws`)](01-01-Syntax-AWS-CLI-Compute.md)
2. **Файлове и Бази Данни: Amazon S3 & Amazon RDS**
   * [02-00. Теория: Съхранение на Файлове (S3 Buckets) & Управлявани Бази Данни (RDS)](02-00-AWS-Storage-S3-And-RDS.md)
   * [02-01. Синтаксис: Работа с Amazon S3 от C# (`AWSSDK.S3`) & AWS CLI](02-01-Syntax-CSharp-S3-Bucket.md)
3. **Сигурност и Достъп: AWS IAM (Users, Roles, Policies) & Secrets Manager**
   * [03-00. Теория: Как Работи IAM (Принцип на Най-Малките Права) & IAM Roles](03-00-AWS-Security-IAM-And-Secrets.md)
   * [03-01. Синтаксис: IAM Policy JSON, IAM Roles & Secrets Manager в .NET](03-01-Syntax-IAM-Policies-And-Secrets.md)
4. **Мониторинг и Съобщения: Amazon CloudWatch, SQS & SNS**
   * [04-00. Теория: Логове и Аларми (CloudWatch) & Опашки (SQS / SNS)](04-00-AWS-Monitoring-And-Messaging.md)
   * [04-01. Синтаксис: Изпращане на Съобщения в SQS от C# (`AWSSDK.SQS`)](04-01-Syntax-CSharp-SQS.md)

### Инженерни Справочници (94–99)
* **[94. Етапи на Разработка и Чеклист за Пускане в AWS](94-Development-Stages-And-Checklist.md)** — Стъпка по стъпка от нов AWS акаунт и MFA защита до защитена продукционна среда.
* **[95. Блок Схеми и Архитектурни Диаграми (Amazon AWS)](95-Architecture-Diagrams-And-Flowcharts.md)** — Реална уеб архитектура с VPC, Application Load Balancer, ECS Fargate, RDS и S3.
* **[96. Контрол на Разходите (AWS Budgets), Free Tier & Terraform / CDK](96-AWS-CostManagement-And-IaC.md)** — Как да избегнете неочаквани такси и как описваме инфраструктурата като код.
* **[97. AWS CLI (`aws`) & C# AWS SDK Cheat Sheet](97-Category-Cheat-Sheet.md)** — Бърз справочник с най-важните команди.
* **[98. Common Errors, IAM AccessDenied & Fixes (AWS)](98-Common-Errors-And-Fixes.md)** — Най-честите грешки с Security Groups, IAM роли и S3 публичен достъп.
* **[99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)** — Въпроси за Cloud и DevOps интервюта.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Amazon Web Services (AWS)?](00-Intro-Amazon-AWS-Basics.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
