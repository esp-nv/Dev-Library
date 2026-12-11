[⬅️ Предишна](04-02-NoSQL-Databases-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-NoSQL-Databases-Java.md)

---

# 🟨 Тема 04: NoSQL Databases — JavaScript (Node.js) SDK

Продукционна ES6+ имплементация чрез **AWS SDK v3 (`@aws-sdk/lib-dynamodb`)** и **`@azure/cosmos`**.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "@aws-sdk/client-dynamodb": "^3.550.0",
    "@aws-sdk/lib-dynamodb": "^3.550.0",
    "@azure/cosmos": "^4.0.0",
    "@azure/identity": "^4.1.0"
  }
}
```

---

## 2. Amazon Web Services — Amazon DynamoDB

`DynamoDBDocumentClient` е обвивка (*wrapper*), която позволява работа с чисти JavaScript обекти вместо с типизирани DynamoDB атрибути (`{ S: "..." }`).

```javascript
import { DynamoDBClient } from "@aws-sdk/client-dynamodb";
import { DynamoDBDocumentClient, PutCommand, GetCommand } from "@aws-sdk/lib-dynamodb";

export class DynamoDbRepository {
    constructor(tableName, region = "eu-central-1") {
        const baseClient = new DynamoDBClient({ region });
        this.docClient = DynamoDBDocumentClient.from(baseClient);
        this.tableName = tableName;
    }

    async putItem(item) {
        await this.docClient.send(new PutCommand({
            TableName: this.tableName,
            Item: item
        }));
    }

    async getItem(pk, sk) {
        const response = await this.docClient.send(new GetCommand({
            TableName: this.tableName,
            Key: { PK: pk, SK: sk }
        }));
        return response.Item ?? null;
    }
}
```

---

## 3. Microsoft Azure — Azure Cosmos DB

```javascript
import { CosmosClient } from "@azure/cosmos";
import { DefaultAzureCredential } from "@azure/identity";

export class CosmosDbRepository {
    constructor(endpoint, databaseName, containerName) {
        const client = new CosmosClient({
            endpoint,
            aadCredentials: new DefaultAzureCredential()
        });
        this.container = client.database(databaseName).container(containerName);
    }

    async upsertItem(item) {
        const { resource } = await this.container.items.upsert(item);
        return resource;
    }

    async readItem(id, partitionKey) {
        try {
            const { resource } = await this.container.item(id, partitionKey).read();
            return resource ?? null;
        } catch (err) {
            if (err.code === 404) return null;
            throw err;
        }
    }
}
```

---

## 4. Пример за употреба

```javascript
async function main() {
    // AWS DynamoDB пример
    const dynamo = new DynamoDbRepository("OrdersTable", "eu-central-1");
    await dynamo.putItem({ PK: "USER#101", SK: "ORDER#5001", status: "PAID", total: 120 });
    const dynamoOrder = await dynamo.getItem("USER#101", "ORDER#5001");
    console.log("DynamoDB Order:", dynamoOrder);

    // Azure Cosmos DB пример
    const cosmos = new CosmosDbRepository(
        "https://azure.com",
        "ShopDB",
        "Orders"
    );
    await cosmos.upsertItem({ id: "5001", userId: "101", status: "PAID", total: 120 });
    const cosmosOrder = await cosmos.readItem("5001", "101");
    console.log("Cosmos DB Order:", cosmosOrder);
}

main().catch(console.error);
```

---

[⬅️ Предишна](04-02-NoSQL-Databases-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-NoSQL-Databases-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
