[⬅️ Предишна: 96-Cheatsheet. HCL Синтаксис, Вградени Функции и for_each Шаблони](96-Cheatsheet-HCL-Functions.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 98-Best-Practices. Сигурност, Тайни и CI/CD Автоматизация с GitHub Actions](98-Best-Practices-Terraform-CICD.md)

---

# 🏗️ 97-Troubleshooting. Чести Грешки в Terraform (`State Lock`, `Drift`, `Cycle`)

> **Резюме:** Диагностика и безопасно решаване на 5-те най-често срещани грешки при работа с Terraform в екип и CI/CD среди.

---

## 1. `Error acquiring the state lock`

* **Симптом:** При `terraform plan` или `apply` излиза грешка с `Lock Info: ID: a1b2c3d4-...`.
* **Причина:** Или друг колега / CI pipeline в момента изпълнява `terraform apply`, или предишен процес е прекъснат аварийно (`Ctrl+C` / загуба на интернет) и не е успял да отключи DynamoDB / Azure Blob Lease.
* **Решение:**
  1. Първо се уверете на 100%, че никой друг в екипа не пуска `apply` в момента!
  2. Отключете ръчно State файла с точното ID от грешката:
     ```bash
     terraform force-unlock a1b2c3d4-5678-90ab-cdef-1234567890ab
     ```

---

## 2. `Error: Cycle: aws_security_group.a, aws_security_group.b`

* **Симптом:** Terraform отказва да направи `plan` заради циклична зависимост.
* **Причина:** Ресурс **A** реферира атрибут на ресурс **B**, а ресурс **B** реферира атрибут на ресурс **A** (например две Security Groups си разрешават взаимно трафик вградено вътре в блоковете си).
* **Решение:** Извадете правилата в отделни самостоятелни ресурси (`aws_vpc_security_group_ingress_rule`), които реферират и двете групи отвън, прекъсвайки цикъла.

---

## 3. `Provider produced inconsistent final plan` / `Resource already exists`

* **Симптом:** При `terraform apply` излиза грешка `BucketAlreadyOwnedByYou` или `ResourceGroupAlreadyExists`.
* **Причина:** Ресурсът вече съществува в облака (създаден ръчно или при предишен прекъснат `apply`), но липсва в `terraform.tfstate`.
* **Решение:** Импортирайте съществуващия ресурс в State файла, за да го поеме Terraform под управление:
  ```bash
  terraform import aws_s3_bucket.app_reports dev-library-reports-prod-2026
  ```

---

## 4. Искате да Премахнете Ресурс от Terraform, БЕЗ да го Триете в Облака

* **Симптом:** Искате да изтриете `resource "aws_db_instance" "prod"` от `.tf` кода (напр. местите го в друг проект), но ако пуснете `terraform apply`, Terraform ще изтрие реалната база данни!
* **Решение:** Първо го извадете от State файла с **`terraform state rm`**, и чак след това изтрийте блока от `.tf` файла:
  ```bash
  terraform state rm aws_db_instance.prod
  ```

---

## 5. `Error: Invalid for_each argument — Sensitive values, or values derived from sensitive values, cannot be used`

* **Симптом:** Грешка при опит да използвате `for_each` върху списък, маркиран като `sensitive = true`.
* **Причина:** Ключовете в `for_each` стават част от адресите в `terraform.tfstate` и се показват в логовете на `terraform plan`, затова Terraform забранява чувствителни данни да бъдат ключове.
* **Решение:** Използвайте нечувствителни идентификатори (напр. имена на услуги) за ключове на `map`-а, а чувствителните стойности подавайте само вътре в атрибутите на ресурса.

---

[⬅️ Предишна: 96-Cheatsheet. HCL Синтаксис, Вградени Функции и for_each Шаблони](96-Cheatsheet-HCL-Functions.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 98-Best-Practices. Сигурност, Тайни и CI/CD Автоматизация с GitHub Actions](98-Best-Practices-Terraform-CICD.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
