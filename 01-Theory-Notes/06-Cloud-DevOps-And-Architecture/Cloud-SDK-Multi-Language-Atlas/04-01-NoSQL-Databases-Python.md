[⬅️ Предишна](04-00-NoSQL-Databases-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-NoSQL-Databases-CSharp.md)

---

# 🐍 Тема 04: NoSQL Databases — Python SDK

Продукционна имплементация за CRUD операции чрез **Boto3 (DynamoDB Table Resource)** и **Azure Cosmos SDK for Python**.

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
boto3>=1.34.0
azure-identity>=1.15.0
azure-cosmos>=4.7.0
```

---

## 2. Amazon Web Services — Amazon DynamoDB

`boto3.resource("dynamodb")` автоматично преобразува Python типовете (`dict`, `str`, `int`, `Decimal`) към вътрешния формат на DynamoDB.

```python
import boto3
from botocore.exceptions import ClientError


class DynamoDbRepository:
    def __init__(self, table_name: str, region_name: str = "eu-central-1"):
        dynamodb = boto3.resource("dynamodb", region_name=region_name)
        self.table = dynamodb.Table(table_name)

    def put_item(self, item: dict) -> None:
        """Записва или обновява документ в таблицата."""
        try:
            self.table.put_item(Item=item)
        except ClientError as exc:
            raise RuntimeError(f"DynamoDB PutItem грешка: {exc}") from exc

    def get_item(self, pk: str, sk: str) -> dict | None:
        """Извлича запис по Partition Key и Sort Key."""
        try:
            response = self.table.get_item(Key={"PK": pk, "SK": sk})
            return response.get("Item")
        except ClientError as exc:
            raise RuntimeError(f"DynamoDB GetItem грешка: {exc}") from exc
```

---

## 3. Microsoft Azure — Azure Cosmos DB

Използва `DefaultAzureCredential` за удостоверяване чрез Entra ID (RBAC) без нужда от споделени ключове (*Connection Strings*).

```python
from azure.cosmos import CosmosClient, exceptions
from azure.identity import DefaultAzureCredential


class CosmosDbRepository:
    def __init__(self, endpoint: str, database_name: str, container_name: str):
        credential = DefaultAzureCredential()
        self.client = CosmosClient(url=endpoint, credential=credential)
        database = self.client.get_database_client(database_name)
        self.container = database.get_container_client(container_name)

    def upsert_item(self, item: dict) -> dict:
        """Създава или обновява JSON документ (изисква поле 'id' и Partition Key)."""
        try:
            return self.container.upsert_item(body=item)
        except exceptions.CosmosHttpResponseError as exc:
            raise RuntimeError(f"Cosmos DB Upsert грешка: {exc}") from exc

    def read_item(self, item_id: str, partition_key: str) -> dict | None:
        """Чете документ директно по id и Partition Key (Point Read - 1 RU)."""
        try:
            return self.container.read_item(item=item_id, partition_key=partition_key)
        except exceptions.CosmosResourceNotFoundError:
            return None
```

---

## 4. Пример за употреба

```python
if __name__ == "__main__":
    # AWS DynamoDB пример
    dynamo = DynamoDbRepository(table_name="OrdersTable")
    dynamo.put_item({"PK": "USER#101", "SK": "ORDER#5001", "status": "PAID", "total": 120})
    order = dynamo.get_item(pk="USER#101", sk="ORDER#5001")
    print("DynamoDB Order:", order)

    # Azure Cosmos DB пример
    cosmos = CosmosDbRepository(
        endpoint="https://azure.com",
        database_name="ShopDB",
        container_name="Orders"
    )
    cosmos.upsert_item({"id": "5001", "userId": "101", "status": "PAID", "total": 120})
    doc = cosmos.read_item(item_id="5001", partition_key="101")
    print("Cosmos DB Order:", doc)
```

---

[⬅️ Предишна](04-00-NoSQL-Databases-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-NoSQL-Databases-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
