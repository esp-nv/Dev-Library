[⬅️ Предишна: 02-03. JavaScript Имплементация](02-03-Message-Queues-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 03-00. Secrets Management Теория](03-00-Secrets-Management-Theory.md)

---

# ☕ 02-04. Java Имплементация (`software.amazon.awssdk:sqs` & `azure-messaging-servicebus`)

## 1. Зависимости (`pom.xml` / Maven)
```xml
<dependency>
    <groupId>software.amazon.awssdk</groupId>
    <artifactId>sqs</artifactId>
    <version>2.25.0</version>
</dependency>
<dependency>
    <groupId>com.azure</groupId>
    <artifactId>azure-messaging-servicebus</artifactId>
    <version>7.15.0</version>
</dependency>
<dependency>
    <groupId>com.azure</groupId>
    <artifactId>azure-identity</artifactId>
    <version>1.12.0</version>
</dependency>
```

---

## 2. 🟠 Amazon SQS с AWS SDK for Java 2.x
```java
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.sqs.SqsClient;
import software.amazon.awssdk.services.sqs.model.DeleteMessageRequest;
import software.amazon.awssdk.services.sqs.model.Message;
import software.amazon.awssdk.services.sqs.model.ReceiveMessageRequest;
import software.amazon.awssdk.services.sqs.model.SendMessageRequest;

import java.util.List;
import java.util.function.Consumer;

public class AwsSqsQueueService {
    private final SqsClient sqsClient = SqsClient.builder()
            .region(Region.EU_CENTRAL_1)
            .build();

    public String sendMessage(String queueUrl, String jsonBody) {
        return sqsClient.sendMessage(SendMessageRequest.builder()
                .queueUrl(queueUrl)
                .messageBody(jsonBody)
                .build()).messageId();
    }

    public void pollAndProcess(String queueUrl, Consumer<String> handler) {
        List<Message> messages = sqsClient.receiveMessage(ReceiveMessageRequest.builder()
                .queueUrl(queueUrl)
                .maxNumberOfMessages(10)
                .waitTimeSeconds(20) // Long Polling
                .build()).messages();

        for (Message msg : messages) {
            handler.accept(msg.body());
            sqsClient.deleteMessage(DeleteMessageRequest.builder()
                    .queueUrl(queueUrl)
                    .receiptHandle(msg.receiptHandle())
                    .build());
        }
    }
}
```

---

## 3. 🔵 Azure Service Bus с `com.azure:azure-messaging-servicebus`
```java
import com.azure.identity.DefaultAzureCredentialBuilder;
import com.azure.messaging.servicebus.*;

import java.time.Duration;
import java.util.function.Consumer;

public class AzureServiceBusService {
    private static final String NAMESPACE = "sb-devlibrary-prod.servicebus.windows.net";

    public void sendMessage(String queueName, String jsonBody) {
        try (ServiceBusSenderClient sender = new ServiceBusClientBuilder()
                .fullyQualifiedNamespace(NAMESPACE)
                .credential(new DefaultAzureCredentialBuilder().build())
                .sender()
                .queueName(queueName)
                .buildClient()) {

            sender.sendMessage(new ServiceBusMessage(jsonBody));
        }
    }

    public void receiveBatch(String queueName, Consumer<String> handler) {
        try (ServiceBusReceiverClient receiver = new ServiceBusClientBuilder()
                .fullyQualifiedNamespace(NAMESPACE)
                .credential(new DefaultAzureCredentialBuilder().build())
                .receiver()
                .queueName(queueName)
                .buildClient()) {

            for (ServiceBusReceivedMessage msg : receiver.receiveMessages(10, Duration.ofSeconds(10))) {
                handler.accept(msg.getBody().toString());
                receiver.complete(msg);
            }
        }
    }
}
```

---

## 4. Java Cheat Sheet

| Действие | 🟠 `SqsClient` | 🔵 `Azure Service Bus` |
| :--- | :--- | :--- |
| **Изпращане** | `sqsClient.sendMessage(req)` | `sender.sendMessage(new ServiceBusMessage(body))` |
| **Четене** | `sqsClient.receiveMessage(req)` | `receiver.receiveMessages(10, Duration.ofSeconds(10))` |
| **Потвърждаване** | `sqsClient.deleteMessage(req)` | `receiver.complete(msg)` |
| **Пращане в DLQ** | Автоматично чрез Redrive Policy | `receiver.deadLetter(msg)` |

---

[⬅️ Предишна: 02-03. JavaScript Имплементация](02-03-Message-Queues-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 03-00. Secrets Management Теория](03-00-Secrets-Management-Theory.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
