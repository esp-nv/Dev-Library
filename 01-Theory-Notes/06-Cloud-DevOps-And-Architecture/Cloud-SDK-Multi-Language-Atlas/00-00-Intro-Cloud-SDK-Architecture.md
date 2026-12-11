[⬅️ Предишна: Съдържание на модула](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-00. Object Storage Теория](01-00-Object-Storage-Theory.md)

---

# ☁️ 00-00. Intro & Cloud SDK Architecture (Credential Chains, Async I/O & Retries)

> **Резюме:** Независимо дали пишете на **Python**, **C#**, **JavaScript** или **Java**, официалните SDK библиотеки на AWS и Microsoft Azure работят по едни и същи архитектурни принципи: обвиват REST/HTTPS заявки, управляват автоматично автентикацията чрез **Default Credential Chain**, преизползват HTTP връзки и правят интелигентен **Exponential Backoff Retry** при временни мрежови грешки.

---

## 1. Как Работи Един Cloud SDK Под Капака?

```text
┌───────────────────────────┐      ┌─────────────────────────────────────────────────────┐
│   Вашият Код              │      │                 Cloud SDK (v2 / v3)                 │
│  (Python / C# / JS / Java)│ ───► │ 1. Credential Provider (Намира IAM Role / Identity) │
└───────────────────────────┘      │ 2. Request Signer (Подписва заявката с SigV4 / OAuth) │
                                   │ 3. HTTP Connection Pool (Keep-Alive сокети)          │
                                   │ 4. Retry Engine (Exponential Backoff + Jitter)      │
                                   └──────────────────────────┬──────────────────────────┘
                                                              │ HTTPS (TLS 1.2+)
                                                              ▼
                                              ┌───────────────────────────────┐
                                              │   AWS / Azure Cloud Endpoints │
                                              │  (s3.eu-central-1.amazonaws)  │
                                              └───────────────────────────────┘
```

---

## 2. Златните Правила за Всички 4 Езика (Production Best Practices)

1. **Един споделен SDK клиент (Singleton / Client Reuse):**
   * Създаването на нов `S3Client` / `BlobServiceClient` отваря нови TCP и TLS връзки и презарежда метаданните за автентикация.
   * Винаги инстанцирайте клиента **веднъж** (в DI контейнера на C#/Java или извън `handler` функцията в Python/Node.js Lambda) и го преизползвайте за всички заявки.
2. **Default Credential Provider Chain (Нула хардкоднати ключове):**
   * Всички модерни SDK-та (`boto3`, `AWSSDK.*`, `@aws-sdk/*`, `software.amazon.awssdk`, както и `DefaultAzureCredential` в Azure) търсят креденшъли в идентичен ред:
     1. Променливи на средата (`AWS_ACCESS_KEY_ID` / `AZURE_CLIENT_ID`).
     2. Локална CLI сесия (`~/.aws/credentials` или `az login` при локална разработка).
     3. Облачна самоличност на сървъра/контейнера (**IAM Role** в AWS или **Managed Identity** в Azure).
3. **Използвайте Async I/O за мрежови операции:**
   * Всяка операция към S3, SQS, Key Vault или DynamoDB е мрежова I/O заявка. Използвайте `async/await` в C# и JS, `CompletableFuture` в Java и `aioboto3` / асинхронни клиенти в Python при високо натоварване.

---

## 3. Карта на Официалните SDK Пакети по Езици

| Език | 🟠 AWS SDK (Модерен) | 🔵 Microsoft Azure SDK (Модерен) |
| :--- | :--- | :--- |
| **🐍 Python** | `boto3` | `azure-identity`, `azure-storage-blob`, `azure-keyvault-secrets` |
| **🟣 C# (.NET)** | `AWSSDK.S3`, `AWSSDK.SQS`, `AWSSDK.SecretsManager` | `Azure.Identity`, `Azure.Storage.Blobs`, `Azure.Security.KeyVault.Secrets` |
| **🟡 JavaScript / TS** | `@aws-sdk/client-s3`, `@aws-sdk/client-sqs` (v3 модулен!) | `@azure/identity`, `@azure/storage-blob`, `@azure/keyvault-secrets` |
| **☕ Java** | `software.amazon.awssdk:s3` (AWS SDK for Java 2.x) | `com.azure:azure-identity`, `com.azure:azure-storage-blob` |

---

[⬅️ Предишна: Съдържание на модула](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-00. Object Storage Теория](01-00-Object-Storage-Theory.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas (Python, C#, JavaScript & Java)
