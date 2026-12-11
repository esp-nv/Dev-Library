[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 00-Intro. Какво е Microsoft Azure?](00-Intro-Microsoft-Azure-Basics.md) | [➡️ Следваща: 01-01. Създаване и Deploy с Azure CLI — Syntax](01-01-Syntax-Azure-CLI-AppService.md)

---

# ☁️ 01-00. Хостинг в Azure: App Service, Container Apps & AKS (Теория)

> **Резюме:** Когато сте готови да качите вашето ASP.NET Core Web API или Blazor / React приложение в Microsoft Azure, имате **четири основни опции за хостинг**. Изборът зависи от това дали искате максимална простота (**App Service**), модерни микросървиси с мащабиране до нула (**Azure Container Apps**), или пълен контрол върху Kubernetes клъстер (**AKS**).

---

## 1. Визуално Дърво за Избор на Правилната Услуга

```text
  [ Искам да кача моето приложение в Azure ]
                       │
                       ├──► Имам просто уеб приложение или REST API (монолит)
                       │    и НЕ искам да се занимавам с Kubernetes/YAML:
                       │    └──► ✅ AZURE APP SERVICE (Най-бърз и лесен старт!)
                       │
                       ├──► Имам Docker контейнери / микросървиси, искам мащабиране
                       │    до 0 (без плащане при липса на трафик), но БЕЗ сложен K8s:
                       │    └──► ✅ AZURE CONTAINER APPS (Златната среда!)
                       │
                       ├──► Имам 20+ микросървиса, сложни мрежови правила и DevOps екип:
                       │    └──► ✅ AZURE KUBERNETES SERVICE (AKS)
                       │
                       └──► Имам кратка фонова задача (обработка на снимка, Cron job):
                            └──► ✅ AZURE FUNCTIONS (Serverless)
```

---

## 2. Подробно Сравнение на Услугите

| Характеристика | Azure App Service | Azure Container Apps | Azure Kubernetes Service (AKS) |
| :--- | :--- | :--- | :--- |
| **Какво качвате?** | Директно компилиран `.NET` код **или** Docker Image | Само **Docker Image** | Само **Docker Image** + K8s YAML файлове |
| **Сложност за начинаещи** | **Много ниска** (готово за 2 минути) | **Ниска / Средна** | **Висока** (изисква знания по Kubernetes) |
| **Deployment Slots (Blue-Green)** | **Да (вградено)** — качвате в `Staging` слот и разменяте с 1 клик! | Да (Revisions — разделяне на трафика в %) | Да (чрез Ingress / ArgoCD) |
| **Scale to Zero (0 лв. без трафик)** | Не (плащате за App Service Plan 24/7, има Free F1 ниво за тестове) | **Да!** (Ако няма заявки, спира контейнерите и не плащате) | Не (плащате постоянно за Worker Nodes) |
| **Автоматичен HTTPS (SSL)** | **Да, напълно безплатно** (`*.azurewebsites.net`) | **Да, напълно безплатно** | Изисква ръчна настройка (`cert-manager`) |

---

## 3. Как Работи `App Service Plan`? (Важен Капан за Разходите!)

В Azure App Service вие не плащате за всяко отделно уеб приложение, а за **App Service Plan** (виртуалния сървър отдолу):
* Можете да качите **5 различни API-та и сайта върху един и същ App Service Plan** и да плащате само една месечна цена!
* Основни ценови нива (SKU):
  * **`F1` (Free):** Безплатен (60 мин. CPU на ден, заспива при неактивност — идеален за учене!).
  * **`B1` (Basic):** ~13$/мес. (постоянно активен, поддържа собствен домейн и безплатен SSL).
  * **`S1` / `P1v3` (Standard / Premium):** Продукционни нива с **Deployment Slots** и автоматично мащабиране до 10–30 инстанции.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 00-Intro. Какво е Microsoft Azure?](00-Intro-Microsoft-Azure-Basics.md) | [➡️ Следваща: 01-01. Създаване и Deploy с Azure CLI — Syntax](01-01-Syntax-Azure-CLI-AppService.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
