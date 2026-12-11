[⬅️ Предишна: 94-Cheatsheet. Жизнен Цикъл, Структура на Проект и Архитектура на Terraform](94-Cheatsheet-Terraform-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 96-Cheatsheet. HCL Синтаксис, Вградени Функции и for_each Шаблони](96-Cheatsheet-HCL-Functions.md)

---

# 🏗️ 95-Cheatsheet. Terraform CLI Команди (`init`, `plan`, `apply`, `state`, `import`)

> **Резюме:** Компактен терминален справочник за **Terraform CLI** с най-използваните команди и флагове за ежедневна работа и дебъгване.

---

## 1. Основен Работен Поток (Core Workflow)

```bash
terraform init                              # Инициализира директорията, сваля Providers и Modules
terraform init -upgrade                     # Обновява Providers до най-новите разрешени версии
terraform init -migrate-state               # Прехвърля State файла при смяна на Backend (Local -> S3)

terraform fmt -recursive                    # Форматира автоматично всички .tf файлове в папката и подпапките
terraform fmt -check                        # Проверява форматирането без да променя файлове (за CI/CD)
terraform validate                          # Проверява синтаксиса и типовете на променливите

terraform plan                              # Показва какво ще бъде създадено (+), променено (~) или изтрито (-)
terraform plan -var-file="prod.tfvars"      # План с конкретен файл с променливи
terraform plan -out=tfplan.binary           # Записва плана във файл за 100% сигурно изпълнение след това

terraform apply                             # Прилага промените (изисква въвеждане на "yes")
terraform apply "tfplan.binary"             # Изпълнява точно записания план без повторно потвърждение
terraform apply -auto-approve               # Прилага промените без интерактивно питане (за CI/CD)
terraform apply -replace="aws_instance.web" # Принудително пресъздава конкретен ресурс (замества стария taint)

terraform destroy                           # Изтрива ВСИЧКИ ресурси, управлявани от текущия State файл!
terraform destroy -target=aws_s3_bucket.tmp # Изтрива само един конкретен ресурс
```

---

## 2. Управление на State и Outputs (`state`, `output`, `console`)

```bash
terraform state list                        # Извежда адресите на всички ресурси в State файла
terraform state show aws_instance.web       # Показва всички атрибути (IP, ID, ARN) на даден ресурс
terraform state rm aws_s3_bucket.legacy     # Премахва ресурс от Terraform State БЕЗ да го трие в облака!
terraform state mv old_addr new_addr        # Премества ресурс при рефакториране на код / модули

terraform output                            # Показва всички стойности от outputs.tf
terraform output -raw db_password           # Извежда стойността на sensitive output в чист текст

terraform console                           # Отваря интерактивна конзола за тестване на HCL функции и изрази
```

---

[⬅️ Предишна: 94-Cheatsheet. Жизнен Цикъл, Структура на Проект и Архитектура на Terraform](94-Cheatsheet-Terraform-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 96-Cheatsheet. HCL Синтаксис, Вградени Функции и for_each Шаблони](96-Cheatsheet-HCL-Functions.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
