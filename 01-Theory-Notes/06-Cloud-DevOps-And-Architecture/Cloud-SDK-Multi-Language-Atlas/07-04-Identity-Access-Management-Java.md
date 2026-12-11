[⬅️ Предишна](07-03-Identity-Access-Management-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-00-Next-Topic.md)

---

# ☕ Тема 07: Identity & Access Management — Java SDK

Продукционна имплементация за Java 17+ чрез **AWS SDK for Java v2 (`sts`)** и **Azure Identity SDK for Java**.

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- AWS SDK for Java v2 STS -->
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>sts</artifactId>
        <version>2.25.20</version>
    </dependency>

    
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-identity</artifactId>
        <version>1.12.0</version>
    </dependency>
</dependencies>
```

---

## 2. Amazon Web Services — AWS STS (`StsAssumeRoleCredentialsProvider`)

В AWS SDK v2 `StsAssumeRoleCredentialsProvider` автоматично подновява временните ключове на заден план преди да изтекат.

```java
import software.amazon.awssdk.auth.credentials.AwsCredentialsProvider;
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.sts.StsClient;
import software.amazon.awssdk.services.sts.auth.StsAssumeRoleCredentialsProvider;
import software.amazon.awssdk.services.sts.model.AssumeRoleRequest;
import software.amazon.awssdk.services.sts.model.GetCallerIdentityResponse;

public class AwsIdentityService implements AutoCloseable {

    private final StsClient stsClient;

    public AwsIdentityService(Region region) {
        this.stsClient = StsClient.builder().region(region).build();
    }

    public String getCurrentCallerArn() {
        GetCallerIdentityResponse response = stsClient.getCallerIdentity();
        return response.arn();
    }

    public AwsCredentialsProvider createAssumeRoleProvider(String roleArn, String sessionName) {
        AssumeRoleRequest roleRequest = AssumeRoleRequest.builder()
                .roleArn(roleArn)
                .roleSessionName(sessionName)
                .durationSeconds(3600)
                .build();

        return StsAssumeRoleCredentialsProvider.builder()
                .stsClient(stsClient)
                .refreshRequest(roleRequest)
                .build();
    }

    @Override
    public void close() {
        stsClient.close();
    }
}
```

---

## 3. Microsoft Azure — Entra ID (`DefaultAzureCredential`)

```java
import com.azure.core.credential.AccessToken;
import com.azure.core.credential.TokenCredential;
import com.azure.core.credential.TokenRequestContext;
import com.azure.identity.DefaultAzureCredentialBuilder;

public class AzureIdentityService {

    private final TokenCredential credential;

    public AzureIdentityService() {
        this.credential = new DefaultAzureCredentialBuilder().build();
    }

    public String getAccessToken(String scope) {
        TokenRequestContext context = new TokenRequestContext().addScopes(scope);
        AccessToken token = credential.getToken(context).block();
        if (token == null) {
            throw new IllegalStateException("Неуспешно извличане на Entra ID токен.");
        }
        return token.getToken();
    }
}
```

---

## 4. Пример за употреба

```java
import software.amazon.awssdk.auth.credentials.AwsCredentialsProvider;
import software.amazon.awssdk.regions.Region;

public class Main {
    public static void main(String[] args) {
        // AWS STS пример
        try (AwsIdentityService awsId = new AwsIdentityService(Region.EU_CENTRAL_1)) {
            System.out.println("Текущ AWS ARN: " + awsId.getCurrentCallerArn());

            AwsCredentialsProvider roleProvider = awsId.createAssumeRoleProvider(
                    "arn:aws:iam::987654321098:role/CrossAccountReadOnlyRole",
                    "JavaAuditSession"
            );
            System.out.println("AssumeRole Provider създаден успешно.");
        }

        // Azure Entra ID пример
        AzureIdentityService azureId = new AzureIdentityService();
        String token = azureId.getAccessToken("https://azure.com");
        System.out.println("Entra ID токен зареден (" + token.length() + " символа).");
    }
}
```

---

[⬅️ Предишна](07-03-Identity-Access-Management-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-00-Next-Topic.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
