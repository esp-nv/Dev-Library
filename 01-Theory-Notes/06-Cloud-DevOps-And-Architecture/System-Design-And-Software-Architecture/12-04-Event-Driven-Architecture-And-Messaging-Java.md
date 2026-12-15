[⬅️ Предишна](12-03-Event-Driven-Architecture-And-Messaging-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-00-Data-Storage-And-Consistency-Patterns.md)

---

# ☕ 12-04. Event-Driven Architecture & Messaging — Java 21+

**Резюме:** Продукционна имплементация на ключовите шаблони за събитийно-ориентирани системи и асинхронна комуникация в **Java 21+**. Покрива **Transactional Outbox Store & Relay Worker** (елиминиране на Dual-Write проблема), **Idempotent Consumer (Inbox Pattern)** за постигане на *Effectively-Once* обработка при *At-Least-Once* доставка, **Partitioned Event Broker** (детерминирано маршрутизиране по `partitionKey` чрез SHA-256 за гарантирана FIFO подредба на агрегата), **Retry & Dead Letter Queue (DLQ) Router** за изолиране на *Poison Pill* съобщения, продукционни Java инструменти (**Spring Kafka**, **Spring Modulith Events**, **Debezium**, **RabbitMQ Java Client**) и изолирани **JUnit 5** тестове.

---

## 1. Transactional Outbox Store & Relay Worker

Осигурява атомарен запис на бизнес промяната и изходящото събитие в една локална транзакция, последван от асинхронен `OutboxRelayWorker`, който изпраща чакащите събития към брокера с устойчивост при временни откази:

```java
package io.devlibrary.eventdriven;

import java.math.BigDecimal;
import java.time.Instant;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.UUID;

public final class TransactionalOutboxStore {

    public enum OutboxStatus { PENDING, PUBLISHED, FAILED }

    public record DomainEvent(
            String eventId,
            String aggregateId,
            String eventType,
            String topic,
            String payloadJson,
            Instant occurredAt) {}

    public static final class OutboxEntry {
        private final DomainEvent event;
        private OutboxStatus status = OutboxStatus.PENDING;
        private int attempts = 0;
        private String lastError;

        public OutboxEntry(DomainEvent event) {
            this.event = Objects.requireNonNull(event);
        }

        public DomainEvent event() { return event; }
        public OutboxStatus status() { return status; }
        public int attempts() { return attempts; }
        public String lastError() { return lastError; }
    }

    @FunctionalInterface
    public interface MessagePublisher {
        void publish(String topic, String partitionKey, DomainEvent event);
    }

    private final Map<String, String> orders = new HashMap<>();
    private final List<OutboxEntry> outbox = new ArrayList<>();
    private final Object lock = new Object();

    public DomainEvent createOrderWithOutbox(String orderId, String customerId, BigDecimal amount) {
        var event = new DomainEvent(
                UUID.randomUUID().toString(),
                orderId,
                "OrderCreated",
                "orders.events",
                String.format("{\"orderId\":\"%s\",\"customerId\":\"%s\",\"amount\":%s}", orderId, customerId, amount),
                Instant.now());

        synchronized (lock) {
            if (orders.containsKey(orderId)) {
                throw new IllegalStateException("Поръчка " + orderId + " вече съществува.");
            }
            // Атомарен запис на бизнес данните и Outbox записа в една локална транзакция
            orders.put(orderId, customerId + ":" + amount);
            outbox.add(new OutboxEntry(event));
        }
        return event;
    }

    public List<OutboxEntry> fetchPending(int batchSize) {
        synchronized (lock) {
            return outbox.stream()
                    .filter(e -> e.status == OutboxStatus.PENDING)
                    .limit(batchSize)
                    .toList();
        }
    }

    public void markPublished(String eventId) {
        synchronized (lock) {
            outbox.stream()
                    .filter(e -> e.event.eventId().equals(eventId))
                    .findFirst()
                    .ifPresent(e -> e.status = OutboxStatus.PUBLISHED);
        }
    }

    public void recordFailure(String eventId, String error, int maxAttempts) {
        synchronized (lock) {
            outbox.stream()
                    .filter(e -> e.event.eventId().equals(eventId))
                    .findFirst()
                    .ifPresent(e -> {
                        e.attempts++;
                        e.lastError = error;
                        if (e.attempts >= maxAttempts) {
                            e.status = OutboxStatus.FAILED;
                        }
                    });
        }
    }

    public static final class OutboxRelayWorker {
        private final TransactionalOutboxStore store;
        private final MessagePublisher publisher;
        private final int maxAttempts;

        public OutboxRelayWorker(TransactionalOutboxStore store, MessagePublisher publisher, int maxAttempts) {
            this.store = Objects.requireNonNull(store);
            this.publisher = Objects.requireNonNull(publisher);
            this.maxAttempts = maxAttempts;
        }

        public int runOnce(int batchSize) {
            int publishedCount = 0;
            for (OutboxEntry entry : store.fetchPending(batchSize)) {
                DomainEvent evt = entry.event();
                try {
                    publisher.publish(evt.topic(), evt.aggregateId(), evt);
                    store.markPublished(evt.eventId());
                    publishedCount++;
                } catch (RuntimeException ex) {
                    store.recordFailure(evt.eventId(), ex.getMessage(), maxAttempts);
                }
            }
            return publishedCount;
        }
    }
}
```

