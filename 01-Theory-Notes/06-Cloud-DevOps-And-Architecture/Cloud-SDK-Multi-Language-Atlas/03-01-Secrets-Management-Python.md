[⬅️ Предишна](03-00-Secrets-Management-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-Secrets-Management-CSharp.md)

---

# 🐍 Тема 03: Secrets Management — Python SDK

Практическа имплементация за извличане на тайни и работа с JSON конфигурации чрез **Boto3 (AWS)** и **Azure SDK for Python**.

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
boto3>=1.34.0
azure-identity>=1.15.0
azure-keyvault-secrets>=4.8.0
```

---

## 2. Amazon Web Services — AWS Secrets Manager

Използва `boto3` и стандартната верига за удостоверяване (*Default Credential Provider Chain* — IAM Role, Environment Variables или AWS CLI профил).

```python
import json
import boto3
from botocore.exceptions import ClientError


class AwsSecretsService:
    def __init__(self, region_name: str = "eu-central-1"):
        # Клиентът се преизползва за всички заявки (connection pooling)
        self.client = boto3.client("secretsmanager", region_name=region_name)

    def get_secret_string(self, secret_name: str) -> str:
        """Извлича текстова стойност на тайна от AWS Secrets Manager."""
        try:
            response = self.client.get_secret_value(SecretId=secret_name)
            if "SecretString" in response:
                return response["SecretString"]
            raise ValueError(f"Тайната '{secret_name}' съдържа бинарни данни, а не текст.")
        except ClientError as exc:
            error_code = exc.response["Error"]["Code"]
            raise RuntimeError(f"Грешка при четене от AWS Secrets Manager ({error_code}): {exc}") from exc

    def get_secret_json(self, secret_name: str) -> dict:
        """Извлича и парсва JSON тайна (напр. конфигурация за база данни)."""
        raw_secret = self.get_secret_string(secret_name)
        return json.loads(raw_secret)
```

---

## 3. Microsoft Azure — Azure Key Vault

Използва `DefaultAzureCredential`, който автоматично разпознава **Managed Identity** в Azure или локалната сесия от `az login` по време на разработка.

```python
import json
from azure.core.exceptions import AzureError
from azure.identity import DefaultAzureCredential
from azure.keyvault.secrets import SecretClient


class AzureKeyVaultService:
    def __init__(self, vault_url: str):
        # vault_url е във формат: https://<име-на-трезора>.vault.azure.net/
        credential = DefaultAzureCredential()
        self.client = SecretClient(vault_url=vault_url, credential=credential)

    def get_secret_string(self, secret_name: str) -> str:
        """Извлича последната активна версия на тайна от Azure Key Vault."""
        try:
            secret = self.client.get_secret(secret_name)
            return secret.value
        except AzureError as exc:
            raise RuntimeError(f"Грешка при четене от Azure Key Vault: {exc}") from exc

    def get_secret_json(self, secret_name: str) -> dict:
        """Извлича и парсва JSON тайна от Azure Key Vault."""
        raw_secret = self.get_secret_string(secret_name)
        return json.loads(raw_secret)
```

---

## 4. Пример за употреба

```python
if __name__ == "__main__":
    # AWS пример
    aws_secrets = AwsSecretsService(region_name="eu-central-1")
    db_config = aws_secrets.get_secret_json("prod/orders-service/db")
    print(f"AWS DB Host: {db_config['host']}")

    # Azure пример
    azure_kv = AzureKeyVaultService(vault_url="https://azure.net")
    api_key = azure_kv.get_secret_string("ExternalPaymentApiKey")
    print("Azure API Key успешно зареден.")
```

---

[⬅️ Предишна](03-00-Secrets-Management-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-Secrets-Management-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
