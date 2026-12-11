[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 02-01. Качване и Четене на Файлове от C# (`Azure.Storage.Blobs`) — Syntax](02-01-Syntax-CSharp-Blob-Storage.md) | [➡️ Следваща: 03-01. Интеграция на Azure Key Vault в ASP.NET Core — Syntax](03-01-Syntax-CSharp-KeyVault.md)

---

# ☁️ 03-00. Сигурност и Тайни: Azure Key Vault, Managed Identity & RBAC (Теория)

> **Резюме:** Най-голямата грешка при облачните приложения е да държите пароли за бази данни, API ключове (Stripe, SendGrid) или сертификати в `appsettings.json`. В Azure ги съхраняваме в криптирания сейф **Azure Key Vault**, а приложението ни влиза в него без нито една парола чрез **Managed Identity** и ролеви права (**RBAC**).

---

## 1. Как Работи Zero-Secret Архитектурата (Managed Identity + Key Vault)?

Представете си **Managed Identity** като **електронна служебна карта**, която Azure издава автоматично на вашия App Service или Container App. Когато приложението почука на вратата на **Key Vault** или **Blob Storage**, Azure проверява служебната му карта и му дава достъп — **без вие да пишете пароли никъде в кода**:

```text
  [ Azure App Service: "myshop-api" ]
  (Има включен System-Assigned Managed Identity — "Служебна карта №77")
                 │
                 │ 1. "Здравей Key Vault, аз съм App Service №77. Дай ми JWT ключа!"
                 ▼
  [ Microsoft Entra ID (Проверява дали №77 има роля 'Key Vault Secrets User') ]
                 │
                 │ 2. Потвърдено ✅ ──► Издава временен вътрешен токен
                 ▼
  [ Azure Key Vault: "kv-myshop-prod" ]
  (Криптиран хардуерен сейф: пази ConnectionStrings, JWT Keys, API Keys)
                 │
                 │ 3. Връща тайната директно в паметта на ASP.NET Core!
                 ▼
  [ IConfiguration["JwtSettings:SecretKey"] в C# ]
```

---

## 2. Как Работи `DefaultAzureCredential` в C#? (Един Код за Лаптоп и Облак!)

Библиотеката **`Azure.Identity`** ви дава класа **`DefaultAzureCredential`**, който умнo проверява къде се изпълнява кодът в момента:
1. **На вашия лаптоп (по време на разработка):** Автоматично взима вашия личен акаунт от Visual Studio, Rider или `az login`!
2. **В облака (Azure App Service / AKS):** Автоматично използва **Managed Identity** на сървъра!
* Така **не пишете `if (env.IsDevelopment())`** — един и същ C# код работи навсякъде!

---

## 3. RBAC (Role-Based Access Control) — Принципът на Най-Малките Права

В Azure правата се дават по формулата: **`Кой` (Identity) + `Каква роля` (Role) + `Къде` (Scope)**:
* **`Key Vault Secrets User`:** Може само да **чете** тайните (идеално за уеб приложението — дори някой да го хакне, не може да промени или изтрие ключовете!).
* **`Storage Blob Data Contributor`:** Може да чете, качва и трие файлове в Blob Storage.
* **`Owner` / `Contributor`:** Администраторски роли само за хора / DevOps, **никога** за самото приложение!

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 02-01. Качване и Четене на Файлове от C# (`Azure.Storage.Blobs`) — Syntax](02-01-Syntax-CSharp-Blob-Storage.md) | [➡️ Следваща: 03-01. Интеграция на Azure Key Vault в ASP.NET Core — Syntax](03-01-Syntax-CSharp-KeyVault.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
