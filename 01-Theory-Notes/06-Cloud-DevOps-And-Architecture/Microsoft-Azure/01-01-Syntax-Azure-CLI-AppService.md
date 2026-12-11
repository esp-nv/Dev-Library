[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 01-00. Хостинг в Azure: App Service, Container Apps & AKS](01-00-Azure-Compute-And-Hosting.md) | [➡️ Следваща: 02-00. Данни и Файлове: Blob Storage & Azure SQL](02-00-Azure-Storage-And-Databases.md)

---

# ☁️ 01-01. Създаване и Deploy с Azure CLI (`az`) — Syntax

> **Резюме:** Пълен набор от команди за терминала с **Azure CLI (`az`)**, чрез които за 2 минути ще създадете **Resource Group**, ще вдигнете безплатен **Linux App Service** за .NET 9, ще качите приложението си и накрая ще изтриете всичко с една команда, за да не трупате разходи.

---

## 1. Влизане в Акаунта и Избор на Регион

```bash
# 1. Влизане в Azure през браузъра
az login

# 2. Проверка на активния абонамент (Subscription)
az account show --output table

# 3. Списък с най-близките европейски региони (препоръчително: westeurope, northeurope, germanywestcentral)
az account list-locations --query "[?metadata.regionCategory=='Recommended'].{Name:name, DisplayName:displayName}" -o table
```

---

## 2. Създаване на App Service и Deploy на .NET Web API (От Нулата)

```bash
# Задаваме променливи в терминала, за да не повтаряме имената
RG_NAME="rg-myshop-demo"
LOCATION="westeurope"
PLAN_NAME="plan-myshop-free"
# ВАЖНО: Името на Web App-а трябва да е глобално уникално в целия свят (става <име>.azurewebsites.net)!
APP_NAME="myshop-api-ivan-2026"

# Стъпка 1: Създаваме Resource Group (папката за целия проект)
az group create --name \(RG_NAME --location\)LOCATION

# Стъпка 2: Създаваме БЕЗПЛАТЕН Linux App Service Plan (SKU: F1)
az appservice plan create \
  --name \$PLAN_NAME \
  --resource-group \$RG_NAME \
  --sku F1 \
  --is-linux

# Стъпка 3: Създаваме самото уеб приложение с .NET 9 runtime
az webapp create \
  --name \$APP_NAME \
  --resource-group \$RG_NAME \
  --plan \$PLAN_NAME \
  --runtime "DOTNETCORE:9.0"

# Стъпка 4: Задаваме променливи на средата (App Settings — заместват appsettings.json!)
az webapp config appsettings set \
  --name \$APP_NAME \
  --resource-group \$RG_NAME \
  --settings ASPNETCORE_ENVIRONMENT="Production" FeatureFlags__EnableSwagger="true"

# Стъпка 5: Компилираме и качваме .NET проекта директно от папката на .csproj файла!
dotnet publish -c Release -o ./publish
cd publish && zip -r ../app.zip . && cd ..

az webapp deploy \
  --name \$APP_NAME \
  --resource-group \$RG_NAME \
  --src-path ./app.zip \
  --type zip

# Готово! Приложението ви вече работи на адрес: https://azurewebsites.net
```

---

## 3. Алтернатива: Стартиране на Docker Container с Azure Container Apps

Ако искате да пуснете директно вашия Docker Image от `ghcr.io` с автоматично мащабиране до нула:

```bash
# Създава среда и стартира контейнера за 1 минута с една команда (az containerapp up)
az containerapp up \
  --name myshop-container-api \
  --resource-group \$RG_NAME \
  --location \$LOCATION \
  --image ghcr.io/myuser/myshop-api:1.0.0 \
  --target-port 8080 \
  --ingress external
```

---

## 4. Преглед на Логове и Почистване на Ресурсите (Задължително След Тест!)

```bash
# 1. Следене на конзолните логове на живо от Azure App Service в терминала
az webapp log tail --name \(APP_NAME --resource-group\)RG_NAME

# 2. ИЗТРИВАНЕ НА ВСИЧКО С ЕДНА КОМАНДА (Златното правило на Resource Group!)
# Когато приключите с упражненията, изтрийте цялата папка, за да сте 100% сигурни, че няма останали платени услуги:
az group delete --name \$RG_NAME --yes --no-wait
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 01-00. Хостинг в Azure: App Service, Container Apps & AKS](01-00-Azure-Compute-And-Hosting.md) | [➡️ Следваща: 02-00. Данни и Файлове: Blob Storage & Azure SQL](02-00-Azure-Storage-And-Databases.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
