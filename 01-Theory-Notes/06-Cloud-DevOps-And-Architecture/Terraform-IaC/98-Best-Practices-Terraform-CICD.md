[⬅️ Предишна: 97-Troubleshooting. Чести Грешки в Terraform (State Lock, Drift, Cycle)](97-Troubleshooting-Terraform-Errors.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 99-Interview-Questions. Въпроси за Интервю по Terraform & IaC](99-Interview-Questions-Terraform-IaC.md)

---

# 🏗️ 98-Best-Practices. Сигурност, Тайни и CI/CD Автоматизация с GitHub Actions

> **Резюме:** Инженерни стандарти за структуриране на Terraform среди, управление на пароли без хардкодване и автоматизиран CI/CD работен поток (**`plan` при Pull Request, `apply` при Merge в `main`**).

---

## 1. Златни Правила за Продукционен Terraform

1. **Изолирайте средите в отделни директории с отделен State файл:** Не използвайте Terraform Workspaces за разделяне на Dev и Prod — една грешка в избора на workspace може да изтрие продукцията. Използвайте отделни папки `environments/dev/` и `environments/prod/` с отделни `backend` ключове.
2. **Никога не хардкодвайте пароли в `.tf` или `tfvars`:**
   * За генериране на случайни пароли използвайте ресурса `random_password` и го записвайте директно в **AWS Secrets Manager** или **Azure Key Vault** чрез Terraform.
   * За четене на съществуващи тайни използвайте `data "aws_secretsmanager_secret_version"`.
3. **Заключвайте версиите на Providers (`~>`):** Винаги използвайте песимистично ограничение (`version = "~> 5.0"`), за да не счупи нова major версия инфраструктурата ви при `terraform init`.
4. **Използвайте OIDC вместо статични AWS/Azure ключове в GitHub Actions:** Свържете GitHub Actions с AWS IAM / Azure Entra ID чрез **OpenID Connect (OIDC)** за временни 15-минутни токени без да записвате `AWS_SECRET_ACCESS_KEY` в GitHub Secrets.

---

## 2. Примерен CI/CD Pipeline (`.github/workflows/terraform.yml`)

```yaml
name: Terraform CI/CD

on:
  pull_request:
    paths: ["infrastructure/**"]
  push:
    branches: ["main"]
    paths: ["infrastructure/**"]

jobs:
  terraform:
    runs-on: ubuntu-latest
    defaults:
      run:
        working-directory: infrastructure/environments/prod

    steps:
      - uses: actions/checkout@v4

      - uses: hashicorp/setup-terraform@v3
        with:
          terraform_version: 1.9.8

      - name: Terraform Format & Init
        run: |
          terraform fmt -check
          terraform init

      - name: Terraform Validate & Plan
        run: |
          terraform validate
          terraform plan -out=tfplan

      # Изпълнява apply САМО след одобрен Pull Request и Merge в main!
      - name: Terraform Apply
        if: github.ref == 'refs/heads/main' && github.event_name == 'push'
        run: terraform apply -auto-approve tfplan
```

---

[⬅️ Предишна: 97-Troubleshooting. Чести Грешки в Terraform (State Lock, Drift, Cycle)](97-Troubleshooting-Terraform-Errors.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🏗️ Terraform & IaC](README.md) | [➡️ Следваща: 99-Interview-Questions. Въпроси за Интервю по Terraform & IaC](99-Interview-Questions-Terraform-IaC.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
