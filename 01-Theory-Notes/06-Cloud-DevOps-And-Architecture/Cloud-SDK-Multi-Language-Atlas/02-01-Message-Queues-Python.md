[⬅️ Предишна: 02-00. Message Queues Теория](02-00-Message-Queues-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-02. C# Имплементация](02-02-Message-Queues-CSharp.md)

---

# 🐍 02-01. Python Имплементация (`boto3` SQS & `azure-servicebus`)

## 1. Инсталация
```bash
pip install boto3 azure-servicebus azure-identity
```

---

## 2. 🟠 Amazon SQS с `boto3`
```python
import json
import boto3

sqs = boto3.client("sqs", region_name="eu-central-1")


def send_sqs_message(queue_url: str, payload: dict) -> str:
    response = sqs.send_message(
        QueueUrl=queue_url,
        MessageBody=json.dumps(payload),
    )
    return response["MessageId"]


def poll_and_process_sqs(queue_url: str) -> None:
    response = sqs.receive_message(
        QueueUrl=queue_url,
        MaxNumberOfMessages=10,
        WaitTimeSeconds=20,  # Long Polling
    )

    for msg in response.get("Messages", []):
        body = json.loads(msg["Body"])
        print(f"Processing SQS message {msg['MessageId']}: {body}")

        # Изтриваме съобщението САМО след успешна обработка
        sqs.delete_message(
            QueueUrl=queue_url,
            ReceiptHandle=msg["ReceiptHandle"],
        )
```

---

## 3. 🔵 Azure Service Bus с `azure-servicebus`
```python
import json
from azure.identity import DefaultAzureCredential
from azure.servicebus import ServiceBusClient, ServiceBusMessage

NAMESPACE = "sb-devlibrary-prod.servicebus.windows.net"
credential = DefaultAzureCredential()


def send_servicebus_message(queue_name: str, payload: dict) -> None:
    with ServiceBusClient(NAMESPACE, credential) as client:
        with client.get_queue_sender(queue_name) as sender:
            message = ServiceBusMessage(json.dumps(payload), content_type="application/json")
            sender.send_messages(message)


def receive_servicebus_messages(queue_name: str) -> None:
    with ServiceBusClient(NAMESPACE, credential) as client:
        with client.get_queue_receiver(queue_name, max_wait_time=10) as receiver:
            for msg in receiver:
                body = json.loads(str(msg))
                print(f"Processing Service Bus message {msg.message_id}: {body}")
                # Потвърждава успешната обработка и премахва съобщението от опашката
                receiver.complete_message(msg)
```

---

## 4. Python Cheat Sheet

| Действие | 🟠 `boto3` (SQS) | 🔵 `azure-servicebus` |
| :--- | :--- | :--- |
| **Изпращане** | `sqs.send_message(QueueUrl=u, MessageBody=s)` | `sender.send_messages(ServiceBusMessage(s))` |
| **Четене** | `sqs.receive_message(..., WaitTimeSeconds=20)` | `receiver.receive_messages(max_message_count=10)` |
| **Потвърждаване** | `sqs.delete_message(QueueUrl=u, ReceiptHandle=h)` | `receiver.complete_message(msg)` |
| **Пращане в DLQ** | Автоматично след `maxReceiveCount` опита | `receiver.dead_letter_message(msg, reason="...")` |

---

[⬅️ Предишна: 02-00. Message Queues Теория](02-00-Message-Queues-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 02-02. C# Имплементация](02-02-Message-Queues-CSharp.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
