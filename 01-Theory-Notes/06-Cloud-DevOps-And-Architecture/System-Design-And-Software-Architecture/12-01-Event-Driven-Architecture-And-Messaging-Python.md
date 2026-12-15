[⬅️ Предишна](12-00-Event-Driven-Architecture-And-Messaging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-02-Event-Driven-Architecture-And-Messaging-CSharp.md)

---

# 🐍 12-01. Event-Driven Architecture & Messaging — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за събитийно-ориентирани архитектури (**EDA**) и надеждна обработка на съобщения в **Python 3.11+**. Покрива **Transactional Outbox Store & Relay Worker** (атомарен запис на бизнес състояние и събитие без Dual-Write риск), **Idempotent Consumer / Inbox Pattern** (защита срещу дублирани съобщения при At-Least-Once доставка), **Partitioned Event Log** (гарантирана подредба по `partition_key` чрез консистентен хеш), **Consumer Retry & Dead Letter Queue (DLQ) Router** (разграничаване между временни грешки и Poison Pill съобщения), продукционни Python инструменти (**Confluent Kafka Python**, **FastStream**, **aio-pika**, **Celery / Dramatiq**) и изолирани **`pytest`** тестове.

---

## 1. Transactional Outbox Store & Relay Worker (Решение на Dual-Write Проблема)

Осигурява атомарен запис на бизнес данните (напр. поръчка) и събитието в `Outbox` таблица в рамките на една локална транзакция, последван от асинхронен `OutboxRelay`, който публикува незавършените съобщения към брокера:

```python
from dataclasses import dataclass, field
from datetime import datetime, timezone
from enum import Enum
import threading
from typing import Any, Callable
import uuid

class OutboxStatus(Enum):
    PENDING = "PENDING"
    PUBLISHED = "PUBLISHED"

@dataclass
class OutboxMessage:
    message_id: str
    topic: str
    partition_key: str
    event_type: str
    payload: dict[str, Any]
    created_at: datetime
    status: OutboxStatus = OutboxStatus.PENDING
    published_at: datetime | None = None

class TransactionalOutboxStore:
    """Симулира ACID база данни, в която бизнес таблицата и outbox таблицата споделят една транзакция."""

    def __init__(self) -> None:
        self._orders: dict[str, dict[str, Any]] = {}
        self._outbox: list[OutboxMessage] = []
        self._lock = threading.Lock()

    def create_order_with_outbox_event(
        self,
        order_id: str,
        customer_id: str,
        total_amount: float,
    ) -> OutboxMessage:
        with self._lock:
            if order_id in self._orders:
                raise ValueError(f"Поръчка {order_id} вече съществува.")

            now = datetime.now(timezone.utc)
            order_record = {
                "order_id": order_id,
                "customer_id": customer_id,
                "total_amount": total_amount,
                "status": "CONFIRMED",
                "created_at": now.isoformat(),
            }
            event = OutboxMessage(
                message_id=str(uuid.uuid4()),
                topic="orders.events",
                partition_key=order_id,
                event_type="OrderConfirmed",
                payload=order_record.copy(),
                created_at=now,
            )

            # Атомарен запис на двете промени в една транзакция
            self._orders[order_id] = order_record
            self._outbox.append(event)
            return event

    def fetch_pending_batch(self, batch_size: int = 50) -> list[OutboxMessage]:
        with self._lock:
            return [msg for msg in self._outbox if msg.status == OutboxStatus.PENDING][:batch_size]

    def mark_published(self, message_id: str) -> None:
        with self._lock:
            for msg in self._outbox:
                if msg.message_id == message_id:
                    msg.status = OutboxStatus.PUBLISHED
                    msg.published_at = datetime.now(timezone.utc)
                    return

class OutboxRelayWorker:
    """Чете PENDING съобщения от Outbox и ги изпраща към Message Broker."""

    def __init__(
        self,
        store: TransactionalOutboxStore,
        publish_fn: Callable[[OutboxMessage], None],
    ) -> None:
        self._store = store
        self._publish = publish_fn

    def relay_once(self, batch_size: int = 50) -> int:
        pending = self._store.fetch_pending_batch(batch_size)
        published_count = 0
        for msg in pending:
            # При грешка в publish_fn съобщението остава PENDING и ще бъде повторено при следващия цикъл
            self._publish(msg)
            self._store.mark_published(msg.message_id)
            published_count += 1
        return published_count
```

---

## 2. Idempotent Consumer (Inbox Pattern) & Poison Pill DLQ Router

Гарантира **Effectively-Once** обработка при **At-Least-Once** доставка чрез запис на `message_id` в `Inbox` регистър и рутира повредените (**Poison Pill**) или изчерпали опитите си съобщения към **Dead Letter Queue (DLQ)**:

```python
from dataclasses import dataclass
import threading
from typing import Any, Callable

class TransientProcessingError(Exception):
    """Временна грешка (напр. network timeout) — подлежи на retry."""

class PoisonPillError(Exception):
    """Невалидно/повредено съобщение — изпраща се директно в DLQ без retry."""

@dataclass(frozen=True)
class EventEnvelope:
    message_id: str
    topic: str
    partition_key: str
    event_type: str
    payload: dict[str, Any]
    attempt: int = 1

@dataclass(frozen=True)
class DeadLetterRecord:
    original_event: EventEnvelope
    error_type: str
    error_message: str

class ReliableEventConsumer:
    def __init__(
        self,
        max_retries: int = 3,
        dlq_sink: Callable[[DeadLetterRecord], None] | None = None,
    ) -> None:
        self._max_retries = max_retries
        self._dlq_sink = dlq_sink or (lambda _: None)
        self._processed_ids: set[str] = set()
        self._lock = threading.Lock()

    def handle_with_retry_and_dlq(
        self,
        event: EventEnvelope,
        business_handler: Callable[[EventEnvelope], None],
    ) -> str:
        """
        Връща статус:
        - 'DUPLICATE_SKIPPED': вече обработено съобщение (Inbox hit)
        - 'PROCESSED': успешно обработено
        - 'SENT_TO_DLQ': изпратено в Dead Letter Queue
        """
        with self._lock:
            if event.message_id in self._processed_ids:
                return "DUPLICATE_SKIPPED"

        for attempt in range(1, self._max_retries + 1):
            current_event = EventEnvelope(
                message_id=event.message_id,
                topic=event.topic,
                partition_key=event.partition_key,
                event_type=event.event_type,
                payload=event.payload,
                attempt=attempt,
            )
            try:
                business_handler(current_event)
                with self._lock:
                    self._processed_ids.add(event.message_id)
                return "PROCESSED"
            except PoisonPillError as exc:
                self._dlq_sink(
                    DeadLetterRecord(
                        original_event=current_event,
                        error_type=type(exc).__name__,
                        error_message=str(exc),
                    )
                )
                return "SENT_TO_DLQ"
            except TransientProcessingError as exc:
                if attempt == self._max_retries:
                    self._dlq_sink(
                        DeadLetterRecord(
                            original_event=current_event,
                            error_type=type(exc).__name__,
                            error_message=str(exc),
                        )
                    )
                    return "SENT_TO_DLQ"

        return "SENT_TO_DLQ"
```

---

## 3. Partitioned Event Log (Гарантирана Подредба по Partition Key)

Симулира поведението на **Apache Kafka**: всички събития с един и същ `partition_key` (напр. `order_id`) се насочват детерминистично към един и същ дял (partition) чрез хеширане и запазват строгия си хронологичен ред:

