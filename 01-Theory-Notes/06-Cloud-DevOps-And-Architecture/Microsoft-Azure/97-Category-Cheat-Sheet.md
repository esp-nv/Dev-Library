[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 96. Контрол на Разходите (FinOps), Free Tier & Bicep IaC](96-Azure-CostManagement-And-Bicep.md) | [➡️ Следваща: 98. Common Errors, Permissions & Fixes](98-Common-Errors-And-Fixes.md)

---

# 📋 97. Azure CLI (`az`) & C# Azure SDK — Cheat Sheet

> **Резюме:** Бърз справочник с най-важните команди за работа с **Azure CLI** и основните NuGet пакети за интеграция в **.NET**.

---

## 1. Най-Използваните Команди в Azure CLI (`az`)

| Задача | Команда |
| :--- | :--- |
| Влизане в Azure акаунт | `az login` |
| Смяна на активен Subscription | `az account set --subscription "<Subscription-Name-Or-ID>"` |
| Създаване на Resource Group | `az group create -n rg-demo -l westeurope` |
| Списък с всички ресурси в група | `az resource list -g rg-demo -o table` |
| Изтриване на цяла Resource Group | `az group delete -n rg-demo --yes --no-wait` |
| Рестартиране на App Service | `az webapp restart -n <app-name> -g <rg-name>` |
| Логове на живо от App Service | `az webapp log tail -n <app-name> -g <rg-name>` |
| Включване на Managed Identity | `az webapp identity assign -n <app-name> -g <rg-name>` |

---

## 2. Основни NuGet Пакети за Azure в .NET

| Услуга в Azure | Официален NuGet Пакет | Основен Клиентски Клас |
| :--- | :--- | :--- |
| **Автентикация (OIDC / Managed Identity)** | `Azure.Identity` | `DefaultAzureCredential` |
| **Azure Blob Storage** | `Azure.Storage.Blobs` | `BlobServiceClient` |
| **Azure Key Vault (Secrets)** | `Azure.Extensions.AspNetCore.Configuration.Secrets` | `AddAzureKeyVault(...)` |
| **Azure Service Bus** | `Azure.Messaging.ServiceBus` | `ServiceBusClient` |
| **Application Insights** | `Microsoft.ApplicationInsights.AspNetCore` | `AddApplicationInsightsTelemetry()` |

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 96. Контрол на Разходите (FinOps), Free Tier & Bicep IaC](96-Azure-CostManagement-And-Bicep.md) | [➡️ Следваща: 98. Common Errors, Permissions & Fixes](98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
