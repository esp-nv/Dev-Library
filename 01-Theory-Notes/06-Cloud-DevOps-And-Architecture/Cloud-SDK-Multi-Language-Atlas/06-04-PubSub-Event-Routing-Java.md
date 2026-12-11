[⬅️ Предишна](06-03-PubSub-Event-Routing-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-00-Next-Topic.md)

---

# ☕ Тема 06: Pub/Sub & Event Routing — Java SDK

Продукционна имплементация за Java 17+ чрез **AWS SDK for Java v2 (`sns`, `eventbridge`)** и **Azure Event Grid SDK for Java**.

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- AWS SDK for Java v2 -->
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>sns</artifactId>
        <version>2.25.20</version>
    </dependency>
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>eventbridge</artifactId>
        <version>2.25.20</version>
    </dependency>

    <!-- Azure Event Grid SDK -->
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-messaging-eventgrid</artifactId>
        <version>4.23.0</version>
    </dependency>
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-identity</artifactId>
        <version>1.12.0</version>
    </dependency>
</dependencies>
```

---

## 2. Amazon Web Services — SNS & EventBridge

```java
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.eventbridge.EventBridgeClient;
import software.amazon.awssdk.services.eventbridge.model.PutEventsRequest;
import software.amazon.awssdk.services.eventbridge.model.PutEventsRequestEntry;
import software.amazon.awssdk.services.sns.SnsClient;
import software.amazon.awssdk.services.sns.model.MessageAttributeValue;
import software.amazon.awssdk.services.sns.model.PublishRequest;

import java.util.Map;

public class AwsEventPublisher implements AutoCloseable {

    private final SnsClient snsClient;
    private final EventBridgeClient ebClient;

    public AwsEventPublisher(Region region) {
        this.snsClient = SnsClient.builder().region(region).build();
        this.ebClient = EventBridgeClient.builder().region(region).build();
    }

    public String publishToSns(String topicArn, String jsonPayload, String eventType) {
        PublishRequest request = PublishRequest.builder()
                .topicArn(topicArn)
                .message(jsonPayload)
                .messageAttributes(Map.of(
                        "eventType", MessageAttributeValue.builder()
                                .dataType("String")
                                .stringValue(eventType)
                                .build()
                ))
                .build();

        return snsClient.publish(request).messageId();
    }

    public String putEventBridge(String busName, String source, String detailType, String jsonDetail) {
        PutEventsRequestEntry entry = PutEventsRequestEntry.builder()
                .eventBusName(busName)
                .source(source)
                .detailType(detailType)
                .detail(jsonDetail)
                .build();

        var response = ebClient.putEvents(PutEventsRequest.builder().entries(entry).build());
        return response.entries().get(0).eventId();
    }

    @Override
    public void close() {
        snsClient.close();
        ebClient.close();
    }
}
```

---

## 3. Microsoft Azure — Azure Event Grid

```java
import com.azure.core.models.CloudEvent;
import com.azure.core.models.CloudEventDataFormat;
import com.azure.core.util.BinaryData;
import com.azure.identity.DefaultAzureCredentialBuilder;
import com.azure.messaging.eventgrid.EventGridPublisherClient;
import com.azure.messaging.eventgrid.EventGridPublisherClientBuilder;

import java.util.List;

public class AzureEventGridService {

    private final EventGridPublisherClient<CloudEvent> client;

    public AzureEventGridService(String topicEndpoint) {
        this.client = new EventGridPublisherClientBuilder()
                .endpoint(topicEndpoint)
                .credential(new DefaultAzureCredentialBuilder().build())
                .buildCloudEventPublisherClient();
    }

    public void publishCloudEvent(String source, String type, String jsonPayload, String subject) {
        CloudEvent event = new CloudEvent(
                source,
                type,
                BinaryData.fromString(jsonPayload),
                CloudEventDataFormat.JSON,
                "application/json"
        ).setSubject(subject);

        client.sendEvents(List.of(event));
    }
}
```

---

## 4. Пример за употреба

```java
import software.amazon.awssdk.regions.Region;

public class Main {
    public static void main(String[] args) {
        String jsonOrder = "{\"orderId\":\"ORD-9001\",\"amount\":250.0,\"currency\":\"EUR\"}";

        // AWS SNS пример
        try (AwsEventPublisher awsPub = new AwsEventPublisher(Region.EU_CENTRAL_1)) {
            String msgId = awsPub.publishToSns(
                    "arn:aws:sns:eu-central-1:123456789012:OrdersTopic",
                    jsonOrder,
                    "OrderCreated"
            );
            System.out.println("SNS MessageId: " + msgId);
        }

        // Azure Event Grid пример
        AzureEventGridService azureEg = new AzureEventGridService(
                "https://azure.net"
        );
        azureEg.publishCloudEvent("/services/orders", "Shop.Orders.Created", jsonOrder, "orders/ORD-9001");
        System.out.println("Azure Event Grid събитието е изпратено.");
    }
}
```

---

[⬅️ Предишна](06-03-PubSub-Event-Routing-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](07-00-Next-Topic.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas

