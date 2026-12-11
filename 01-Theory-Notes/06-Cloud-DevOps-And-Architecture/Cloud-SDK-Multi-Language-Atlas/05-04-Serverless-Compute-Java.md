[⬅️ Предишна](05-03-Serverless-Compute-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-00-Next-Topic.md)

---

# ☕ Тема 05: Serverless Compute — Java SDK

Продукционна имплементация за Java 17+ чрез **AWS Lambda Java Core / AWS SDK v2** и **Azure Functions Java Library**.

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- AWS Lambda Core & SDK -->
    <dependency>
        <groupId>com.amazonaws</groupId>
        <artifactId>aws-lambda-java-core</artifactId>
        <version>1.2.3</version>
    </dependency>
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>lambda</artifactId>
        <version>2.25.20</version>
    </dependency>

    <!-- Azure Functions Java Annotations -->
    <dependency>
        <groupId>com.microsoft.azure.functions</groupId>
        <artifactId>azure-functions-java-library</artifactId>
        <version>3.1.0</version>
    </dependency>
</dependencies>
```

---

## 2. Amazon Web Services — AWS Lambda

### А) AWS Lambda `RequestHandler`
```java
import com.amazonaws.services.lambda.runtime.Context;
import com.amazonaws.services.lambda.runtime.RequestHandler;

import java.util.Map;

public class OrderLambdaHandler implements RequestHandler<Map<String, Object>, Map<String, Object>> {

    @Override
    public Map<String, Object> handleRequest(Map<String, Object> event, Context context) {
        context.getLogger().log("AWS Request ID: " + context.getAwsRequestId());

        String orderId = String.valueOf(event.getOrDefault("orderId", "UNKNOWN"));
        return Map.of(
                "status", "PROCESSED",
                "orderId", orderId
        );
    }
}
```

### Б) Програмно извикване чрез AWS SDK v2
```java
import software.amazon.awssdk.core.SdkBytes;
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.lambda.LambdaClient;
import software.amazon.awssdk.services.lambda.model.InvocationType;
import software.amazon.awssdk.services.lambda.model.InvokeRequest;
import software.amazon.awssdk.services.lambda.model.InvokeResponse;

public class LambdaInvokerService implements AutoCloseable {

    private final LambdaClient client;

    public LambdaInvokerService(Region region) {
        this.client = LambdaClient.builder().region(region).build();
    }

    public String invokeSync(String functionName, String jsonPayload) {
        InvokeRequest request = InvokeRequest.builder()
                .functionName(functionName)
                .invocationType(InvocationType.REQUEST_RESPONSE)
                .payload(SdkBytes.fromUtf8String(jsonPayload))
                .build();

        InvokeResponse response = client.invoke(request);
        return response.payload().asUtf8String();
    }

    @Override
    public void close() {
        client.close();
    }
}
```

---

## 3. Microsoft Azure — Azure Functions (Java)

```java
import com.microsoft.azure.functions.*;
import com.microsoft.azure.functions.annotation.*;

import java.util.Optional;

public class OrderAzureFunction {

    @FunctionName("processOrder")
    public HttpResponseMessage run(
            @HttpTrigger(
                    name = "req",
                    methods = {HttpMethod.POST},
                    authLevel = AuthorizationLevel.FUNCTION,
                    route = "orders")
            HttpRequestMessage<Optional<String>> request,
            final ExecutionContext context) {

        context.getLogger().info("Azure Function (Java) обработва HTTP заявка.");

        String body = request.getBody().orElse("");
        if (body.isEmpty()) {
            return request.createResponseBuilder(HttpStatus.BAD_REQUEST)
                    .body("{\"error\": \"Празно тяло на заявката\"}")
                    .build();
        }

        return request.createResponseBuilder(HttpStatus.OK)
                .header("Content-Type", "application/json")
                .body("{\"status\": \"PROCESSED\"}")
                .build();
    }
}
```

---

[⬅️ Предишна](05-03-Serverless-Compute-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-00-Next-Topic.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
