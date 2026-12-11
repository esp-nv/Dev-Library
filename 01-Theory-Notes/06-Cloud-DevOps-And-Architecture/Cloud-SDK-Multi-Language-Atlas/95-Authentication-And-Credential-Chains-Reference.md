[⬅️ Предишна](94-Cloud-SDK-Packages-And-Dependencies-Matrix.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](96-Error-Handling-Retries-And-Resilience.md)

---

# 🔐 95: Authentication & Credential Chains Reference

Справочник за автоматичните вериги за удостоверяване (*Default Credential Chains*) и задължителните променливи на средата в AWS и Microsoft Azure.

---

## 1. Ред на търсене (Resolution Order)

Когато не подадете изрични ключове в кода, SDK клиентите търсят идентификационни данни в строго определен ред:

| Приоритет | AWS (`DefaultCredentialsProvider` / `boto3`) | Microsoft Azure (`DefaultAzureCredential`) |
| :--- | :--- | :--- |
| **1 (Най-висок)** | **Environment Variables** (`AWS_ACCESS_KEY_ID`, `AWS_SECRET_ACCESS_KEY`, `AWS_SESSION_TOKEN`) | **Environment Variables** (`AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` или `AZURE_CLIENT_CERTIFICATE_PATH`) |
| **2** | **Web Identity Token / OIDC** (`AWS_WEB_IDENTITY_TOKEN_FILE`, `AWS_ROLE_ARN` — за EKS IRSA и GitHub Actions) | **Workload Identity** (OIDC федерация за AKS и GitHub Actions) |
| **3** | **Shared Config & Credentials** (`~/.aws/credentials` и `~/.aws/config`, профил `AWS_PROFILE`) | **Managed Identity** (System-Assigned или User-Assigned на VM, App Service, Functions, ACA) |
| **4** | **ECS Container Credentials** (`AWS_CONTAINER_CREDENTIALS_RELATIVE_URI`) | **Developer Tools (CLI)** (`az login` чрез Azure CLI) |
| **5 (Най-нисък)** | **EC2 Instance Metadata Service (IMDSv2)** | **IDE Credentials** (Azure PowerShell, Visual Studio, VS Code) |

---

## 2. Ключови променливи на средата (Environment Variables)

### Amazon Web Services (AWS)
```bash
export AWS_REGION="eu-central-1"
export AWS_DEFAULT_REGION="eu-central-1"
# Само за локална разработка с профили:
export AWS_PROFILE="dev-sandbox"
# Задава се автоматично в EKS / OIDC:
export AWS_ROLE_ARN="arn:aws:iam::123456789012:role/MyServiceRole"
export AWS_WEB_IDENTITY_TOKEN_FILE="/var/run/secrets/https://amazonaws.com"
```

### Microsoft Azure
```bash
export AZURE_TENANT_ID="00000000-0000-0000-0000-000000000000"
export AZURE_CLIENT_ID="11111111-1111-1111-1111-111111111111"
# Само при Service Principal със секрет (избягвайте в продукция):
export AZURE_CLIENT_SECRET="super-secret-value"
```

---

## 3. Оптимизация на скоростта в продукция

`DefaultAzureCredential` проверява последователно всички източници (включително локални CLI инструменти), което може да забави *Cold Start* в сървърлес среда. В продукция използвайте специализиран клас или изключете ненужните източници:

* **В облака (VM / App Service / Functions):** Използвайте директно `ManagedIdentityCredential()` (или `ManagedIdentityCredential(clientId)` при User-Assigned).
* **Локално при разработка:** Използвайте `AzureCliCredential()` или `ChainedTokenCredential(new ManagedIdentityCredential(), new AzureCliCredential())`.

---

[⬅️ Предишна](94-Cloud-SDK-Packages-And-Dependencies-Matrix.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](96-Error-Handling-Retries-And-Resilience.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