```python
import hashlib
from typing import Sequence

class PartitionedTopicLog:
    def __init__(self, num_partitions: int = 4) -> None:
        if num_partitions <= 0:
            raise ValueError("Броят дялове трябва да е > 0.")
        self._num_partitions = num_partitions
        self._partitions: list[list[EventEnvelope]] = [[] for _ in range(num_partitions)]

    def resolve_partition(self, partition_key: str) -> int:
        digest = hashlib.sha256(partition_key.encode("utf-8")).digest()
        hash_int = int.from_bytes(digest[:8], "big")
        return hash_int % self._num_partitions

    def append(self, event: EventEnvelope) -> int:
        partition_id = self.resolve_partition(event.partition_key)
        self._partitions[partition_id].append(event)
        return partition_id

    def read_partition(self, partition_id: int) -> Sequence[EventEnvelope]:
        return tuple(self._partitions[partition_id])
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **Confluent Kafka Python (`confluent-kafka`):** Високопроизводителна обвивка около C библиотеката `librdkafka` с пълна поддръжка на **Idempotent Producer (`enable.idempotence=True`)**, ръчно управление на offsets (`enable.auto.commit=False`) и Schema Registry (Avro / Protobuf / JSON Schema).
* **FastStream:** Модерен асинхронен Python framework за събитийно-ориентирани микросървиси с унифициран API за **Kafka**, **RabbitMQ**, **NATS** и **Redis Streams**, автоматична Pydantic валидация и AsyncAPI документация.
* **`aio-pika`:** Пълнофункционален асинхронен клиент за **RabbitMQ** (AMQP 0-9-1) с поддръжка на Publisher Confirms, Dead Letter Exchanges (`x-dead-letter-exchange`) и автоматично възстановяване на връзката.

---

## 5. Unit Тестове (`pytest`)

```python
import pytest

def test_transactional_outbox_and_relay_recovers_from_broker_outage() -> None:
    store = TransactionalOutboxStore()
    broker = PartitionedEventBroker(num_partitions=4)
    should_fail = True

    class FlakyBrokerProxy:
        def publish(self, topic: str, partition_key: str, event: DomainEvent) -> None:
            if should_fail:
                raise ConnectionError("Kafka broker временно недостъпен")
            broker.publish(topic, partition_key, event)

    relay = OutboxRelayWorker(store, FlakyBrokerProxy(), max_attempts=3)
    event = store.create_order_with_outbox("ord-1001", "cust-77", 249.90)

    # 1. Първи опит за изпращане -> брокерът пада, записът остава PENDING в Outbox
    assert relay.run_once() == 0
    assert len(store.fetch_pending()) == 1

    # 2. Брокерът се възстановява -> Relay изпраща събитието и го маркира PUBLISHED
    should_fail = False
    assert relay.run_once() == 1
    assert len(store.fetch_pending()) == 0

    partition_id = broker.resolve_partition("ord-1001")
    assert [e.event_id for e in broker.read_partition(partition_id)] == [event.event_id]

def test_idempotent_consumer_ignores_duplicates_and_routes_poison_pills_to_dlq() -> None:
    dlq_messages: list[DeadLetterEnvelope] = []
    consumer = IdempotentEventConsumer(max_retries=3, dlq_sink=dlq_messages.append)
    processed_orders: list[str] = []

    valid_event = DomainEvent(
        event_id="evt-001",
        aggregate_id="ord-55",
        event_type="OrderPaid",
        topic="orders.events",
        payload={"order_id": "ord-55", "amount": 100},
    )

    def handle_valid(evt: DomainEvent) -> None:
        processed_orders.append(evt.payload["order_id"])

    # At-Least-Once доставка на едно и също събитие два пъти -> изпълнява се точно веднъж
    assert consumer.consume(valid_event, handle_valid) == "PROCESSED"
    assert consumer.consume(valid_event, handle_valid) == "DUPLICATE_IGNORED"
    assert processed_orders == ["ord-55"]

    # Poison Pill съобщение -> веднага в DLQ без повторения
    poison_event = DomainEvent(
        event_id="evt-poison-99",
        aggregate_id="ord-99",
        event_type="OrderPaid",
        topic="orders.events",
        payload={"corrupted": True},
    )
    attempts_counter = 0

    def handle_poison(evt: DomainEvent) -> None:
        nonlocal attempts_counter
        attempts_counter += 1
        raise NonRetryableMessageError("Липсва задължително поле order_id")

    assert consumer.consume(poison_event, handle_poison) == "SENT_TO_DLQ"
    assert attempts_counter == 1
    assert len(dlq_messages) == 1
    assert dlq_messages[0].event.event_id == "evt-poison-99"
```

---

[⬅️ Предишна](12-00-Event-Driven-Architecture-And-Messaging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](12-02-Event-Driven-Architecture-And-Messaging-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
