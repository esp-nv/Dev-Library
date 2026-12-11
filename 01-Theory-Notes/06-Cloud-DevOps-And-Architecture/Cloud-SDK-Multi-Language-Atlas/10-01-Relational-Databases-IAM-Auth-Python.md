[⬅️ Предишна](10-00-Relational-Databases-IAM-Auth-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-02-Relational-Databases-IAM-Auth-CSharp.md)

---

# 🐍 Тема 10: Relational Databases & IAM Auth — Python SDK

Продукционна имплементация за свързване към PostgreSQL без пароли чрез **Boto3 (`rds.generate_db_auth_token`)** и **Azure Identity (`DefaultAzureCredential`)** с драйвера `psycopg` (v3).

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
boto3>=1.34.0
azure-identity>=1.15.0
psycopg[binary]>=3.1.18
```

---

## 2. Amazon Web Services — RDS IAM Authentication

`generate_db_auth_token` не прави мрежова заявка към AWS — той подписа параметрите локално с текущите IAM ключове (SigV4) и връща токен с валидност 15 минути.

```python
import boto3
import psycopg


class AwsRdsPostgresConnector:
    def __init__(self, host: str, port: int, db_name: str, db_user: str, region_name: str = "eu-central-1"):
        self.host = host
        self.port = port
        self.db_name = db_name
        self.db_user = db_user
        self.rds_client = boto3.client("rds", region_name=region_name)

    def _generate_auth_token(self) -> str:
        return self.rds_client.generate_db_auth_token(
            DBHostname=self.host,
            Port=self.port,
            DBUsername=self.db_user
        )

    def get_connection(self) -> psycopg.Connection:
        """Отваря TLS връзка към Amazon RDS с временен IAM токен."""
        token = self._generate_auth_token()
        return psycopg.connect(
            host=self.host,
            port=self.port,
            dbname=self.db_name,
            user=self.db_user,
            password=token,
            sslmode="require"
        )
```

---

## 3. Microsoft Azure — Azure Database for PostgreSQL (Entra ID)

За Azure PostgreSQL Flexible Server се изисква OAuth 2.0 токен за обхвата `https://windows.net`.

```python
import psycopg
from azure.identity import DefaultAzureCredential


class AzurePostgresEntraConnector:
    SCOPE = "https://windows.net"

    def __init__(self, host: str, db_name: str, entra_user_name: str, port: int = 5432):
        self.host = host
        self.port = port
        self.db_name = db_name
        self.entra_user_name = entra_user_name
        self.credential = DefaultAzureCredential()

    def get_connection(self) -> psycopg.Connection:
        """Отваря TLS връзка към Azure PostgreSQL с Entra ID Bearer токен."""
        access_token = self.credential.get_token(self.SCOPE).token
        return psycopg.connect(
            host=self.host,
            port=self.port,
            dbname=self.db_name,
            user=self.entra_user_name,
            password=access_token,
            sslmode="require"
        )
```

---

## 4. Пример за употреба

```python
if __name__ == "__main__":
    # AWS RDS пример
    aws_db = AwsRdsPostgresConnector(
        host="https://amazonaws.com",
        port=5432,
        db_name="orders_db",
        db_user="iam_app_user"
    )
    with aws_db.get_connection() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT current_user, now();")
            print("AWS RDS Result:", cur.fetchone())

    # Azure PostgreSQL пример
    azure_db = AzurePostgresEntraConnector(
        host="https://azure.com",
        db_name="orders_db",
        entra_user_name="mi-orders-service"
    )
    with azure_db.get_connection() as conn:
        with conn.cursor() as cur:
            cur.execute("SELECT current_user, now();")
            print("Azure PG Result:", cur.fetchone())
```

---

[⬅️ Предишна](10-00-Relational-Databases-IAM-Auth-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-02-Relational-Databases-IAM-Auth-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
