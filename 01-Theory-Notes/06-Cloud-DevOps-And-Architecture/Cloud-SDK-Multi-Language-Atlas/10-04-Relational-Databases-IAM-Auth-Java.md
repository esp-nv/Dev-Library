[⬅️ Предишна](10-03-Relational-Databases-IAM-Auth-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ Тема 10: Relational Databases & IAM Auth — Java SDK

Продукционна имплементация за Java 17+ чрез **AWS SDK for Java v2 (`RdsUtilities`)**, **Azure Identity (`azure-identity-extensions` за JDBC)** и **PostgreSQL JDBC Driver**.

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- AWS SDK for Java v2 RDS -->
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>rds</artifactId>
        <version>2.25.20</version>
    </dependency>

    <!-- PostgreSQL JDBC Driver -->
    <dependency>
        <groupId>org.postgresql</groupId>
        <artifactId>postgresql</artifactId>
        <version>42.7.3</version>
    </dependency>

    
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-identity</artifactId>
        <version>1.12.0</version>
    </dependency>
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-identity-extensions</artifactId>
        <version>1.1.15</version>
    </dependency>
</dependencies>
```

---

## 2. Amazon Web Services — RDS IAM Authentication (JDBC)

`RdsUtilities.generateAuthenticationToken` създава подписания токен, който се подава като свойство `password` към JDBC драйвера.

```java
import software.amazon.awssdk.auth.credentials.DefaultCredentialsProvider;
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.rds.RdsUtilities;
import software.amazon.awssdk.services.rds.model.GenerateAuthenticationTokenRequest;

import java.sql.Connection;
import java.sql.DriverManager;
import java.sql.SQLException;
import java.util.Properties;

public class AwsRdsJdbcConnector {

    private final RdsUtilities rdsUtilities;
    private final String host;
    private final int port;
    private final String database;
    private final String dbUser;

    public AwsRdsJdbcConnector(String host, int port, String database, String dbUser, Region region) {
        this.host = host;
        this.port = port;
        this.database = database;
        this.dbUser = dbUser;
        this.rdsUtilities = RdsUtilities.builder()
                .region(region)
                .credentialsProvider(DefaultCredentialsProvider.create())
                .build();
    }

    public Connection getConnection() throws SQLException {
        String authToken = rdsUtilities.generateAuthenticationToken(
                GenerateAuthenticationTokenRequest.builder()
                        .hostname(host)
                        .port(port)
                        .username(dbUser)
                        .build()
        );

        String jdbcUrl = String.format("jdbc:postgresql://%s:%d/%s", host, port, database);
        Properties props = new Properties();
        props.setProperty("user", dbUser);
        props.setProperty("password", authToken);
        props.setProperty("sslmode", "require");

        return DriverManager.getConnection(jdbcUrl, props);
    }
}
```

---

## 3. Microsoft Azure — Azure Database for PostgreSQL (Passwordless JDBC)

Чрез библиотеката `azure-identity-extensions` JDBC URL адресът приема `authenticationPluginClassName` и автоматично управлява и обновява Entra ID токените.

```java
import java.sql.Connection;
import java.sql.DriverManager;
import java.sql.SQLException;
import java.util.Properties;

public class AzurePostgresJdbcConnector {

    public static Connection getConnection(String host, String database, String entraUser) throws SQLException {
        String jdbcUrl = String.format("jdbc:postgresql://%s:5432/%s", host, database);

        Properties props = new Properties();
        props.setProperty("user", entraUser);
        props.setProperty("sslmode", "require");
        props.setProperty(
                "authenticationPluginClassName",
                "com.azure.identity.extensions.jdbc.postgresql.AzurePostgresqlAuthenticationPlugin"
        );

        return DriverManager.getConnection(jdbcUrl, props);
    }
}
```

---

## 4. Пример за употреба

```java
import software.amazon.awssdk.regions.Region;
import java.sql.Connection;
import java.sql.ResultSet;
import java.sql.Statement;

public class Main {
    public static void main(String[] args) throws Exception {
        // AWS RDS пример
        AwsRdsJdbcConnector awsDb = new AwsRdsJdbcConnector(
                "https://amazonaws.com",
                5432, "orders_db", "iam_app_user", Region.EU_CENTRAL_1
        );
        try (Connection conn = awsDb.getConnection();
             Statement stmt = conn.createStatement();
             ResultSet rs = stmt.executeQuery("SELECT current_user, now();")) {
            if (rs.next()) {
                System.out.println("AWS RDS User: " + rs.getString(1));
            }
        }

        // Azure PostgreSQL пример
        try (Connection conn = AzurePostgresJdbcConnector.getConnection(
                "https://azure.com", "orders_db", "mi-orders-service");
             Statement stmt = conn.createStatement();
             ResultSet rs = stmt.executeQuery("SELECT current_user, now();")) {
            if (rs.next()) {
                System.out.println("Azure PG User: " + rs.getString(1));
            }
        }
    }
}
```

---

[⬅️ Предишна](10-03-Relational-Databases-IAM-Auth-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
