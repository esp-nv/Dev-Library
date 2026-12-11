[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 97. Azure CLI (`az`) & C# Azure SDK — Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

---

# 🚫 98. Common Errors, Permissions & Fixes (Microsoft Azure)

> **Резюме:** Най-честите грешки, с които се сблъскват разработчиците в Azure (проблеми с RBAC права, затворени Firewall портове към базата данни, порт 8080 в Linux контейнери и Cold Start) и как да ги решите.

---

## 1. `HTTP 403 Forbidden` / `AuthorizationPermissionMismatch` (Key Vault / Blob Storage)

* **Причина:** Включили сте **Managed Identity** на вашия App Service, но сте забравили да му дадете съответната **RBAC роля** в секция **Access Control (IAM)** на Key Vault или Storage Account-а!
* **Решение:**
  * За четене на тайни добавете роля **`Key Vault Secrets User`**.
  * За качване/четене на файлове добавете роля **`Storage Blob Data Contributor`**.
  * *Забележка:* След добавяне на роля в Azure, понякога отнема **1–3 минути**, докато правата се обновят в кеша.

---

## 2. `Cannot open server 'myshop-sql' requested by the login. Client with IP address '...' is not allowed`

* **Причина:** По подразбиране защитната стена (Firewall) на **Azure SQL** и **Azure PostgreSQL** блокира всички външни IP адреси!
* **Решение:** В Azure Portal отворете ресурса на базата данни $\rightarrow$ **Networking** $\rightarrow$ натиснете **Add your client IPv4 address** (за достъп от вашия лаптоп) и сложете отметка на **Allow Azure services and resources to access this server** (за достъп от App Service).

---

## 3. `Application Error (HTTP 502 / 503)` след качване на Docker контейнер в App Service

* **Причина:** В .NET 8/9 стандартният порт в Docker контейнера е **`8080`**, докато по-стари настройки на Azure App Service очакват порт **`80`**.
* **Решение:** В **App Service $\rightarrow$ Settings $\rightarrow$ Environment variables** добавете променлива **`WEBSITES_PORT = 8080`**.

---

## 4. `CredentialUnavailableException` при използване на `DefaultAzureCredential` локално

* **Причина:** Пускате проекта на вашия компютър, но не сте влезли в Azure акаунта си в терминала или IDE-то.
* **Решение:** Отворете терминала и изпълнете **`az login`** (или влезте в акаунта си във Visual Studio / JetBrains Rider).

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 97. Azure CLI (`az`) & C# Azure SDK — Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
