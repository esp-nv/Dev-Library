[⬅️ Предишна: 01-00. Object Storage Теория](01-00-Object-Storage-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-02. C# Имплементация](01-02-Object-Storage-CSharp.md)

---

# 🐍 01-01. Python Имплементация (`boto3` & `azure-storage-blob`)

## 1. Инсталация
```bash
pip install boto3 azure-storage-blob azure-identity
```

---

## 2. 🟠 Amazon S3 с `boto3`
```python
import boto3
from botocore.exceptions import ClientError

# Инициализира се веднъж (ползва автоматично IAM Role или ~/.aws/credentials)
s3_client = boto3.client("s3", region_name="eu-central-1")


def upload_file_stream(bucket: str, key: str, file_path: str, content_type: str) -> None:
    with open(file_path, "rb") as file_stream:
        s3_client.upload_fileobj(
            Fileobj=file_stream,
            Bucket=bucket,
            Key=key,
            ExtraArgs={"ContentType": content_type},
        )


def download_file_bytes(bucket: str, key: str) -> bytes:
    response = s3_client.get_object(Bucket=bucket, Key=key)
    with response["Body"] as stream:
        return stream.read()


def generate_presigned_get_url(bucket: str, key: str, expires_in_sec: int = 900) -> str:
    try:
        return s3_client.generate_presigned_url(
            ClientMethod="get_object",
            Params={"Bucket": bucket, "Key": key},
            ExpiresIn=expires_in_sec,
        )
    except ClientError as exc:
        raise RuntimeError(f"Failed to generate presigned URL: {exc}") from exc
```

---

## 3. 🔵 Azure Blob Storage с `azure-storage-blob`
```python
from datetime import datetime, timedelta, timezone
from azure.identity import DefaultAzureCredential
from azure.storage.blob import BlobServiceClient, ContentSettings, BlobSasPermissions, generate_blob_sas

account_url = "https://windows.net"
blob_service = BlobServiceClient(account_url=account_url, credential=DefaultAzureCredential())


def upload_blob(container: str, blob_name: str, data: bytes, content_type: str) -> None:
    blob_client = blob_service.get_blob_client(container=container, blob=blob_name)
    blob_client.upload_blob(
        data,
        overwrite=True,
        content_settings=ContentSettings(content_type=content_type),
    )


def download_blob(container: str, blob_name: str) -> bytes:
    blob_client = blob_service.get_blob_client(container=container, blob=blob_name)
    return blob_client.download_blob().readall()


def generate_user_delegation_sas_url(container: str, blob_name: str, minutes: int = 15) -> str:
    now = datetime.now(timezone.utc)
    expiry = now + timedelta(minutes=minutes)
    delegation_key = blob_service.get_user_delegation_key(key_start_time=now, key_expiry_time=expiry)

    sas_token = generate_blob_sas(
        account_name=blob_service.account_name,
        container_name=container,
        blob_name=blob_name,
        user_delegation_key=delegation_key,
        permission=BlobSasPermissions(read=True),
        expiry=expiry,
    )
    return f"{account_url}/{container}/{blob_name}?{sas_token}"
```

---

## 4. Python Cheat Sheet

| Операция | 🟠 `boto3` (AWS S3) | 🔵 `azure-storage-blob` |
| :--- | :--- | :--- |
| **Клиент** | `boto3.client("s3")` | `BlobServiceClient(url, DefaultAzureCredential())` |
| **Качване** | `s3.upload_fileobj(f, bucket, key)` | `blob_client.upload_blob(data, overwrite=True)` |
| **Сваляне** | `s3.get_object(Bucket=b, Key=k)["Body"].read()` | `blob_client.download_blob().readall()` |
| **Изтриване** | `s3.delete_object(Bucket=b, Key=k)` | `blob_client.delete_blob()` |
| **Списък** | `s3.list_objects_v2(Bucket=b, Prefix="docs/")` | `container_client.list_blobs(name_starts_with="docs/")` |

---

[⬅️ Предишна: 01-00. Object Storage Теория](01-00-Object-Storage-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-02. C# Имплементация](01-02-Object-Storage-CSharp.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
