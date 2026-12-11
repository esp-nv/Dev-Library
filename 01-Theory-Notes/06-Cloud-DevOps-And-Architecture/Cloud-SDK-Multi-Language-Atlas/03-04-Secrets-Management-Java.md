[⬅️ Предишна](03-03-Secrets-Management-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-00-Next-Topic.md)

---

# ☕ Тема 03: Secrets Management — Java SDK

Продукционна имплементация за Java 17+ чрез **AWS SDK for Java v2** и **Azure SDK for Java**.

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- AWS SDK for Java v2 -->
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>secretsmanager</artifactId>
        <version>2.25.20</version>
    </dependency>

    <!-- Azure SDK for Java -->
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-identity</artifactId>
        <version>1.12.0</version>
    </dependency>
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-security-keyvault-secrets</artifactId>
        <version>4.8.0</version>
    </dependency>
</dependencies>
```

---

## 2. Amazon Web Services — AWS Secrets Manager

`SecretsManagerClient` е thread-safe и имплементира `AutoCloseable`. Препоръчва се създаването му веднъж като споделен инстанс (*Singleton Bean* в Spring Boot).

```java
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.secretsmanager.SecretsManagerClient;
import software.amazon.awssdk.services.secretsmanager.model.GetSecretValueRequest;
import software.amazon.awssdk.services.secretsmanager.model.GetSecretValueResponse;

public class AwsSecretsService implements AutoCloseable {

    private final SecretsManagerClient client;

    public AwsSecretsService(Region region) {
        this.client = SecretsManagerClient.builder()
                .region(region)
                .build();
    }

    public String getSecretString(String secretName) {
        GetSecretValueRequest request = GetSecretValueRequest.builder()
                .secretId(secretName)
                .versionStage("AWSCURRENT")
                .build();

        GetSecretValueResponse response = client.getSecretValue(request);
        return response.secretString();
    }

    @Override
    public void close() {
        client.close();
    }
}
```

---

## 3. Microsoft Azure — Azure Key Vault

```java
import com.azure.identity.DefaultAzureCredentialBuilder;
import com.azure.security.keyvault.secrets.SecretClient;
import com.azure.security.keyvault.secrets.SecretClientBuilder;
import com.azure.security.keyvault.secrets.models.KeyVaultSecret;

public class AzureKeyVaultService {

    private final SecretClient client;

    public AzureKeyVaultService(String vaultUrl) {
        this.client = new SecretClientBuilder()
                .vaultUrl(vaultUrl)
                .credential(new DefaultAzureCredentialBuilder().build())
                .buildClient();
    }

    public String getSecretString(String secretName) {
        KeyVaultSecret secret = client.getSecret(secretName);
        return secret.getValue();
    }
}
```

---

## 4. Пример за употреба

```java
import software.amazon.awssdk.regions.Region;

public class Main {
    public static void main(String[] args) {
        // AWS пример
        try (AwsSecretsService awsSecrets = new AwsSecretsService(Region.EU_CENTRAL_1)) {
            String dbSecretJson = awsSecrets.getSecretString("prod/orders/db");
            System.out.println("AWS Secret успешно зареден.");
        }

        // Azure пример
        AzureKeyVaultService azureKv = new AzureKeyVaultService("https://azure.net");
        String apiKey = azureKv.getSecretString("ExternalPaymentApiKey");
        System.out.println("Azure API Key успешно зареден.");
    }
}
```

---

[⬅️ Предишна](03-03-Secrets-Management-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-00-Next-Topic.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
