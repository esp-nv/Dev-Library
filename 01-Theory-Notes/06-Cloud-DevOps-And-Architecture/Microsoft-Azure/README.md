[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Microsoft Azure?](00-Intro-Microsoft-Azure-Basics.md)

---

# ☁️ Microsoft Azure (`Microsoft-Azure/`)

> **Резюме на модула:** Пълно ръководство за начинаещи по **Microsoft Azure** — естествената облачна платформа за C# / ASP.NET Core разработчици. Разглежда йерархията на ресурсите, моделите **IaaS / PaaS / Serverless**, основните услуги за хостинг (**App Service**, **Container Apps**, **AKS**), бази данни и хранилища (**Azure SQL**, **Blob Storage**) и управлението на тайни и права (**Key Vault** & **Entra ID / RBAC**).

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Какво е Microsoft Azure? (IaaS, PaaS, Serverless & Йерархия)](00-Intro-Microsoft-Azure-Basics.md)** — Житейската аналогия, как са организирани Subscription и Resource Group, и визуална схема на облачна архитектура.

### Лекции (Теория + Подробно Коментиран Azure CLI & C# SDK Синтаксис)
1. **Хостинг на Приложения: Azure App Service & Azure Container Apps**
   * [01-00. Теория: App Service срещу Container Apps срещу AKS (Кога Кое да Изберем?)](01-00-Azure-Compute-And-Hosting.md)
   * [01-01. Синтаксис: Създаване и Deploy на ASP.NET Core с Azure CLI (`az`)](01-01-Syntax-Azure-CLI-AppService.md)
2. **Данни и Файлове: Azure Blob Storage & Azure SQL Database**
   * [02-00. Теория: Съхранение на Снимки/Документи (Blob Storage) & Управлявани Бази](02-00-Azure-Storage-And-Databases.md)
   * [02-01. Синтаксис: Качване и Четене на Файлове от C# (`Azure.Storage.Blobs`)](02-01-Syntax-CSharp-Blob-Storage.md)
3. **Сигурност и Тайни: Azure Key Vault, Managed Identity & RBAC**
   * [03-00. Теория: Как C# Приложението Чете Тайни Без Нито Една Парола (Managed Identity)](03-00-Azure-Security-KeyVault-And-Identity.md)
   * [03-01. Синтаксис: Интеграция на Azure Key Vault в ASP.NET Core (`Program.cs`)](03-01-Syntax-CSharp-KeyVault.md)
4. **Мониторинг, Опашки и Безсървърни Функции (Application Insights, Service Bus & Functions)**
   * [04-00. Теория: Наблюдение на Живо (Application Insights), Azure Functions & Service Bus](04-00-Azure-Monitoring-And-Messaging.md)
   * [04-01. Синтаксис: Настройка на Application Insights & Azure Function в .NET](04-01-Syntax-AppInsights-And-Functions.md)

### Инженерни Справочници (94–99)
* **[94. Етапи на Разработка и Чеклист за Пускане в Azure](94-Development-Stages-And-Checklist.md)** — Стъпка по стъпка от безплатен акаунт до защитена продукционна среда.
* **[95. Блок Схеми и Архитектурни Диаграми (Microsoft Azure)](95-Architecture-Diagrams-And-Flowcharts.md)** — Реална уеб архитектура с Front Door, App Service, Azure SQL, Blob Storage и Key Vault.
* **[96. Контрол на Разходите (FinOps), Безплатни Нива (Free Tier) & Bicep IaC](96-Azure-Cost-Management-And-Bicep.md)** — Как да не получите изненадваща сметка в края на месеца.
* **[97. Azure CLI (`az`) & C# Azure SDK Cheat Sheet](97-Category-Cheat-Sheet.md)** — Бърз справочник за ежедневна работа.
* **[98. Common Errors, Permissions & Fixes (Azure)](98-Common-Errors-And-Fixes.md)** — Най-честите грешки с RBAC права, Firewall и Cold Start.
* **[99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)** — Въпроси за Cloud и .NET интервюта.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Microsoft Azure?](00-Intro-Microsoft-Azure-Basics.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
