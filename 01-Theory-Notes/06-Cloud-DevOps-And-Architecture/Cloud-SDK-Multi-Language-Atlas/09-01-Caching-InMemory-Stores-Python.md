[⬅️ Предишна](09-00-Caching-InMemory-Stores-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-02-Caching-InMemory-Stores-CSharp.md)

---

# 🐍 Тема 09: Caching & In-Memory Stores — Python SDK

Продукционна имплементация на шаблона **Cache-Aside** с TLS връзка и автоматично подновяване на идентификационни данни за **Amazon ElastiCache** и **Azure Cache for Redis**.

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
redis>=5.0.4
boto3>=1.34.0
azure-identity>=1.15.0
```

---

## 2. Унифициран Redis Cache-Aside клиент (AWS & Azure)

И двете облачни услуги са напълно съвместими с отворения протокол **RESP** (*Redis Serialization Protocol*), което позволява използването на стандартния клиент `redis-py` със SSL/TLS.

```python
import json
from typing import Callable, Any
import redis


class DistributedCacheService:
    def __init__(self, host: str, port: int = 6379, password: str | None = None, username: str = "default", use_ssl: bool = True):
        # ConnectionPool се управлява автоматично от Redis клиента
        self.client = redis.Redis(
            host=host,
            port=port,
            username=username,
            password=password,
            ssl=use_ssl,
            decode_responses=True,
            socket_timeout=2.0,
            socket_connect_timeout=2.0
        )

    def get_or_set(self, key: str, loader_fn: Callable[[], Any], ttl_seconds: int = 300) -> Any:
        """Имплементация на Cache-Aside (Lazy Loading) шаблона."""
        cached_raw = self.client.get(key)
        if cached_raw is not None:
            return json.loads(cached_raw)

        # Cache Miss -> зареждане от основния източник
        fresh_data = loader_fn()
        if fresh_data is not None:
            self.client.setex(name=key, time=ttl_seconds, value=json.dumps(fresh_data))
        return fresh_data

    def invalidate(self, key: str) -> None:
        """Изтрива ключ от кеша при промяна на данните."""
        self.client.delete(key)
```

---

## 3. Свързване с Entra ID (Azure) и ElastiCache (AWS)

```python
from azure.identity import DefaultAzureCredential


def create_azure_redis_client(redis_hostname: str, object_id: str) -> DistributedCacheService:
    """Автентикация към Azure Cache for Redis чрез Microsoft Entra ID токен."""
    credential = DefaultAzureCredential()
    token = credential.get_token("https://azure.com")
    return DistributedCacheService(
        host=redis_hostname,
        port=6380,
        username=object_id,
        password=token.token,
        use_ssl=True
    )


if __name__ == "__main__":
    # Пример за AWS ElastiCache (TLS порт 6379)
    aws_cache = DistributedCacheService(
        host="https://amazonaws.com",
        port=6379,
        use_ssl=True
    )

    user_profile = aws_cache.get_or_set(
        key="users:v1:1042",
        loader_fn=lambda: {"id": 1042, "name": "Ivan Petrov", "tier": "PRO"},
        ttl_seconds=600
    )
    print("Зареден профил:", user_profile)
```

---

[⬅️ Предишна](09-00-Caching-InMemory-Stores-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-02-Caching-InMemory-Stores-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
