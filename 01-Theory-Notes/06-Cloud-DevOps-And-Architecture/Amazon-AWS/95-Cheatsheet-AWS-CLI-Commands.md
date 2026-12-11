[⬅️ Предишна: 94-Cheatsheet. Архитектура, Региони и Основни Услуги в AWS](94-Cheatsheet-AWS-Core-Concepts.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 96-Cheatsheet. C# AWS SDK (S3, Secrets Manager, SQS) Шпаргалка](96-Cheatsheet-CSharp-AWS-SDK.md)

---

# 🟠 95-Cheatsheet. AWS CLI v2 Команди (S3, EC2, ECR, IAM, ECS, Lambda)

> **Резюме:** Компактен терминален справочник за **AWS CLI v2** с най-използваните команди за ежедневна работа, дебъгване, качване на файлове и деплой на контейнери.

---

## 1. Профили и Автентикация (`configure`, `sts`)

```bash
aws configure                                  # Конфигуриране на default профил (Keys + Region)
aws configure --profile prod                   # Конфигуриране на отделен профил "prod"
aws sts get-caller-identity                    # Проверка кой акаунт / IAM роля се ползва в момента
aws sts get-caller-identity --profile prod     # Проверка за конкретен профил
export AWS_PROFILE=prod                        # Превключване на целия терминал към профил "prod"
```

---

## 2. Файлове и Кофи (`aws s3`)

```bash
aws s3 ls                                      # Списък на всички S3 кофи в акаунта
aws s3 ls s3://my-bucket --recursive           # Рекурсивен списък на всички обекти в кофата
aws s3 mb s3://my-bucket --region eu-central-1 # Създаване на нова кофа
aws s3 cp ./file.pdf s3://my-bucket/docs/      # Качване на файл
aws s3 cp s3://my-bucket/docs/file.pdf ./      # Сваляне на файл
aws s3 sync ./dist s3://my-bucket --delete     # Синхронизиране на папка (трие излишните в S3)
aws s3 rm s3://my-bucket/docs/file.pdf         # Изтриване на единичен файл
aws s3 rb s3://my-bucket --force               # Изтриване на кофа заедно с всички файлове вътре
```

---

## 3. Контейнери и ECS (`aws ecr` & `aws ecs`)

```bash
# Влизане с Docker в Amazon ECR
aws ecr get-login-password --region eu-central-1 | \
  docker login --username AWS --password-stdin https://amazonaws.com

# Списък с налични образи в ECR хранилище
aws ecr list-images --repository-name my-api --output table

# Преглед на работещите ECS услуги и рестартиране с нов Docker образ
aws ecs list-services --cluster prod-cluster
aws ecs update-service --cluster prod-cluster --service my-api-svc --force-new-deployment
```

---

## 4. Сървъри и Логове (`aws ec2`, `lambda`, `logs`)

```bash
# Списък на всички EC2 инстанции (ID, състояние, тип, публично IP)
aws ec2 describe-instances \
  --query "Reservations[*].Instances[*].[InstanceId,State.Name,InstanceType,PublicIpAddress]" \
  --output table

aws ec2 start-instances --instance-ids i-0abc12345       # Стартиране на спряна EC2 машина
aws ec2 stop-instances --instance-ids i-0abc12345        # Спиране на EC2 машина

# Следене на логове в реално време (като docker logs -f) от CloudWatch Log Group
aws logs tail /ecs/student-api --follow --since 10m

# Извикване на Lambda функция
aws lambda invoke --function-name MyFunc --cli-binary-format raw-in-base64-out --payload '{"id":1}' out.json
```

---

## 5. Полезни Глобални Флагове за Всяка AWS CLI Команда

| Флаг | Действие |
| :--- | :--- |
| `--output table` / `json` / `text` | Форматира изхода като таблица, JSON или чист текст (за Bash скриптове). |
| `--query "JMESPath"` | Филтрира JSON отговора още на ниво клиент (напр. `--query "Buckets[*].Name"`). |
| `--region eu-central-1` | Презаписва региона само за текущата команда. |
| `--dry-run` | Проверява дали имате IAM права за командата, без реално да я изпълнява! |

---

[⬅️ Предишна: 94-Cheatsheet. Архитектура, Региони и Основни Услуги в AWS](94-Cheatsheet-AWS-Core-Concepts.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 96-Cheatsheet. C# AWS SDK (S3, Secrets Manager, SQS) Шпаргалка](96-Cheatsheet-CSharp-AWS-SDK.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
