[⬅️ Предишна: 01-01. Синтаксис: Първи Конфигурации за AWS (S3) и Azure (Resource Group)](01-01-Syntax-HCL-AWS-And-Azure.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 02-01. Синтаксис: Динамични Конфигурации с variables.tf, locals и outputs.tf](02-01-Syntax-Variables-Locals-Outputs.md)

---

# 🏗️ 02-00. Теория: Типове Променливи, `tfvars` Файлове и `data` Източници

> **Резюме:** За да не повтаряте едни и същи имена и настройки за Dev, Staging и Prod, Terraform разделя данните на **входни параметри (`variable`)**, **вътрешни изчислени константи (`locals`)**, **изходни резултати (`output`)** и **четене на съществуващи облачни ресурси (`data`)**.

---

## 1. Четирите Начина за Работа с Данни в Terraform

```text
┌──────────────────────┐     ┌──────────────────────┐     ┌──────────────────────┐
│  variable (Вход)     │ ──► │   locals (Логика)    │ ──► │  resource (Облак)    │
│  • env = "prod"      │     │   • prefix =         │     │  • Създава ресурса   │
│  • instance_type     │     │     "app-\${var.env}" │     │    с изчислените     │
└──────────────────────┘     └──────────────────────┘     │    имена и тагове    │
                                                          └──────────┬───────────┘
┌──────────────────────┐                                             │
│  data (Четене)       │ ────────────────────────────────────────────┤
│  • Взима ID на вече  │                                             ▼
│    съществуваща VPC  │                                  ┌──────────────────────┐
│    или Ubuntu AMI    │                                  │  output (Изход)      │
└──────────────────────┘                                  │  • Връща публично IP │
                                                          │    или RDS Endpoint  │
                                                          └──────────────────────┘
```

### 1.1. Input Variables (`variable`) и Приоритет на Зареждане
Когато дефинирате `variable "environment" {}`, Terraform търси стойността ѝ в строго определен ред (от най-нисък към най-висок приоритет):
1. `default` стойност в самия `variable` блок.
2. Променливи на средата във формат `TF_VAR_<име>` (напр. `export TF_VAR_environment="prod"`).
3. Файл `terraform.tfvars` (зарежда се автоматично, ако съществува).
4. Файлове `*.auto.tfvars` (по азбучен ред).
5. Флаг в командния ред: `terraform apply -var-file="prod.tfvars"` или `-var="environment=prod"` (**най-висок приоритет**).

* **Чувствителни променливи (`sensitive = true`):** Когато подавате парола за база данни, добавете `sensitive = true` в `variable` блока — така Terraform ще маскира стойността като `(sensitive value)` в логовете на `plan` и `apply`.

### 1.2. Local Values (`locals`)
Приличат на `private readonly` полета в C#. Служат за комбиниране на низове, стандартни тагове или условни изрази, за да не пишете `var.project-${var.env}` на 20 места.

### 1.3. Data Sources (`data`)
За разлика от `resource` (който **създава** обект), блокът **`data` само чете информация** за ресурс, който вече съществува в облака (например създаден от друг екип VPC или най-новият официален Ubuntu 24.04 образ в AWS).

### 1.4. Output Values (`output`)
Извеждат важни резултати на екрана след `terraform apply` (например URL адреса на Load Balancer-а или Connection String-а) и позволяват на други Terraform проекти да ги прочетат.

---

[⬅️ Предишна: 01-01. Синтаксис: Първи Конфигурации за AWS (S3) и Azure (Resource Group)](01-01-Syntax-HCL-AWS-And-Azure.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 02-01. Синтаксис: Динамични Конфигурации с variables.tf, locals и outputs.tf](02-01-Syntax-Variables-Locals-Outputs.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
