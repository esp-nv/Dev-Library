[⬅️ Предишна: 02-01. Синтаксис: Динамични Конфигурации с variables.tf, locals и outputs.tf](02-01-Syntax-Variables-Locals-Outputs.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 03-01. Синтаксис: Настройка на Remote Backend в Amazon S3 и Azure Blob Storage](03-01-Syntax-Remote-State-Backend.md)

---

# 🏗️ 03-00. Теория: Защо Terraform Пази State, State Locking и Екипна Работа

> **Резюме:** Сърцето на Terraform е файлът **`terraform.tfstate`** — JSON карта, която свързва ресурсите от вашите `.tf` файлове с реалните ID-та в AWS или Azure. Без правилно конфигуриран **Remote Backend** със **State Locking** екипната работа върху облачна инфраструктура е опасна.

---

## 1. Какво е `terraform.tfstate` и Защо е Критичен?

Когато напишете `resource "aws_instance" "web" {}`, Terraform създава сървър в AWS, който получава реално ID (напр. `i-0987654321abcdef0`). Terraform записва тази връзка в **`terraform.tfstate`**:

```text
  Вашият HCL Код (.tf)            terraform.tfstate (JSON)             Реалният Облак (AWS/Azure)
┌────────────────────────┐      ┌───────────────────────────┐      ┌────────────────────────────┐
│ aws_instance.web       │ ◄──► │ "web": "i-0987654321..."  │ ◄──► │ EC2 VM (i-0987654321...)   │
│ aws_s3_bucket.reports  │ ◄──► │ "reports": "my-bucket-1"  │ ◄──► │ S3 Bucket (my-bucket-1)    │
└────────────────────────┘      └───────────────────────────┘      └────────────────────────────┘
```

### Защо НИКОГА не трябва да качвате `terraform.tfstate` в Git?
1. **Съдържа тайни в чист текст:** Пароли за бази данни, приватни ключове и Connection Strings се записват в `terraform.tfstate` в **некриптиран JSON** (дори и да сте сложили `sensitive = true` на променливата!).
2. **Конфликти при работа в екип:** Ако двама програмисти пуснат `terraform apply` едновременно с локален State файл, единият ще презапише инфраструктурата на другия или ще създаде дублирани сървъри.

---

## 2. Remote Backend & State Locking

Решението за екипна работа е **Remote Backend** — споделено, криптирано облачно хранилище за State файла (напр. **Amazon S3** или **Azure Blob Storage**), комбинирано със **State Locking** (механизъм за заключване).

```text
  Разработчик A                                                     Разработчик B
  (terraform apply)                                                 (terraform apply)
         │                                                                 │
         ▼                                                                 ▼
┌───────────────────────────────────────────────────────────────────────────────────┐
│                      Remote Backend (S3 / Azure Blob Storage)                     │
│  1. Заключва State файла (Lock Acquired) ───► Разработчик B получава грешка:      │
│  2. Чете и обновява terraform.tfstate         "Error acquiring the state lock"    │
│  3. Отключва State файла (Lock Released)                                          │
└───────────────────────────────────────────────────────────────────────────────────┘
```

* **В AWS:** State файлът се пази криптиран в **S3 Bucket** (с включен Versioning за връщане назад), а заключването се прави чрез **DynamoDB таблица** (или вградения S3 lock файл в Terraform `>= 1.10` чрез `use_lockfile = true`).
* **В Azure:** **Azure Blob Storage** поддържа State Locking **вградено (native)** чрез Blob Leases, без нужда от допълнителна база данни.

---

## 3. Какво е Configuration Drift (Отклонение от Чертежа)?

**Drift** настъпва, когато някой влезе ръчно в уеб конзолата на AWS/Azure и промени или изтрие ресурс, създаден от Terraform. При следващото пускане на **`terraform plan`**, Terraform сравнява реалния облак с `terraform.tfstate` и предлага да върне конфигурацията обратно към описаната в `.tf` кода.

---

[⬅️ Предишна: 02-01. Синтаксис: Динамични Конфигурации с variables.tf, locals и outputs.tf](02-01-Syntax-Variables-Locals-Outputs.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 03-01. Синтаксис: Настройка на Remote Backend в Amazon S3 и Azure Blob Storage](03-01-Syntax-Remote-State-Backend.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code

