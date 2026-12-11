[⬅️ Предишна](09-03-Caching-InMemory-Stores-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-00-Next-Topic.md)

---

# ☕ Тема 09: Caching & In-Memory Stores — Java SDK

Продукционна имплементация за Java 17+ чрез **Lettuce (`io.lettuce:lettuce-core`)** — неблокиращ, thread-safe клиент за Redis и Valkey (използван по подразбиране в Spring Boot).

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- Lettuce Redis Client -->
    <dependency>
        <groupId>io.lettuce</groupId>
        <artifactId>lettuce-core</artifactId>
        <version>6.3.2.RELEASE</version>
    </dependency>
</dependencies>
```

---

## 2. Продукционен Cache-Aside сервиз (`RedisCacheService.java`)

Една единствена `StatefulRedisConnection` връзка в Lettuce е напълно **thread-safe** и може да обслужва хиляди паралелни нишки.

```java
import io.lettuce.core.RedisClient;
import io.lettuce.core.RedisURI;
import io.lettuce.core.api.StatefulRedisConnection;
import io.lettuce.core.api.sync.RedisCommands;

import java.time.Duration;
import java.util.function.Supplier;

public class RedisCacheService implements AutoCloseable {

    private final RedisClient redisClient;
    private final StatefulRedisConnection<String, String> connection;
    private final RedisCommands<String, String> commands;

    public RedisCacheService(String host, int port, boolean useSsl) {
        RedisURI uri = RedisURI.builder()
                .withHost(host)
                .withPort(port)
                .withSsl(useSsl)
                .withTimeout(Duration.ofSeconds(3))
                .build();

        this.redisClient = RedisClient.create(uri);
        this.connection = redisClient.connect();
        this.commands = connection.sync();
    }

    public String getOrSet(String key, Supplier<String> loader, long ttlSeconds) {
        String cached = commands.get(key);
        if (cached != null) {
            return cached;
        }

        String freshValue = loader.get();
        if (freshValue != null) {
            commands.setex(key, ttlSeconds, freshValue);
        }
        return freshValue;
    }

    public void invalidate(String key) {
        commands.del(key);
    }

    @Override
    public void close() {
        connection.close();
        redisClient.shutdown();
    }
}
```

---

## 3. Пример за употреба

```java
public class Main {
    public static void main(String[] args) {
        // Свързване към AWS ElastiCache (6379) или Azure Cache for Redis (6380) с TLS
        try (RedisCacheService cache = new RedisCacheService(
                "https://amazonaws.com", 6379, true)) {

            String profileJson = cache.getOrSet(
                    "users:v1:1042",
                    () -> "{\"id\":1042,\"name\":\"Ivan Petrov\",\"tier\":\"PRO\"}",
                    600
            );

            System.out.println("Зареден профил: " + profileJson);
        }
    }
}
```

---

[⬅️ Предишна](09-03-Caching-InMemory-Stores-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-00-Next-Topic.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