---

## 2. Idempotent Consumer (Inbox Pattern) & Poison Pill DLQ Router

Осигурява дедупликация по `eventId` чрез **Inbox регистър** и разграничава повредените съобщения (`NonRetryableMessageException` / **Poison Pill**) от временните грешки:

```java
package io.devlibrary.eventdriven;

import io.devlibrary.eventdriven.TransactionalOutboxStore.DomainEvent;
import java.util.HashSet;
import java.util.Objects;
import java.util.Set;
import java.util.function.Consumer;

public final class IdempotentEventConsumer {

    public static final class NonRetryableMessageException extends RuntimeException {
        public NonRetryableMessageException(String message) {
            super(message);
        }
    }

    public record DeadLetterEnvelope(
            String originalTopic,
            String partitionKey,
            DomainEvent event,
            String reason,
            int attempts) {}

    public enum ConsumeOutcome {
        PROCESSED,
        DUPLICATE_IGNORED,
        SENT_TO_DLQ
    }

    private final int maxRetries;
    private final Consumer<DeadLetterEnvelope> dlqSink;
    private final Set<String> processedIds = new HashSet<>();
    private final Object lock = new Object();

    public IdempotentEventConsumer(int maxRetries, Consumer<DeadLetterEnvelope> dlqSink) {
        this.maxRetries = maxRetries;
        this.dlqSink = Objects.requireNonNull(dlqSink);
    }

    public ConsumeOutcome consume(DomainEvent event, Consumer<DomainEvent> handler) {
        synchronized (lock) {
            if (processedIds.contains(event.eventId())) {
                return ConsumeOutcome.DUPLICATE_IGNORED;
            }
        }

        int attempts = 0;
        while (true) {
            attempts++;
            try {
                handler.accept(event);
                synchronized (lock) {
                    processedIds.add(event.eventId());
                }
                return ConsumeOutcome.PROCESSED;
            } catch (NonRetryableMessageException ex) {
                dlqSink.accept(new DeadLetterEnvelope(
                        event.topic(),
                        event.aggregateId(),
                        event,
                        "NonRetryable: " + ex.getMessage(),
                        attempts));
                return ConsumeOutcome.SENT_TO_DLQ;
            } catch (RuntimeException ex) {
                if (attempts >= maxRetries) {
                    dlqSink.accept(new DeadLetterEnvelope(
                            event.topic(),
                            event.aggregateId(),
                            event,
                            "MaxRetriesExceeded: " + ex.getMessage(),
                            attempts));
                    return ConsumeOutcome.SENT_TO_DLQ;
                }
            }
        }
    }
}
```

---

## 3. Partitioned Event Broker (Детерминирана Подредба по Ключ)

Насочва всички събития с един и същ `partitionKey` към един и същ дял чрез SHA-256 хеш, гарантирайки строга последователност на събитията за даден бизнес агрегат:

