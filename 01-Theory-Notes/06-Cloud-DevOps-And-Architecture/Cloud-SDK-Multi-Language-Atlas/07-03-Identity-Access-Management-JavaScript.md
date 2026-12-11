[⬅️ Предишна](07-02-Identity-Access-Management-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-04-Identity-Access-Management-Java.md)

---

# 🟨 Тема 07: Identity & Access Management — JavaScript (Node.js) SDK

Модулна ES6+ имплементация за Node.js чрез **AWS SDK v3 (`@aws-sdk/client-sts`, `@aws-sdk/credential-providers`)** и **`@azure/identity`**.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "@aws-sdk/client-sts": "^3.550.0",
    "@aws-sdk/credential-providers": "^3.550.0",
    "@azure/identity": "^4.1.0"
  }
}
```

---

## 2. Amazon Web Services — AWS STS

В AWS SDK v3 пакетът `@aws-sdk/credential-providers` предоставя `fromTemporaryCredentials`, който автоматично подновява (*auto-refresh*) сесията преди изтичането ѝ.

```javascript
import { STSClient, GetCallerIdentityCommand, AssumeRoleCommand } from "@aws-sdk/client-sts";
import { fromTemporaryCredentials } from "@aws-sdk/credential-providers";

export class AwsIdentityService {
    constructor(region = "eu-central-1") {
        this.sts = new STSClient({ region });
    }

    async getCurrentIdentity() {
        const response = await this.sts.send(new GetCallerIdentityCommand({}));
        return {
            account: response.Account,
            arn: response.Arn,
            userId: response.UserId
        };
    }

    async assumeRoleManual(roleArn, sessionName, durationSeconds = 3600) {
        const command = new AssumeRoleCommand({
            RoleArn: roleArn,
            RoleSessionName: sessionName,
            DurationSeconds: durationSeconds
        });
        const { Credentials } = await this.sts.send(command);
        return {
            accessKeyId: Credentials.AccessKeyId,
            secretAccessKey: Credentials.SecretAccessKey,
            sessionToken: Credentials.SessionToken
        };
    }

    createAutoRefreshingProvider(roleArn, sessionName) {
        return fromTemporaryCredentials({
            params: { RoleArn: roleArn, RoleSessionName: sessionName }
        });
    }
}
```

---

## 3. Microsoft Azure — Entra ID (`DefaultAzureCredential`)

```javascript
import { DefaultAzureCredential } from "@azure/identity";

export class AzureIdentityService {
    constructor() {
        this.credential = new DefaultAzureCredential();
    }

    async getAccessToken(scope = "https://azure.com") {
        const tokenResponse = await this.credential.getToken(scope);
        return tokenResponse.token;
    }
}
```

---

## 4. Пример за употреба

```javascript
async function main() {
    // AWS STS пример
    const awsId = new AwsIdentityService("eu-central-1");
    const identity = await awsId.getCurrentIdentity();
    console.log("Текуща AWS идентичност:", identity.arn);

    const tempCreds = await awsId.assumeRoleManual(
        "arn:aws:iam::987654321098:role/CrossAccountReadOnlyRole",
        "NodeAuditSession"
    );
    console.log("Временен AccessKeyId:", tempCreds.accessKeyId);

    // Azure Entra ID пример
    const azureId = new AzureIdentityService();
    const token = await azureId.getAccessToken();
    console.log(`Entra ID токен зареден (${token.length} символа).`);
}

main().catch(console.error);
```

---

[⬅️ Предишна](07-02-Identity-Access-Management-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-04-Identity-Access-Management-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
