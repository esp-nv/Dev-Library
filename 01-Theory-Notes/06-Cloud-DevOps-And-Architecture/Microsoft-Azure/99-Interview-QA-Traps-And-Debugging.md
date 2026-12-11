[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 98. Common Errors, Permissions & Fixes](98-Common-Errors-And-Fixes.md)

---

# 🎯 99. Interview Q&A, Скрити Капани & Debugging (Microsoft Azure)

> **Резюме:** Най-често задаваните въпроси за **Microsoft Azure** на интервюта за .NET и Cloud разработчици, плюс важни архитектурни детайли.

---

## 1. Въпроси и Отговори за Технически Интервюта

### Q1: Какво е Managed Identity в Azure и как решава проблема със съхранението на пароли?
**Отговор:** **Managed Identity** е автоматично управлявана самоличност в Microsoft Entra ID, прикачена към даден Azure ресурс (напр. App Service или AKS Pod). Тя позволява на приложението да се автентикира пред други услуги (Key Vault, Azure SQL, Blob Storage) чрез краткотрайни вътрешни токени, без да се налага разработчиците да пазят пароли, Client Secrets или Connection Strings в конфигурационните файлове.

### Q2: Кога бихте избрали Azure App Service, кога Azure Container Apps и кога AKS?
**Отговор:**
* **Azure App Service:** За стандартни уеб приложения и REST API-та (монолити), когато искаме бърз PaaS хостинг, вградени Deployment Slots и минимална поддръжка.
* **Azure Container Apps:** За модерни микросървиси в Docker контейнери, които се нуждаят от автоматично мащабиране според събития (KEDA) и **мащабиране до нула (Scale to Zero)** без сложността на управление на Kubernetes клъстер.
* **Azure Kubernetes Service (AKS):** За големи и сложни платформи с много микросървиси, които изискват пълен контрол върху мрежата, Service Mesh, специфични политики и преносимост между различни облаци.

### Q3: Какво представляват Deployment Slots в Azure App Service?
**Отговор:** **Deployment Slots** са отделни живи инстанции на същия App Service (напр. `staging` слот), работещи в рамките на същия App Service Plan. Можем да качим новата версия в `staging`, да я загреем и тестваме, и след това да направим **Swap** — Azure разменя виртуалните IP адреси между `staging` и `production` за милисекунди с **нулево прекъсване (Zero-Downtime)** и мигновен откат при нужда.

### Q4: Каква е разликата между вертикално мащабиране (Scale Up) и хоризонтално мащабиране (Scale Out) в Azure?
**Отговор:**
* **Scale Up (Вертикално):** Преминаване към по-мощен сървър (повече CPU и RAM — напр. от план `B1` към `P1v3`).
* **Scale Out (Хоризонтално):** Увеличаване на броя паралелни инстанции (сървъри) на приложението (напр. от 2 на 6 инстанции), като Load Balancer-ът разпределя трафика между тях.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 98. Common Errors, Permissions & Fixes](98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
