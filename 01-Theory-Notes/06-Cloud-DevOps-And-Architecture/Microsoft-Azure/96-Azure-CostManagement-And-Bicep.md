[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md) | [➡️ Следваща: 97. Azure CLI (`az`) & C# Azure SDK Cheat Sheet](97-Category-Cheat-Sheet.md)

---

# 💰 96. Контрол на Разходите (FinOps), Free Tier & Bicep IaC

> **Резюме:** Как да тествате и учите Azure без да получите изненадваща сметка в края на месеца, кои услуги са **винаги безплатни** и как описваме инфраструктурата като код с **Azure Bicep**.

---

## 1. Петте Златни Правила за Контрол на Разходите в Azure

1. **Настройте Budget Alert още в Ден 1:** В Azure Portal $\rightarrow$ **Cost Management + Billing $\rightarrow$ Budgets** задайте месечен бюджет от **10 €** с имейл известия при 50%, 80% и 100%.
2. **Внимавайте за „скрити“ скъпи опции при създаване на база данни:** Когато създавате **Azure SQL Database** в портала, по подразбиране той избира скъп план (*General Purpose — ~300$/мес.*)! Винаги сменяйте плана на **Basic (~5$/мес.)** или **Serverless** (който заспива след 1 час неактивност).
3. **Използвайте Always-Free услугите за учебни проекти:**
   * **Azure App Service (F1):** Безплатен до 10 уеб приложения.
   * **Azure Container Apps:** Първите 180 000 vCPU-секунди и 2 милиона заявки на месец са безплатни.
   * **Azure Functions:** 1 милион безплатни изпълнения на месец.
   * **Azure Cosmos DB:** Безплатно ниво с 1000 RU/s и 25 GB хранилище завинаги.
4. **Изтривайте цялата `Resource Group` след упражнения:** `az group delete --name rg-test --yes --no-wait` изчиства 100% от ресурсите, дисковете и публичните IP адреси.

---

## 2. Какво е Azure Bicep? (Infrastructure as Code)

Вместо да кликате 50 пъти в Azure Portal, за да създадете сървърите за `Production`, в индустрията използваме **Infrastructure as Code (IaC)**. **Azure Bicep** е модерният, четим език на Microsoft (наследник на сложните ARM JSON шаблони), в който описвате ресурсите си във файл **`main.bicep`**:

```bicep
// Файл: main.bicep — Създава Storage Account и App Service Plan декларативно
param location string = resourceGroup().location

resource storageAccount 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: 'stmyshopprod2026'
  location: location
  sku: { name: 'Standard_LRS' }
  kind: 'StorageV2'
}
```
Изпълнява се с една команда: `az deployment group create --resource-group rg-myshop-prod --template-file main.bicep`.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md) | [➡️ Следваща: 97. Azure CLI (`az`) & C# Azure SDK Cheat Sheet](97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
