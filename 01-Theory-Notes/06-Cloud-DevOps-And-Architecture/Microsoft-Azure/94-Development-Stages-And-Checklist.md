[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 04-01. Настройка на Application Insights & Azure Function в .NET — Syntax](04-01-Syntax-AppInsights-And-Functions.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

---

# ✅ 94. Етапи на Разработка и Чеклист за Пускане в Azure

> **Резюме:** Практически наръчник стъпка по стъпка: как да организирате, защитите и пуснете реално .NET приложение в Microsoft Azure от нулата до продукция.

---

## 1. Шестте Етапа на Пускане в Microsoft Azure

### Етап 1: Подготовка на Абонамента и Конвенция за Имена
1. Създайте отделна **Resource Group** за всяка среда (`rg-myshop-dev`, `rg-myshop-prod`) в най-близкия регион (`westeurope` или `germanywestcentral`).
2. Следвайте стандартната конвенция за имена на Microsoft (CAF): `app-myshop-prod`, `sql-myshop-prod`, `stmyshopprod`, `kv-myshop-prod`.

### Етап 2: Създаване на Данните и Файловете
1. Вдигнете **Azure SQL Database** или **Azure Database for PostgreSQL**.
2. Създайте **Storage Account** и нужните Blob контейнери за файловете.

### Етап 3: Сигурност и Сейф за Тайни (`Key Vault` + `Managed Identity`)
1. Създайте **Azure Key Vault** и запишете вътре всички Connection Strings и API ключове.
2. Включете **System-Assigned Managed Identity** на вашия App Service / Container App и му дайте роля **`Key Vault Secrets User`** и **`Storage Blob Data Contributor`**.

### Етап 4: Хостинг и Конфигурация на Приложението
1. Създайте **App Service** (или **Azure Container Apps**).
2. Задайте адреса на Key Vault (`KeyVault__VaultUri`) в App Settings.
3. Активирайте **HTTPS Only** и минимална TLS версия **1.2 / 1.3**.

### Етап 5: Наблюдение и Известия (`Application Insights`)
1. Свържете **Application Insights** към App Service.
2. Настройте **Alert Rule** (напр. при над 5 грешки `HTTP 500` за 5 минути да изпраща имейл).

### Етап 6: Автоматизация на Разходите и CI/CD
1. Задайте **Budget Alert** в Azure Cost Management (напр. предупреждение при 10$ / 50$).
2. Свържете GitHub Actions чрез **OIDC** (без постоянни пароли).

---

## 2. Финален Чеклист Преди Production в Azure

- [ ] **Нула пароли в конфига:** Премахнати ли са всички пароли от `appsettings.json` и App Settings в полза на **Key Vault + Managed Identity**?
- [ ] **HTTPS Only:** Включена ли е опцията `HTTPS Only = On` в App Service?
- [ ] **Always On (за платени планове):** Включено ли е `Always On = On` (за Basic B1 и нагоре), за да не заспива сайтът при липса на трафик?
- [ ] **SQL Firewall:** Ограничен ли е достъпът до базата данни (изключено публично IP или позволени само Azure услуги / VNet)?
- [ ] **Automated Backups:** Проверено ли е колко дни назад пази автоматични бекъпи базата данни (по подразбиране 7–35 дни)?

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 04-01. Настройка на Application Insights & Azure Function в .NET — Syntax](04-01-Syntax-AppInsights-And-Functions.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
