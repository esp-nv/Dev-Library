[⬅️ Предишна: 02-01. Python Имплементация](02-01-Message-Queues-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-03. JavaScript Имплементация](02-03-Message-Queues-JavaScript.md)

---

# 🟣 02-02. C# Имплементация (`AWSSDK.SQS` & `Azure.Messaging.ServiceBus`)

## 1. Инсталация
```bash
dotnet add package AWSSDK.SQS
dotnet add package Azure.Messaging.ServiceBus
dotnet add package Azure.Identity
```

---

## 2. 🟠 Amazon SQS с `AWSSDK.SQS`
```csharp
using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;

public sealed class AwsSqsQueueService(IAmazonSQS sqsClient)
{
    public async Task<string> SendAsync<T>(string queueUrl, T payload, CancellationToken ct = default)
    {
        var response = await sqsClient.SendMessageAsync(new SendMessageRequest
        {
            QueueUrl = queueUrl,
            MessageBody = JsonSerializer.Serialize(payload)
        }, ct);

        return response.MessageId;
    }

    public async Task PollOnceAsync<T>(string queueUrl, Func<T, Task> handler, CancellationToken ct = default)
    {
        var response = await sqsClient.ReceiveMessageAsync(new ReceiveMessageRequest
        {
            QueueUrl = queueUrl,
            MaxNumberOfMessages = 10,
            WaitTimeSeconds = 20 // Long Polling
        }, ct);

        foreach (Message msg in response.Messages)
        {
            T? data = JsonSerializer.Deserialize<T>(msg.Body);
            if (data is not null)
            {
                await handler(data);
            }

            await sqsClient.DeleteMessageAsync(queueUrl, msg.ReceiptHandle, ct);
        }
    }
}
```

---

## 3. 🔵 Azure Service Bus с `Azure.Messaging.ServiceBus`
```csharp
using System.Text.Json;
using Azure.Identity;
using Azure.Messaging.ServiceBus;

public sealed class AzureServiceBusService : IAsyncDisposable
{
    private readonly ServiceBusClient _client =
        new("sb-devlibrary-prod.servicebus.windows.net", new DefaultAzureCredential());

    public async Task SendAsync<T>(string queueName, T payload, CancellationToken ct = default)
    {
        await using ServiceBusSender sender = _client.CreateSender(queueName);
        var message = new ServiceBusMessage(JsonSerializer.Serialize(payload))
        {
            ContentType = "application/json"
        };
        await sender.SendMessageAsync(message, ct);
    }

    public async Task ReceiveBatchAsync<T>(string queueName, Func<T, Task> handler, CancellationToken ct = default)
    {
        await using ServiceBusReceiver receiver = _client.CreateReceiver(queueName);
        IReadOnlyList<ServiceBusReceivedMessage> messages =
            await receiver.ReceiveMessagesAsync(maxMessages: 10, maxWaitTime: TimeSpan.FromSeconds(10), ct);

        foreach (ServiceBusReceivedMessage msg in messages)
        {
            T? data = msg.Body.ToObjectFromJson<T>();
            if (data is not null)
            {
                await handler(data);
            }
            await receiver.CompleteMessageAsync(msg, ct);
        }
    }

    public ValueTask DisposeAsync() => _client.DisposeAsync();
}
```

---

## 4. C# Cheat Sheet

| Действие | 🟠 `IAmazonSQS` | 🔵 `Azure.Messaging.ServiceBus` |
| :--- | :--- | :--- |
| **Изпращане** | `await sqs.SendMessageAsync(req, ct)` | `await sender.SendMessageAsync(msg, ct)` |
| **Четене** | `await sqs.ReceiveMessageAsync(req, ct)` | `await receiver.ReceiveMessagesAsync(10, wait, ct)` |
| **Потвърждаване** | `await sqs.DeleteMessageAsync(url, handle, ct)` | `await receiver.CompleteMessageAsync(msg, ct)` |
| **Пращане в DLQ** | Автоматично чрез Redrive Policy | `await receiver.DeadLetterMessageAsync(msg, ...)` |

---

[⬅️ Предишна: 02-01. Python Имплементация](02-01-Message-Queues-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-03. JavaScript Имплементация](02-03-Message-Queues-JavaScript.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
