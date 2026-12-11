[⬅️ Предишна: 01-00. Хостинг в AWS: EC2, ECS Fargate & AWS Lambda](01-00-AWS-Compute-EC2-ECS-Lambda.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 02-00. Файлове и Бази Данни: Amazon S3 & Amazon RDS](02-00-AWS-Storage-S3-And-RDS.md)

---

# 🟠 01-01. Синтаксис: Управление на EC2, ECR & Lambda с AWS CLI

> **Резюме:** Пълен практически справочник с най-често използваните команди за **AWS CLI v2 (`aws`)**, покриващи автентикация, проверка на инстанции **EC2**, качване на Docker образ в **Amazon ECR** и тестване на **AWS Lambda** функция.

---

## 1. Конфигуриране и Проверка на Самоличност (`aws configure` & `sts`)

```bash
# Настройване на достъп с Access Key ID, Secret Access Key и регион по подразбиране
aws configure
# AWS Access Key ID [None]: AKIAIOSFODNN7EXAMPLE
# AWS Secret Access Key [None]: wJalrXUtnFEMI/K7MDENG/bPxRfiCYEXAMPLEKEY
# Default region name [None]: eu-central-1
# Default output format [None]: json

# ЗЛАТНА КОМАНДА: Проверка с кой акаунт и IAM роля сте влезли в момента
aws sts get-caller-identity
```

---

## 2. Управление на Виртуални Сървъри (`aws ec2`)

```bash
# Извеждане на всички работещи EC2 инстанции в табличен вид с ID, тип и публично IP
aws ec2 describe-instances \
  --filters "Name=instance-state-name,Values=running" \
  --query "Reservations[*].Instances[*].[InstanceId,InstanceType,PublicIpAddress,Tags[?Key=='Name'].Value|[0]]" \
  --output table

# Създаване на Security Group и отваряне на HTTPS (порт 443)
aws ec2 create-security-group \
  --group-name web-api-sg \
  --description "Allow HTTPS traffic for ASP.NET Core API"

aws ec2 authorize-security-group-ingress \
  --group-name web-api-sg \
  --protocol tcp \
  --port 443 \
  --cidr 0.0.0.0/0

# Спиране (Stop) на EC2 инстанция (спира таксуването за процесор, остава само дискът)
aws ec2 stop-instances --instance-ids i-0123456789abcdef0

# Пълно изтриване (Terminate) на EC2 инстанция
aws ec2 terminate-instances --instance-ids i-0123456789abcdef0
```

---

## 3. Качване на Docker Образ в Amazon ECR (за ECS Fargate)

```bash
# 1. Създаване на частно Docker хранилище (Repository) в региона eu-central-1
aws ecr create-repository --repository-name student-management-api --region eu-central-1

# 2. Влизане (Docker Login) в Amazon ECR чрез временен токен от AWS CLI
aws ecr get-login-password --region eu-central-1 | \
  docker login --username AWS --password-stdin https://amazonaws.com

# 3. Тагване на локалния Docker образ и качване (Push) в облака
docker tag student-api:latest https://amazonaws.com
docker push https://amazonaws.com

# 4. Принудително обновяване на работещата услуга в ECS Fargate с новия образ
aws ecs update-service \
  --cluster production-cluster \
  --service student-api-service \
  --force-new-deployment
```

---

## 4. Извикване и Тестване на AWS Lambda (`aws lambda`)

```bash
# Списък с всички Lambda функции в текущия регион
aws lambda list-functions --query "Functions[*].[FunctionName,Runtime,MemorySize]" --output table

# Ръчно стартиране (Invoke) на Lambda функция с входен JSON и запис на отговора във файл
aws lambda invoke \
  --function-name ProcessOrderFunction \
  --cli-binary-format raw-in-base64-out \
  --payload '{"orderId": 42, "totalAmount": 199.90}' \
  response.json

# Преглед на върнатия отговор от функцията
cat response.json
```

---

[⬅️ Предишна: 01-00. Хостинг в AWS: EC2, ECS Fargate & AWS Lambda](01-00-AWS-Compute-EC2-ECS-Lambda.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 02-00. Файлове и Бази Данни: Amazon S3 & Amazon RDS](02-00-AWS-Storage-S3-And-RDS.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
