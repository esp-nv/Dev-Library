[⬅️ Предишна](06-02-PubSub-Event-Routing-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-PubSub-Event-Routing-Java.md)

---

# 🟨 Тема 06: Pub/Sub & Event Routing — JavaScript (Node.js) SDK

Модулна ES6+ имплементация за Node.js чрез **AWS SDK v3 (`@aws-sdk/client-sns`, `@aws-sdk/client-eventbridge`)** и **`@azure/eventgrid`**.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "@aws-sdk/client-sns": "^3.550.0",
    "@aws-sdk/client-eventbridge": "^3.550.0",
    "@azure/eventgrid": "^5.0.0",
    "@azure/identity": "^4.1.0"
  }
}
```

---

## 2. Amazon Web Services — SNS & EventBridge

```javascript
import { SNSClient, PublishCommand } from "@aws-sdk/client-sns";
import { EventBridgeClient, PutEventsCommand } from "@aws-sdk/client-eventbridge";

export class AwsEventPublisher {
    constructor(region = "eu-central-1") {
        this.sns = new SNSClient({ region });
        this.eb = new EventBridgeClient({ region });
    }

    async publishToSns(topicArn, payload, eventType) {
        const command = new PublishCommand({
            TopicArn: topicArn,
            Message: JSON.stringify(payload),
            MessageAttributes: {
                eventType: { DataType: "String", StringValue: eventType }
            }
        });
        const response = await this.sns.send(command);
        return response.MessageId;
    }

    async putEventBridge(busName, source, detailType, detail) {
        const command = new PutEventsCommand({
            Entries: [
                {
                    EventBusName: busName,
                    Source: source,
                    DetailType: detailType,
                    Detail: JSON.stringify(detail)
                }
            ]
        });
        const response = await this.eb.send(command);
        return response.Entries[0].EventId;
    }
}
```

---

## 3. Microsoft Azure — Azure Event Grid

```javascript
import { EventGridPublisherClient } from "@azure/eventgrid";
import { DefaultAzureCredential } from "@azure/identity";

export class AzureEventGridService {
    constructor(topicEndpoint) {
        this.client = new EventGridPublisherClient(
            topicEndpoint,
            "CloudEvent",
            new DefaultAzureCredential()
        );
    }

    async publishCloudEvent(source, type, data, subject = "") {
        await this.client.send([
            {
                source,
                type,
                subject,
                data
            }
        ]);
    }
}
```

---

## 4. Пример за употреба

```javascript
async function main() {
    const orderData = { orderId: "ORD-9001", amount: 250.0, currency: "EUR" };

    // AWS SNS пример
    const awsPub = new AwsEventPublisher("eu-central-1");
    const msgId = await awsPub.publishToSns(
        "arn:aws:sns:eu-central-1:123456789012:OrdersTopic",
        orderData,
        "OrderCreated"
    );
    console.log("SNS MessageId:", msgId);

    // Azure Event Grid пример
    const azureEg = new AzureEventGridService(
        "https://azure.net"
    );
    await azureEg.publishCloudEvent(
        "/services/orders",
        "Shop.Orders.Created",
        orderData,
        "orders/ORD-9001"
    );
    console.log("Azure Event Grid събитието е изпратено.");
}

main().catch(console.error);
```

---

[⬅️ Предишна](06-02-PubSub-Event-Routing-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-04-PubSub-Event-Routing-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas

