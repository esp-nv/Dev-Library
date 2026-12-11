[⬅️ Предишна: 95-Cheatsheet. Terraform CLI Команди (init, plan, apply, state, import)](95-Cheatsheet-Terraform-CLI.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 97-Troubleshooting. Чести Грешки в Terraform (State Lock, Drift, Cycle)](97-Troubleshooting-Terraform-Errors.md)

---

# 🏗️ 96-Cheatsheet. HCL Синтаксис, Вградени Функции и `for_each` Шаблони

> **Резюме:** Готови HCL конструкции за условни изрази, цикли, `dynamic` вложени блокове, `lifecycle` правила и най-често използваните вградени функции.

---

## 1. Условни Изрази и Цикли (`for_each`, `for`, `dynamic`)

```hcl
# 1. Тернарен оператор (Условие ? Истина : Лъжа)
instance_type = var.environment == "prod" ? "t3.large" : "t3.micro"

# 2. for_each върху Set от низове (toset превръща list в set)
resource "aws_iam_user" "developers" {
  for_each = toset(["ivan", "maria", "georgi"])
  name     = each.key
}

# 3. for израз (трансформация на списък — като LINQ .Select() в C#)
locals {
  upper_names = [for name in var.names : upper(name)]
  user_arns   = { for k, u in aws_iam_user.developers : k => u.arn }
}

# 4. dynamic блок (генерира повтарящи се вложени блокове като ingress правила)
resource "aws_security_group" "web_sg" {
  name = "web-sg"

  dynamic "ingress" {
    for_each = [80, 443]
    content {
      from_port   = ingress.value
      to_port     = ingress.value
      protocol    = "tcp"
      cidr_blocks = ["0.0.0.0/0"]
    }
  }
}
```

---

## 2. Мета-аргумент `lifecycle` (Защита на Продукционни Ресурси)

```hcl
resource "aws_db_instance" "prod_postgres" {
  identifier     = "prod-db"
  engine         = "postgres"
  instance_class = "db.t3.medium"

  lifecycle {
    # 1. Спира terraform destroy или промени, които биха изтрили базата данни!
    prevent_destroy = true

    # 2. Първо създава новия ресурс, прехвърля трафика и чак тогава трие стария (Zero-Downtime)
    create_before_destroy = true

    # 3. Игнорира външни промени по тези атрибути (напр. променени от Auto Scaling)
    ignore_changes = [tags["LastModified"], desired_count]
  }
}
```

---

## 3. Най-Често Използвани Вградени Функции в HCL

| Функция | Пример | Резултат / Действие |
| :--- | :--- | :--- |
| `merge(...)` | `merge(local.common_tags, { Name = "API" })` | Обединява два или повече `map` обекта. |
| `concat(...)` | `concat(["a", "b"], ["c"])` | Слива два списъка в един: `["a", "b", "c"]`. |
| `lookup(...)` | `lookup(var.sizes, var.env, "t3.micro")` | Взима стойност по ключ от `map` или връща стойност по подразбиране. |
| `file(...)` | `file("\${path.module}/policy.json")` | Чете съдържанието на локален текстов файл като низ. |
| `templatefile(...)` | `templatefile("init.sh.tftpl", { port = 8080 })` | Зарежда шаблон и замества променливите вътре в него. |
| `cidrsubnet(...)` | `cidrsubnet("10.0.0.0/16", 8, 1)` | Изчислява подмрежа автоматично: `"10.0.1.0/24"`. |

---

[⬅️ Предишна: 95-Cheatsheet. Terraform CLI Команди (init, plan, apply, state, import)](95-Cheatsheet-Terraform-CLI.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 97-Troubleshooting. Чести Грешки в Terraform (State Lock, Drift, Cycle)](97-Troubleshooting-Terraform-Errors.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
