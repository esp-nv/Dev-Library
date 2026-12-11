[⬅️ Предишна](06-00-PubSub-Event-Routing-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-PubSub-Event-Routing-CSharp.md)

---

# 🐍 Тема 06: Pub/Sub & Event Routing — Python SDK

Продукционна имплементация за публикуване на събития чрез **Boto3 (Amazon SNS & EventBridge)** и **Azure Event Grid SDK for Python**.

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
boto3>=1.34.0
azure-identity>=1.15.0
azure-eventgrid>=4.19.0
```

---

## 2. Amazon Web Services — SNS & EventBridge

```python
import json
import boto3
from botocore.exceptions import ClientError


class AwsEventPublisher:
    def __init__(self, region_name: str = "eu-central-1"):
        self.sns = boto3.client("sns", region_name=region_name)
        self.events = boto3.client("events", region_name=region_name)

    def publish_to_sns(self, topic_arn: str, payload: dict, event_type: str) -> str:
        """Публикува съобщение в SNS Topic с атрибут за филтриране."""
        try:
            response = self.sns.publish(
                TopicArn=topic_arn,
                Message=json.dumps(payload),
                MessageAttributes={
                    "eventType": {"DataType": "String", "StringValue": event_type}
                }
            )
            return response["MessageId"]
        except ClientError as exc:
            raise RuntimeError(f"SNS Publish грешка: {exc}") from exc

    def put_eventbridge_event(self, bus_name: str, source: str, detail_type: str, detail: dict) -> str:
        """Изпраща структурирано събитие към Amazon EventBridge."""
        response = self.events.put_events(
            Entries=[
                {
                    "EventBusName": bus_name,
                    "Source": source,
                    "DetailType": detail_type,
                    "Detail": json.dumps(detail)
                }
            ]
        )
        if response["FailedEntryCount"] > 0:
            raise RuntimeError(f"EventBridge грешка: {response['Entries'][0]}")
        return response["Entries"][0]["EventId"]
```

---

## 3. Microsoft Azure — Azure Event Grid

Използва стандарта **CloudEvent** и `DefaultAzureCredential` за удостоверяване чрез Entra ID.

```python
from azure.core.messaging import CloudEvent
from azure.eventgrid import EventGridPublisherClient
from azure.identity import DefaultAzureCredential


class AzureEventGridService:
    def __init__(self, topic_endpoint: str):
        credential = DefaultAzureCredential()
        self.client = EventGridPublisherClient(endpoint=topic_endpoint, credential=credential)

    def publish_cloud_event(self, source: str, event_type: str, data: dict, subject: str = "") -> None:
        """Публикува събитие във формат CloudEvents v1.0 към Azure Event Grid."""
        event = CloudEvent(
            source=source,
            type=event_type,
            subject=subject,
            data=data
        )
        self.client.send([event])
```

---

## 4. Пример за употреба

```python
if __name__ == "__main__":
    order_data = {"orderId": "ORD-9001", "amount": 250.00, "currency": "EUR"}

    # AWS SNS & EventBridge пример
    aws_pub = AwsEventPublisher(region_name="eu-central-1")
    msg_id = aws_pub.publish_to_sns(
        topic_arn="arn:aws:sns:eu-central-1:123456789012:OrdersTopic",
        payload=order_data,
        event_type="OrderCreated"
    )
    print(f"SNS MessageId: {msg_id}")

    # Azure Event Grid пример
    azure_eg = AzureEventGridService(
        topic_endpoint="https://azure.net"
    )
    azure_eg.publish_cloud_event(
        source="/services/orders",
        event_type="Shop.Orders.Created",
        subject="orders/ORD-9001",
        data=order_data
    )
    print("Azure Event Grid събитието е изпратено.")
```

---

[⬅️ Предишна](06-00-PubSub-Event-Routing-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-02-PubSub-Event-Routing-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas

