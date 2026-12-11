[⬅️ Предишна](10-02-Relational-Databases-IAM-Auth-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-04-Relational-Databases-IAM-Auth-Java.md)

---

# 🟨 Тема 10: Relational Databases & IAM Auth — JavaScript (Node.js) SDK

Модулна ES6+ имплементация за Node.js чрез **`@aws-sdk/rds-signer`**, **`@azure/identity`** и PostgreSQL connection pool **`pg` (`node-postgres`)**.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "@aws-sdk/rds-signer": "^3.550.0",
    "@azure/identity": "^4.1.0",
    "pg": "^8.11.5"
  }
}
```

---

## 2. Amazon Web Services — RDS Signer + `pg.Pool`

В `node-postgres` свойството `password` на `Pool` приема асинхронна функция, която се извиква автоматично при създаване на всяка нова физическа връзка в пула.

```javascript
import { Signer } from "@aws-sdk/rds-signer";
import pg from "pg";

const { Pool } = pg;

export function createAwsRdsPool({ host, port = 5432, database, user, region = "eu-central-1" }) {
    const signer = new Signer({
        hostname: host,
        port,
        username: user,
        region
    });

    return new Pool({
        host,
        port,
        database,
        user,
        password: () => signer.getAuthToken(),
        ssl: { rejectUnauthorized: true },
        max: 10,
        idleTimeoutMillis: 30000
    });
}
```

---

## 3. Microsoft Azure — Azure Database for PostgreSQL (Entra ID)

```javascript
import { DefaultAzureCredential } from "@azure/identity";
import pg from "pg";

const { Pool } = pg;

export function createAzurePostgresPool({ host, port = 5432, database, entraUser }) {
    const credential = new DefaultAzureCredential();

    return new Pool({
        host,
        port,
        database,
        user: entraUser,
        password: async () => {
            const token = await credential.getToken("https://windows.net");
            return token.token;
        },
        ssl: { rejectUnauthorized: true },
        max: 10
    });
}
```

---

## 4. Пример за употреба

```javascript
async function main() {
    // AWS RDS пример
    const awsPool = createAwsRdsPool({
        host: "https://amazonaws.com",
        database: "orders_db",
        user: "iam_app_user"
    });

    const awsRes = await awsPool.query("SELECT current_user, NOW() AS server_time;");
    console.log("AWS RDS Result:", awsRes.rows[0]);
    await awsPool.end();

    // Azure PostgreSQL пример
    const azurePool = createAzurePostgresPool({
        host: "https://azure.com",
        database: "orders_db",
        entraUser: "mi-orders-service"
    });

    const azureRes = await azurePool.query("SELECT current_user, NOW() AS server_time;");
    console.log("Azure PG Result:", azureRes.rows[0]);
    await azurePool.end();
}

main().catch(console.error);
```

---

[⬅️ Предишна](10-02-Relational-Databases-IAM-Auth-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-04-Relational-Databases-IAM-Auth-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
