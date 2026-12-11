[⬅️ Предишна](03-02-Secrets-Management-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-Secrets-Management-Java.md)

---

# 🟨 Тема 03: Secrets Management — JavaScript (Node.js) SDK

Модулна ES6+ имплементация за Node.js чрез **AWS SDK for JavaScript v3** и **Azure SDK for JS**.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "@aws-sdk/client-secrets-manager": "^3.550.0",
    "@azure/identity": "^4.1.0",
    "@azure/keyvault-secrets": "^4.8.0"
  }
}
```

---

## 2. Amazon Web Services — AWS Secrets Manager

AWS SDK v3 използва модулна архитектура базирана на команди (`Send(Command)`), което намалява размера на пакета (*tree-shaking*).

```javascript
import { SecretsManagerClient, GetSecretValueCommand } from "@aws-sdk/client-secrets-manager";

export class AwsSecretsService {
    constructor(region = "eu-central-1") {
        this.client = new SecretsManagerClient({ region });
    }

    async getSecretString(secretName) {
        const command = new GetSecretValueCommand({
            SecretId: secretName,
            VersionStage: "AWSCURRENT"
        });

        const response = await this.client.send(command);
        if (!response.SecretString) {
            throw new Error(`Тайната '${secretName}' не съдържа SecretString.`);
        }
        return response.SecretString;
    }

    async getSecretJson(secretName) {
        const raw = await this.getSecretString(secretName);
        return JSON.parse(raw);
    }
}
```

---

## 3. Microsoft Azure — Azure Key Vault

```javascript
import { DefaultAzureCredential } from "@azure/identity";
import { SecretClient } from "@azure/keyvault-secrets";

export class AzureKeyVaultService {
    constructor(vaultUrl) {
        const credential = new DefaultAzureCredential();
        this.client = new SecretClient(vaultUrl, credential);
    }

    async getSecretString(secretName) {
        const secret = await this.client.getSecret(secretName);
        return secret.value;
    }

    async getSecretJson(secretName) {
        const raw = await this.getSecretString(secretName);
        return JSON.parse(raw);
    }
}
```

---

## 4. Пример за употреба

```javascript
async function main() {
    // AWS пример
    const awsSecrets = new AwsSecretsService("eu-central-1");
    const dbConfig = await awsSecrets.getSecretJson("prod/orders/db");
    console.log(`AWS DB Host: ${dbConfig.host}`);

    // Azure пример
    const azureKv = new AzureKeyVaultService("https://azure.net");
    const apiKey = await azureKv.getSecretString("ExternalPaymentApiKey");
    console.log("Azure API Key успешно зареден.");
}

main().catch(console.error);
```

---

[⬅️ Предишна](03-02-Secrets-Management-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-04-Secrets-Management-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
