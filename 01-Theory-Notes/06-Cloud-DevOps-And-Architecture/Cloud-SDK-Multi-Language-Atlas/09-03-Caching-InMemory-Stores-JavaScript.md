[⬅️ Предишна](09-02-Caching-InMemory-Stores-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-04-Caching-InMemory-Stores-Java.md)

---

# 🟨 Тема 09: Caching & In-Memory Stores — JavaScript (Node.js) SDK

Модулна ES6+ имплементация за Node.js чрез официалния клиент **`redis` (`node-redis` v4+)** с поддръжка на TLS и Cluster режим.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "redis": "^4.6.13",
    "@azure/identity": "^4.1.0"
  }
}
```

---

## 2. Продукционен Cache-Aside Wrapper (`cacheService.js`)

```javascript
import { createClient } from "redis";

export class RedisCacheService {
    constructor(url) {
        // Формат на URL: rediss://[:password@]host:port (rediss:// активира TLS)
        this.client = createClient({
            url,
            socket: {
                reconnectStrategy: (retries) => Math.min(retries * 100, 3000)
            }
        });

        this.client.on("error", (err) => console.error("Redis Client Error:", err));
    }

    async connect() {
        if (!this.client.isOpen) {
            await this.client.connect();
        }
    }

    async getOrSet(key, loaderFn, ttlSeconds = 300) {
        const cached = await this.client.get(key);
        if (cached !== null) {
            return JSON.parse(cached);
        }

        const freshData = await loaderFn();
        if (freshData !== undefined && freshData !== null) {
            await this.client.set(key, JSON.stringify(freshData), {
                EX: ttlSeconds
            });
        }
        return freshData;
    }

    async invalidate(key) {
        await this.client.del(key);
    }

    async disconnect() {
        await this.client.quit();
    }
}
```

---

## 3. Пример за употреба

```javascript
async function main() {
    // AWS ElastiCache (6379) или Azure Cache for Redis (6380) с TLS (rediss://)
    const cache = new RedisCacheService("rediss://https://amazonaws.com");
    await cache.connect();

    const profile = await cache.getOrSet(
        "users:v1:1042",
        async () => ({ id: 1042, name: "Ivan Petrov", tier: "PRO" }),
        600
    );

    console.log("Зареден профил:", profile);
    await cache.disconnect();
}

main().catch(console.error);
```

---

[⬅️ Предишна](09-02-Caching-InMemory-Stores-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-04-Caching-InMemory-Stores-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
