[⬅️ Предишна](06-01-PubSub-Event-Routing-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-PubSub-Event-Routing-JavaScript.md)

---

# 🟣 Тема 06: Pub/Sub & Event Routing — C# (.NET) SDK

Асинхронна продукционна имплементация за .NET 8+ чрез **AWSSDK.SimpleNotificationService**, **AWSSDK.EventBridge** и **Azure.Messaging.EventGrid**.

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="AWSSDK.SimpleNotificationService" Version="3.7.301" />
  <PackageReference Include="AWSSDK.EventBridge" Version="3.7.301" />
  <PackageReference Include="Azure.Messaging.EventGrid" Version="4.24.0" />
  
</ItemGroup>
```

---

## 2. Amazon Web Services — SNS & EventBridge

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.EventBridge;
using Amazon.EventBridge.Model;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;

public sealed class AwsEventPublisher : IDisposable
{
    private readonly IAmazonSimpleNotificationService _snsClient;
    private readonly IAmazonEventBridge _ebClient;

    public AwsEventPublisher(RegionEndpoint region)
    {
        _snsClient = new AmazonSimpleNotificationServiceClient(region);
        _ebClient = new AmazonEventBridgeClient(region);
    }

    public async Task<string> PublishToSnsAsync<T>(string topicArn, T payload, string eventType, CancellationToken ct = default)
    {
        var request = new PublishRequest
        {
            TopicArn = topicArn,
            Message = JsonSerializer.Serialize(payload),
            MessageAttributes = new Dictionary<string, MessageAttributeValue>
            {
                ["eventType"] = new MessageAttributeValue { DataType = "String", StringValue = eventType }
            }
        };

        PublishResponse response = await _snsClient.PublishAsync(request, ct);
        return response.MessageId;
    }

    public async Task<string> PutEventBridgeAsync<T>(string busName, string source, string detailType, T detail, CancellationToken ct = default)
    {
        var request = new PutEventsRequest
        {
            Entries = new List<PutEventsRequestEntry>
            {
                new PutEventsRequestEntry
                {
                    EventBusName = busName,
                    Source = source,
                    DetailType = detailType,
                    Detail = JsonSerializer.Serialize(detail)
                }
            }
        };

        PutEventsResponse response = await _ebClient.PutEventsAsync(request, ct);
        return response.Entries[0].EventId;
    }

    public void Dispose()
    {
        _snsClient.Dispose();
        _ebClient.Dispose();
    }
}
```

---

## 3. Microsoft Azure — Azure Event Grid

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using Azure.Identity;
using Azure.Messaging;
using Azure.Messaging.EventGrid;

public sealed class AzureEventGridService
{
    private readonly EventGridPublisherClient _client;

    public AzureEventGridService(string topicEndpoint)
    {
        _client = new EventGridPublisherClient(new Uri(topicEndpoint), new DefaultAzureCredential());
    }

    public async Task PublishCloudEventAsync<T>(string source, string eventType, T data, string subject = "", CancellationToken ct = default)
    {
        var cloudEvent = new CloudEvent(source, eventType, data)
        {
            Subject = subject
        };

        await _client.SendEventAsync(cloudEvent, ct);
    }
}
```

---

## 4. Пример за употреба

```csharp
using System;
using System.Threading.Tasks;
using Amazon;

public record OrderCreatedEvent(string OrderId, decimal Amount, string Currency);

public class Program
{
    public static async Task Main()
    {
        var payload = new OrderCreatedEvent("ORD-9001", 250.00m, "EUR");

        // AWS SNS пример
        using var awsPub = new AwsEventPublisher(RegionEndpoint.EUCentral1);
        string msgId = await awsPub.PublishToSnsAsync(
            "arn:aws:sns:eu-central-1:123456789012:OrdersTopic", payload, "OrderCreated");
        Console.WriteLine(\$"SNS MessageId: {msgId}");

        // Azure Event Grid пример
        var azureEg = new AzureEventGridService(
            "https://azure.net");
        await azureEg.PublishCloudEventAsync("/services/orders", "Shop.Orders.Created", payload, "orders/ORD-9001");
        Console.WriteLine("Azure Event Grid събитието е изпратено.");
    }
}
```

---

[⬅️ Предишна](06-01-PubSub-Event-Routing-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-03-PubSub-Event-Routing-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas

