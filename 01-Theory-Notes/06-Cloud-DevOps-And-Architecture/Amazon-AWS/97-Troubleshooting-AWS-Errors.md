[⬅️ Предишна: 96-Cheatsheet. C# AWS SDK (S3, Secrets Manager, SQS) Шпаргалка](96-Cheatsheet-CSharp-AWS-SDK.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 98-Best-Practices. Сигурност, Cost Optimization и Well-Architected](98-Best-Practices-AWS-Security-And-Cost.md)

---

# 🟠 97-Troubleshooting. Чести Грешки в AWS (`AccessDenied`, Мрежа и Региони)

> **Резюме:** Диагностика и бързи решения на 6-те най-често срещани грешки при работа с AWS услуги, C# SDK и контейнери в облака.

---

## 1. `AccessDeniedException` / `403 Forbidden` (IAM & S3)

* **Симптом:** C# кодът хвърля `AmazonS3Exception: Access Denied` или `User is not authorized to perform: secretsmanager:GetSecretValue`.
* **Причини и решение:**
  1. Липсващо действие (`Action`) или грешен ARN в **IAM Role** на ECS задачата / Lambda функцията.
  2. При S3 операции върху обекти често се забравя `/*` накрая на ARN-а:
     * ❌ `"Resource": "arn:aws:s3:::my-bucket"` (важи само за самата кофа, не и за файловете!)
     * ✅ `"Resource": "arn:aws:s3:::my-bucket/*"` (важи за всички обекти вътре).
  3. **Използвайте:** `aws sts get-caller-identity` локално, за да проверите дали не сте влезли с грешен AWS профил.

---

## 2. `Connection Timed Out` към EC2 или Amazon RDS

* **Симптом:** Браузърът или C# приложението виси 30 секунди и хвърля `TimeoutException`, без да стигне до сървъра или базата данни.
* **Причини и решение:**
  1. **Security Group блокира порта (най-честа причина!):** Входящият трафик (`Inbound Rules`) не разрешава порт `80`/`443` (за уеб сървър) или порт `5432`/`1433` (за PostgreSQL/SQL Server).
  2. **RDS е в Private Subnet без достъп отвън:** Това е правилно за сигурност! За да се свържете локално от вашия компютър за дебъг, използвайте **AWS Systems Manager Session Manager (Port Forwarding)** или Bastion Host, вместо да правите базата публична.

---

## 3. Ресурсът „Изчезна“ в AWS Конзолата

* **Симптом:** Създали сте EC2 инстанция или SQS опашка през CLI, но в уеб конзолата списъкът е празен.
* **Причина:** В горния десен ъгъл на AWS Console сте избрали грешен **Region** (например `us-east-1` N. Virginia вместо `eu-central-1` Frankfurt).

---

## 4. `Unable to get IAM security credentials from EC2 Instance Metadata Service`

* **Симптом:** Локално кодът работи, но в Docker контейнер хвърля грешка при опит да намери AWS ключове.
* **Причина:** Пускате Docker локално на машината си, където контейнерът няма достъп до метаданните на AWS и не вижда `~/.aws/credentials`.
* **Решение:** При локален Docker монтирайте папката с профилите само за четене:
  ```bash
  docker run -v ~/.aws:/root/.aws:ro -e AWS_PROFILE=default my-api
  ```

---

## 5. SQS Съобщение се Обработва Многократно в Безкраен Цикъл

* **Симптом:** Едно и също съобщение от SQS се изпълнява отново и отново на всеки 30 секунди.
* **Причина:** Или сте забравили да извикате `DeleteMessageAsync()` след успешна обработка, или обработката отнема **повече време от `VisibilityTimeout`** (например обработката трае 45 сек., а `VisibilityTimeout` е 30 сек.).
* **Решение:** Увеличете `VisibilityTimeout` на опашката (напр. на 120 сек.) и конфигурирайте **Dead-Letter Queue (DLQ)** след 3 неуспешни опита.

---

[⬅️ Предишна: 96-Cheatsheet. C# AWS SDK (S3, Secrets Manager, SQS) Шпаргалка](96-Cheatsheet-CSharp-AWS-SDK.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 98-Best-Practices. Сигурност, Cost Optimization и Well-Architected](98-Best-Practices-AWS-Security-And-Cost.md)

© 2026 Dev-Library / 🟠 Amazon Web Services
