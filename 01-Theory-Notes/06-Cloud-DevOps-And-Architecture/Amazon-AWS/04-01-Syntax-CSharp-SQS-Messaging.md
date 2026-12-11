[⬅️ Предишна: 04-00. Мониторинг и Опашки: CloudWatch, SQS & SNS](04-00-AWS-Monitoring-And-Messaging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 94-Cheatsheet. Архитектура, Региони и Основни Услуги в AWS](94-Cheatsheet-AWS-Core-Concepts.md)

---

# 🟠 04-01. Синтаксис: Опашки в C# с Amazon SQS (`AWSSDK.SQS`)

> **Резюме:** Пълен практически пример с коментиран C# код за изпращане (**Producer**) и фоново четене с **Long Polling** (**Consumer `BackgroundService`**) на съобщения от **Amazon SQS** чрез официалния пакет **`AWSSDK.SQS`**.

---

## 1. Създаване на SQS Опашка с AWS CLI

```bash
# Създаване на стандартна SQS опашка с 60 сек. Visibility Timeout и 20 сек. Long Polling
aws sqs create-queue \
  --queue-name order-processing-queue \
  --attributes VisibilityTimeout=60,ReceiveMessageWaitTimeSeconds=20

# Изпращане на тестово съобщение от терминала
aws sqs send-message \
  --queue-url https://amazonaws.com \
  --message-body '{"orderId": 1001, "customerEmail": "ivan@example.com"}'
```

---

## 2. Producer & Consumer в ASP.NET Core (`AWSSDK.SQS`)

### Инсталация на NuGet пакета
```bash
dotnet add package AWSSDK.SQS
```

### Producer: Изпращане на събитие в SQS опашка
```csharp
using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;

public sealed record OrderCreatedEvent(int OrderId, string CustomerEmail, decimal TotalAmount);

public sealed class SqsOrderPublisher
{
    private readonly IAmazonSQS _sqsClient;
    private const string QueueUrl = "https://amazonaws.com";

    public SqsOrderPublisher(IAmazonSQS sqsClient)
    {
        _sqsClient = sqsClient;
    }

    public async Task PublishOrderCreatedAsync(OrderCreatedEvent orderEvent, CancellationToken ct = default)
    {
        var request = new SendMessageRequest
        {
            QueueUrl = QueueUrl,
            MessageBody = JsonSerializer.Serialize(orderEvent),
            MessageAttributes = new Dictionary<string, MessageAttributeValue>
            {
                ["EventType"] = new MessageAttributeValue
                {
                    DataType = "String",
                    StringValue = nameof(OrderCreatedEvent)
                }
            }
        };

        await _sqsClient.SendMessageAsync(request, ct);
    }
}
```

### Consumer: Фонова услуга (`BackgroundService`) с Long Polling
```csharp
using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;

public sealed class SqsOrderConsumerWorker : BackgroundService
{
    private readonly IAmazonSQS _sqsClient;
    private readonly ILogger<SqsOrderConsumerWorker> _logger;
    private const string QueueUrl = "https://amazonaws.com";

    public SqsOrderConsumerWorker(IAmazonSQS sqsClient, ILogger<SqsOrderConsumerWorker> logger)
    {
        _sqsClient = sqsClient;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var receiveRequest = new ReceiveMessageRequest
            {
                QueueUrl = QueueUrl,
                MaxNumberOfMessages = 10, // Взима до 10 съобщения наведнъж
                WaitTimeSeconds = 20      // Long Polling: чака до 20 сек., пести API заявки и пари!
            };

            ReceiveMessageResponse response = await _sqsClient.ReceiveMessageAsync(receiveRequest, stoppingToken);

            foreach (Message message in response.Messages)
            {
                try
                {
                    var orderEvent = JsonSerializer.Deserialize<OrderCreatedEvent>(message.Body);
                    _logger.LogInformation("Processing Order #{OrderId} for {Email}", orderEvent?.OrderId, orderEvent?.CustomerEmail);

                    // TODO: Изпращане на имейл / генериране на фактура

                    // КРИТИЧНО: Изтриваме съобщението от опашката само след успешна обработка!
                    await _sqsClient.DeleteMessageAsync(QueueUrl, message.ReceiptHandle, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process SQS message {MessageId}. It will retry after VisibilityTimeout.", message.MessageId);
                }
            }
        }
    }
}
```

---

[⬅️ Предишна: 04-00. Мониторинг и Опашки: CloudWatch, SQS & SNS](04-00-AWS-Monitoring-And-Messaging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 94-Cheatsheet. Архитектура, Региони и Основни Услуги в AWS](94-Cheatsheet-AWS-Core-Concepts.md)

© 2026 Dev-Library / 🟠 Amazon Web Services

