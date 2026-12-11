[⬅️ Предишна](04-03-NoSQL-Databases-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-00-Next-Topic.md)

---

# ☕ Тема 04: NoSQL Databases — Java SDK

Продукционна имплементация за Java 17+ чрез **AWS SDK for Java v2 (`dynamodb`)** и **Azure Cosmos DB SDK for Java**.

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- AWS SDK for Java v2 -->
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>dynamodb</artifactId>
        <version>2.25.20</version>
    </dependency>

    <!-- Azure Cosmos DB SDK -->
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-cosmos</artifactId>
        <version>4.58.0</version>
    </dependency>
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-identity</artifactId>
        <version>1.12.0</version>
    </dependency>
</dependencies>
```

---

## 2. Amazon Web Services — Amazon DynamoDB

```java
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.dynamodb.DynamoDbClient;
import software.amazon.awssdk.services.dynamodb.model.*;

import java.util.Map;

public class DynamoDbRepository implements AutoCloseable {

    private final DynamoDbClient client;
    private final String tableName;

    public DynamoDbRepository(String tableName, Region region) {
        this.tableName = tableName;
        this.client = DynamoDbClient.builder().region(region).build();
    }

    public void putItem(String pk, String sk, String status) {
        Map<String, AttributeValue> item = Map.of(
                "PK", AttributeValue.fromS(pk),
                "SK", AttributeValue.fromS(sk),
                "status", AttributeValue.fromS(status)
        );

        client.putItem(PutItemRequest.builder()
                .tableName(tableName)
                .item(item)
                .build());
    }

    public Map<String, AttributeValue> getItem(String pk, String sk) {
        Map<String, AttributeValue> key = Map.of(
                "PK", AttributeValue.fromS(pk),
                "SK", AttributeValue.fromS(sk)
        );

        GetItemResponse response = client.getItem(GetItemRequest.builder()
                .tableName(tableName)
                .key(key)
                .build());

        return response.hasItem() ? response.item() : null;
    }

    @Override
    public void close() {
        client.close();
    }
}
```

---

## 3. Microsoft Azure — Azure Cosmos DB

```java
import com.azure.cosmos.CosmosClient;
import com.azure.cosmos.CosmosClientBuilder;
import com.azure.cosmos.CosmosContainer;
import com.azure.cosmos.models.CosmosItemResponse;
import com.azure.cosmos.models.PartitionKey;
import com.azure.identity.DefaultAzureCredentialBuilder;

import java.util.Map;

public class CosmosDbRepository implements AutoCloseable {

    private final CosmosClient client;
    private final CosmosContainer container;

    public CosmosDbRepository(String endpoint, String databaseName, String containerName) {
        this.client = new CosmosClientBuilder()
                .endpoint(endpoint)
                .credential(new DefaultAzureCredentialBuilder().build())
                .buildClient();

        this.container = client.getDatabase(databaseName).getContainer(containerName);
    }

    public void upsertItem(Map<String, Object> item) {
        container.upsertItem(item);
    }

    @SuppressWarnings("unchecked")
    public Map<String, Object> readItem(String id, String partitionKey) {
        CosmosItemResponse<Map> response = container.readItem(
                id, new PartitionKey(partitionKey), Map.class);
        return response.getItem();
    }

    @Override
    public void close() {
        client.close();
    }
}
```

---

## 4. Пример за употреба

```java
import software.amazon.awssdk.regions.Region;
import java.util.Map;

public class Main {
    public static void main(String[] args) {
        // AWS DynamoDB пример
        try (DynamoDbRepository dynamo = new DynamoDbRepository("OrdersTable", Region.EU_CENTRAL_1)) {
            dynamo.putItem("USER#101", "ORDER#5001", "PAID");
            var item = dynamo.getItem("USER#101", "ORDER#5001");
            System.out.println("DynamoDB Status: " + item.get("status").s());
        }

        // Azure Cosmos DB пример
        try (CosmosDbRepository cosmos = new CosmosDbRepository(
                "https://azure.com", "ShopDB", "Orders")) {
            cosmos.upsertItem(Map.of("id", "5001", "userId", "101", "status", "PAID"));
            var doc = cosmos.readItem("5001", "101");
            System.out.println("Cosmos DB Status: " + doc.get("status"));
        }
    }
}
```

---

[⬅️ Предишна](04-03-NoSQL-Databases-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-00-Next-Topic.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
