[⬅️ Предишна: 02-02. C# Имплементация](02-02-Message-Queues-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-04. Java Имплементация](02-04-Message-Queues-Java.md)

---

# 🟡 02-03. JavaScript / Node.js Имплементация (`@aws-sdk/client-sqs` & `@azure/service-bus`)

## 1. Инсталация
```bash
npm install @aws-sdk/client-sqs @azure/service-bus @azure/identity
```

---

## 2. 🟠 Amazon SQS с `@aws-sdk/client-sqs`
```javascript
import {
  SQSClient,
  SendMessageCommand,
  ReceiveMessageCommand,
  DeleteMessageCommand,
} from "@aws-sdk/client-sqs";

const sqsClient = new SQSClient({ region: "eu-central-1" });

export async function sendSqsMessage(queueUrl, payload) {
  const result = await sqsClient.send(
    new SendMessageCommand({
      QueueUrl: queueUrl,
      MessageBody: JSON.stringify(payload),
    })
  );
  return result.MessageId;
}

export async function pollSqsMessages(queueUrl, onMessage) {
  const { Messages = [] } = await sqsClient.send(
    new ReceiveMessageCommand({
      QueueUrl: queueUrl,
      MaxNumberOfMessages: 10,
      WaitTimeSeconds: 20, // Long Polling
    })
  );

  for (const msg of Messages) {
    await onMessage(JSON.parse(msg.Body));
    await sqsClient.send(
      new DeleteMessageCommand({
        QueueUrl: queueUrl,
        ReceiptHandle: msg.ReceiptHandle,
      })
    );
  }
}
```

---

## 3. 🔵 Azure Service Bus с `@azure/service-bus`
```javascript
import { ServiceBusClient } from "@azure/service-bus";
import { DefaultAzureCredential } from "@azure/identity";

const sbClient = new ServiceBusClient(
  "sb-devlibrary-prod.servicebus.windows.net",
  new DefaultAzureCredential()
);

export async function sendServiceBusMessage(queueName, payload) {
  const sender = sbClient.createSender(queueName);
  try {
    await sender.sendMessages({
      body: payload,
      contentType: "application/json",
    });
  } finally {
    await sender.close();
  }
}

export async function receiveServiceBusBatch(queueName, onMessage) {
  const receiver = sbClient.createReceiver(queueName);
  try {
    const messages = await receiver.receiveMessages(10, { maxWaitTimeInMs: 10000 });
    for (const msg of messages) {
      await onMessage(msg.body);
      await receiver.completeMessage(msg);
    }
  } finally {
    await receiver.close();
  }
}
```

---

## 4. JavaScript Cheat Sheet

| Действие | 🟠 `@aws-sdk/client-sqs` | 🔵 `@azure/service-bus` |
| :--- | :--- | :--- |
| **Изпращане** | `sqs.send(new SendMessageCommand({...}))` | `await sender.sendMessages({ body })` |
| **Четене** | `sqs.send(new ReceiveMessageCommand({...}))` | `await receiver.receiveMessages(10)` |
| **Потвърждаване** | `sqs.send(new DeleteMessageCommand({...}))` | `await receiver.completeMessage(msg)` |
| **Пращане в DLQ** | Автоматично чрез Redrive Policy | `await receiver.deadLetterMessage(msg)` |

---

[⬅️ Предишна: 02-02. C# Имплементация](02-02-Message-Queues-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-04. Java Имплементация](02-04-Message-Queues-Java.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