```java
package io.devlibrary.eventdriven;

import io.devlibrary.eventdriven.TransactionalOutboxStore.DomainEvent;
import io.devlibrary.eventdriven.TransactionalOutboxStore.MessagePublisher;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.ArrayList;
import java.util.List;

public final class PartitionedEventBroker implements MessagePublisher {

    private final List<List<DomainEvent>> partitions;
    private final Object lock = new Object();

    public PartitionedEventBroker(int numPartitions) {
        if (numPartitions <= 0) {
            throw new IllegalArgumentException("Броят дялове трябва да е > 0.");
        }
        this.partitions = new ArrayList<>(numPartitions);
        for (int i = 0; i < numPartitions; i++) {
            this.partitions.add(new ArrayList<>());
        }
    }

    public int resolvePartition(String partitionKey) {
        try {
            MessageDigest md = MessageDigest.getInstance("SHA-256");
            byte[] hash = md.digest(partitionKey.getBytes(StandardCharsets.UTF_8));
            long unsigned = ByteBuffer.wrap(hash, 0, 8).getLong();
            return (int) Long.remainderUnsigned(unsigned, partitions.size());
        } catch (NoSuchAlgorithmException e) {
            throw new IllegalStateException("SHA-256 не е наличен.", e);
        }
    }

    @Override
    public void publish(String topic, String partitionKey, DomainEvent event) {
        int partitionId = resolvePartition(partitionKey);
        synchronized (lock) {
            partitions.get(partitionId).add(event);
        }
    }

    public List<DomainEvent> readPartition(int partitionId) {
        synchronized (lock) {
            return List.copyOf(partitions.get(partitionId));
        }
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **Spring Kafka (`spring-kafka`):** Официалната интеграция на Apache Kafka в Spring екосистемата с декларативни `@KafkaListener`, вградени `DefaultErrorHandler` / `DeadLetterPublishingRecoverer` за автоматичен DLQ и поддръжка на `KafkaTransactionManager` / `enable.idempotence=true`.
* **Spring Modulith Events:** Предоставя вграден **Transactional Outbox** (`EventPublicationRegistry` върху JDBC/JPA) директно в Spring Boot, гарантирайки автоматично преизпращане на незавършени домейн събития след рестарт.
* **Debezium (Change Data Capture):** Индустриалният стандарт за CDC върху PostgreSQL, MySQL и SQL Server, който чете директно Transaction Log-а (WAL) и публикува промените от Outbox таблицата към Apache Kafka без polling натоварване.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package io.devlibrary.eventdriven;

import static org.junit.jupiter.api.Assertions.*;

import io.devlibrary.eventdriven.IdempotentEventConsumer.ConsumeOutcome;
import io.devlibrary.eventdriven.IdempotentEventConsumer.DeadLetterEnvelope;
import io.devlibrary.eventdriven.IdempotentEventConsumer.NonRetryableMessageException;
import io.devlibrary.eventdriven.TransactionalOutboxStore.DomainEvent;
import io.devlibrary.eventdriven.TransactionalOutboxStore.OutboxRelayWorker;
import java.math.BigDecimal;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.concurrent.atomic.AtomicBoolean;
import java.util.concurrent.atomic.AtomicInteger;
import org.junit.jupiter.api.Test;

final class EventDrivenPatternsTest {

    @Test
    void transactionalOutboxAndRelayRecoverFromBrokerOutage() {
        var store = new TransactionalOutboxStore();
        var broker = new PartitionedEventBroker(4);
        var shouldFail = new AtomicBoolean(true);

        var relay = new OutboxRelayWorker(store, (topic, key, evt) -> {
            if (shouldFail.get()) {
                throw new RuntimeException("Kafka broker временно недостъпен");
            }
            broker.publish(topic, key, evt);
        }, 3);

        DomainEvent event = store.createOrderWithOutbox("ord-4001", "cust-44", new BigDecimal("499.90"));

        // 1. Брокерът пада -> записът остава PENDING в Outbox
        assertEquals(0, relay.runOnce(50));
        assertEquals(1, store.fetchPending(50).size());

        // 2. Брокерът се възстановява -> Relay публикува събитието
        shouldFail.set(false);
        assertEquals(1, relay.runOnce(50));
        assertTrue(store.fetchPending(50).isEmpty());

        int partitionId = broker.resolvePartition("ord-4001");
        assertEquals(List.of(event.eventId()),
                broker.readPartition(partitionId).stream().map(DomainEvent::eventId).toList());
    }

    @Test
    void idempotentConsumerIgnoresDuplicatesAndRoutesPoisonPillsToDlq() {
        List<DeadLetterEnvelope> dlq = new ArrayList<>();
        var consumer = new IdempotentEventConsumer(3, dlq::add);
        List<String> processed = new ArrayList<>();

        var validEvent = new DomainEvent(
                "evt-java-1", "ord-30", "OrderPaid", "orders.events", "{\"orderId\":\"ord-30\"}", Instant.now());

        // Двойна доставка -> обработва се точно веднъж
        assertEquals(ConsumeOutcome.PROCESSED, consumer.consume(validEvent, e -> processed.add(e.aggregateId())));
        assertEquals(ConsumeOutcome.DUPLICATE_IGNORED, consumer.consume(validEvent, e -> processed.add(e.aggregateId())));
        assertEquals(List.of("ord-30"), processed);

        // Poison Pill -> веднага в DLQ с 1 опит
        var poisonEvent = new DomainEvent(
                "evt-java-bad", "ord-99", "OrderPaid", "orders.events", "{\"invalid\":true}", Instant.now());
        var attempts = new AtomicInteger(0);

        ConsumeOutcome outcome = consumer.consume(poisonEvent, e -> {
            attempts.incrementAndGet();
            throw new NonRetryableMessageException("Невалидна схема на събитието");
        });

        assertEquals(ConsumeOutcome.SENT_TO_DLQ, outcome);
        assertEquals(1, attempts.get());
        assertEquals(1, dlq.size());
        assertEquals("evt-java-bad", dlq.getFirst().event().eventId());
    }
}
```

---

[⬅️ Предишна](12-03-Event-Driven-Architecture-And-Messaging-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](13-00-Data-Storage-And-Consistency-Patterns.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
