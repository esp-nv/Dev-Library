[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 03-00. Сигурност и Тайни: Azure Key Vault & Managed Identity](03-00-Azure-Security-KeyVault-And-Identity.md) | [➡️ Следваща: 04-00. Мониторинг, Опашки и Безсървърни Функции](04-00-Azure-Monitoring-And-Messaging.md)

---

# ☁️ 03-01. Интеграция на Azure Key Vault в ASP.NET Core (`Program.cs`) — Syntax

> **Резюме:** Как да създадете **Azure Key Vault** с Azure CLI, да включите **Managed Identity** на вашия App Service и с 4 реда код в `Program.cs` да заредите всички тайни директно в стандартния `IConfiguration` на .NET.

---

## 1. Създаване на Key Vault и Включване на Managed Identity (`az` CLI)

```bash
RG_NAME="rg-myshop-prod"
APP_NAME="myshop-api-ivan-2026"
KV_NAME="kv-myshop-ivan-2026"      # Глобално уникално име (3–24 символа)

# 1. Създаваме Azure Key Vault (с включена RBAC оторизация)
az keyvault create \
  --name \$KV_NAME \
  --resource-group \$RG_NAME \
  --location westeurope \
  --enable-rbac-authorization true

# 2. Записваме тайна в Key Vault!
# ВАЖНО: В Key Vault имената НЕ позволяват двоеточие ':', затова ползваме ДВОЙНО ТИРЕ '--'!
# 'ConnectionStrings--DefaultConnection' автоматично става 'ConnectionStrings:DefaultConnection' в C#!
az keyvault secret set \
  --vault-name \$KV_NAME \
  --name "ConnectionStrings--DefaultConnection" \
  --value "Server=tcp:myshop-sql.database.windows.net;Database=ShopDb;Authentication=Active Directory Default;"

# 3. Включваме System-Assigned Managed Identity на нашия App Service и взимаме ID-то му
PRINCIPAL_ID=\$(az webapp identity assign \
  --name \$APP_NAME \
  --resource-group \$RG_NAME \
  --query principalId --output tsv)

# 4. Даваме на App Service ролята 'Key Vault Secrets User' (само право за четене на тайни!)
KV_ID=\$(az keyvault show --name \(KV_NAME --resource-group\)RG_NAME --query id --output tsv)

az role assignment create \
  --role "Key Vault Secrets User" \
  --assignee \$PRINCIPAL_ID \
  --scope \$KV_ID
```

---

## 2. Свързване на Key Vault в `Program.cs` (ASP.NET Core)

Инсталирайте официалния разширителен пакет за .NET Configuration:

```bash
dotnet add package Azure.Extensions.AspNetCore.Configuration.Secrets
dotnet add package Azure.Identity
```

Добавете тези редове в **`Program.cs`**:

```csharp
using Azure.Identity;

var builder = WebApplication.CreateBuilder(args);

// Четем адреса на Key Vault от appsettings.json или App Settings (напр. "https://azure.net")
var keyVaultUri = builder.Configuration["KeyVault:VaultUri"];

if (!string.IsNullOrWhiteSpace(keyVaultUri))
{
    // Свързва Key Vault към стандартния IConfiguration на .NET!
    // Всички тайни от сейфа вече се четат с builder.Configuration["ConnectionStrings:DefaultConnection"]!
    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUri),
        new DefaultAzureCredential());
}

// Пример: Използване на тайната без да знаем откъде е дошла
var connString = builder.Configuration.GetConnectionString("DefaultConnection");

var app = builder.Build();
app.Run();
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 03-00. Сигурност и Тайни: Azure Key Vault & Managed Identity](03-00-Azure-Security-KeyVault-And-Identity.md) | [➡️ Следваща: 04-00. Мониторинг, Опашки и Безсървърни Функции](04-00-Azure-Monitoring-And-Messaging.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
