[⬅️ Предишна](07-00-Identity-Access-Management-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-02-Identity-Access-Management-CSharp.md)

---

# 🐍 Тема 07: Identity & Access Management — Python SDK

Практическа имплементация за проверка на активната идентичност, временно поемане на роля чрез **AWS STS (Boto3)** и извличане на OAuth 2.0 токени чрез **Azure Identity SDK**.

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
boto3>=1.34.0
azure-identity>=1.15.0
```

---

## 2. Amazon Web Services — AWS STS (`AssumeRole` & `GetCallerIdentity`)

```python
import boto3
from botocore.exceptions import ClientError


class AwsIdentityService:
    def __init__(self, region_name: str = "eu-central-1"):
        self.sts = boto3.client("sts", region_name=region_name)

    def get_current_identity(self) -> dict:
        """Връща информация за текущата IAM идентичност (Account, Arn, UserId)."""
        response = self.sts.get_caller_identity()
        return {
            "account": response["Account"],
            "arn": response["Arn"],
            "user_id": response["UserId"]
        }

    def assume_role_session(self, role_arn: str, session_name: str, duration_seconds: int = 3600) -> boto3.Session:
        """Поема IAM роля и връща нова Boto3 сесия с временни идентификационни данни."""
        try:
            response = self.sts.assume_role(
                RoleArn=role_arn,
                RoleSessionName=session_name,
                DurationSeconds=duration_seconds
            )
            creds = response["Credentials"]
            return boto3.Session(
                aws_access_key_id=creds["AccessKeyId"],
                aws_secret_access_key=creds["SecretAccessKey"],
                aws_session_token=creds["SessionToken"]
            )
        except ClientError as exc:
            raise RuntimeError(f"STS AssumeRole грешка: {exc}") from exc
```

---

## 3. Microsoft Azure — Entra ID (`DefaultAzureCredential`)

Използва `DefaultAzureCredential` за автоматично удостоверяване и извличане на *Access Token* за конкретен обхват (*Scope* — напр. Azure Resource Manager или Microsoft Graph).

```python
from azure.core.exceptions import ClientAuthenticationError
from azure.identity import DefaultAzureCredential


class AzureIdentityService:
    def __init__(self):
        self.credential = DefaultAzureCredential()

    def get_access_token(self, scope: str = "https://azure.com") -> str:
        """Извлича валиден OAuth 2.0 Bearer токен от Microsoft Entra ID."""
        try:
            token = self.credential.get_token(scope)
            return token.token
        except ClientAuthenticationError as exc:
            raise RuntimeError(f"Entra ID грешка при автентикация: {exc}") from exc
```

---

## 4. Пример за употреба

```python
if __name__ == "__main__":
    # AWS STS пример
    aws_id = AwsIdentityService()
    print("Текуща AWS идентичност:", aws_id.get_current_identity())

    # Поемане на роля в друг акаунт и достъп до S3 с временните ключове
    assumed_session = aws_id.assume_role_session(
        role_arn="arn:aws:iam::987654321098:role/CrossAccountReadOnlyRole",
        session_name="AuditSession01"
    )
    s3 = assumed_session.client("s3")
    print("Успешно създаден S3 клиент с временна сесия.")

    # Azure Entra ID пример
    azure_id = AzureIdentityService()
    arm_token = azure_id.get_access_token("https://azure.com")
    print(f"Entra ID токен извлечен (дължина: {len(arm_token)} символа).")
```

---

[⬅️ Предишна](07-00-Identity-Access-Management-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-02-Identity-Access-Management-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
