[⬅️ Предишна](05-03-Resilience-And-Distributed-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-00-API-Gateway-And-Service-Mesh.md)

---

# ☕ 05-04. Resilience & Distributed Patterns — Java (21+)

**Резюме:** Продукционна имплементация на шаблоните за устойчивост и разпределени системи в **Java 21+**. Покрива **Retry с Exponential Backoff & Full Jitter**, потокобезопасен **Circuit Breaker State Machine** (`CLOSED`, `OPEN`, `HALF_OPEN`) с инжектиран `java.time.Clock` за детерминистични тестове, **Idempotent Payment Processor**, **Transactional Outbox Pattern + Relay Worker**, популярните Java библиотеки (**Resilience4j**, **Spring Modulith**, **Debezium**) и изолирани **JUnit 5** тестове.

---

## 1. Retry с Exponential Backoff & Full Jitter

Универсален изпълнител, който повтаря операцията **само при временни грешки** (`TransientException`), изчислява експоненциално нарастващо забавяне и добавя случайност (**Full Jitter** чрез `ThreadLocalRandom`), за да предотврати синхронизирано претоварване (*Thundering Herd*):

```java
package com.devlibrary.resilience;

import java.time.Duration;
import java.util.concurrent.Callable;
import java.util.concurrent.ThreadLocalRandom;

public final class TransientException extends RuntimeException {
    public TransientException(String message) {
        super(message);
    }

    public TransientException(String message, Throwable cause) {
        super(message, cause);
    }
}

public final class ResilienceRetry {

    private ResilienceRetry() {}

    public static <T> T executeWithJitter(
            Callable<T> operation,
            int maxAttempts,
            Duration baseDelay,
            Duration maxDelay) throws Exception {

        int attempt = 0;
        while (true) {
            try {
                return operation.call();
            } catch (TransientException ex) {
                attempt++;
                if (attempt >= maxAttempts) {
                    throw ex;
                }

                long expMillis = Math.min(
                        maxDelay.toMillis(),
                        (long) (baseDelay.toMillis() * Math.pow(2, attempt - 1))
                );

                // Full Jitter: random(0, expMillis)
                long sleepMillis = expMillis > 0
                        ? ThreadLocalRandom.current().nextLong(expMillis + 1)
                        : 0L;

                Thread.sleep(sleepMillis);
            }
        }
    }
}
```

---

## 2. Thread-Safe Circuit Breaker State Machine

Потокобезопасна имплементация на **Circuit Breaker**, използваща `java.time.Clock` (позволява лесно тестване на прехода `OPEN` -> `HALF_OPEN` без реално изчакване):

```java
package com.devlibrary.resilience;

import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.util.concurrent.Callable;

public enum CircuitState {
    CLOSED,
    OPEN,
    HALF_OPEN
}

public final class CircuitOpenException extends RuntimeException {
    public CircuitOpenException(String message) {
        super(message);
    }
}

public final class CircuitBreaker {

    private final int failureThreshold;
    private final Duration recoveryTimeout;
    private final Clock clock;

    private CircuitState state = CircuitState.CLOSED;
    private int failureCount = 0;
    private Instant openedAt = null;

    public CircuitBreaker(int failureThreshold, Duration recoveryTimeout, Clock clock) {
        this.failureThreshold = failureThreshold;
        this.recoveryTimeout = recoveryTimeout;
        this.clock = clock;
    }

    public synchronized CircuitState getState() {
        if (state == CircuitState.OPEN && openedAt != null) {
            Duration elapsed = Duration.between(openedAt, Instant.now(clock));
            if (elapsed.compareTo(recoveryTimeout) >= 0) {
                state = CircuitState.HALF_OPEN;
            }
        }
        return state;
    }

    public <T> T execute(Callable<T> action) throws Exception {
        if (getState() == CircuitState.OPEN) {
            throw new CircuitOpenException("Circuit Breaker е OPEN. Заявката е блокирана мигновено.");
        }

        try {
            T result = action.call();
            onSuccess();
            return result;
        } catch (Exception ex) {
            onFailure();
            throw ex;
        }
    }

    private synchronized void onSuccess() {
        failureCount = 0;
        state = CircuitState.CLOSED;
        openedAt = null;
    }

    private synchronized void onFailure() {
        failureCount++;
        if (state == CircuitState.HALF_OPEN || failureCount >= failureThreshold) {
            state = CircuitState.OPEN;
            openedAt = Instant.now(clock);
        }
    }
}
```

---

## 3. Idempotency Key Handler (Защита от дублирани плащания)

Използва `ConcurrentHashMap.computeIfAbsent`, за да гарантира, че повторна заявка със същия `Idempotency-Key` връща директно резултата от първото изпълнение, без да таксува клиента втори път:

```java
package com.devlibrary.resilience;

import java.math.BigDecimal;
import java.util.concurrent.ConcurrentHashMap;
import java.util.function.BiFunction;

public record PaymentResponse(String transactionId, String status, BigDecimal amount) {}

public final class IdempotentPaymentProcessor {

    private final BiFunction<String, BigDecimal, String> chargeGateway;
    private final ConcurrentHashMap<String, PaymentResponse> processedKeys = new ConcurrentHashMap<>();

    public IdempotentPaymentProcessor(BiFunction<String, BigDecimal, String> chargeGateway) {
        this.chargeGateway = chargeGateway;
    }

    public PaymentResponse processPayment(String idempotencyKey, String orderId, BigDecimal amount) {
        return processedKeys.computeIfAbsent(idempotencyKey, key -> {
            String txId = chargeGateway.apply(orderId, amount);
            return new PaymentResponse(txId, "CAPTURED", amount);
        });
    }
}
```

---

## 4. Transactional Outbox Pattern + Relay Worker

Решава **Dual-Write проблема**, като записва поръчката и Outbox съобщението в рамките на една локална транзакция, а фонов worker ги изпраща към Message Broker (Kafka / RabbitMQ / SQS):

```java
package com.devlibrary.resilience;

import java.math.BigDecimal;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.UUID;
import java.util.concurrent.ConcurrentHashMap;

public final class OutboxMessage {
    private final UUID id;
    private final String eventType;
    private final String payload;
    private final Instant createdAt;
    private boolean published;

    public OutboxMessage(String eventType, String payload) {
        this.id = UUID.randomUUID();
        this.eventType = eventType;
        this.payload = payload;
        this.createdAt = Instant.now();
        this.published = false;
    }

    public UUID getId() { return id; }
    public String getEventType() { return eventType; }
    public String getPayload() { return payload; }
    public Instant getCreatedAt() { return createdAt; }
    public boolean isPublished() { return published; }
    public void markPublished() { this.published = true; }
}

public record OrderRecord(String orderId, BigDecimal total, String status) {}

public final class InMemoryTransactionalStore {
    private final Map<String, OrderRecord> orders = new ConcurrentHashMap<>();
    private final List<OutboxMessage> outbox = new ArrayList<>();

    public synchronized void createOrderWithOutbox(String orderId, BigDecimal total) {
        // В Spring Boot двата записа се обгръщат с @Transactional
        orders.put(orderId, new OrderRecord(orderId, total, "CREATED"));
        String jsonPayload = "{\"orderId\":\"" + orderId + "\",\"total\":" + total + "}";
        outbox.add(new OutboxMessage("OrderCreated", jsonPayload));
    }

    public synchronized List<OutboxMessage> getPendingMessages() {
        return outbox.stream().filter(msg -> !msg.isPublished()).toList();
    }
}

@FunctionalInterface
public interface BrokerPublisher {
    void publish(UUID messageId, String eventType, String payload);
}

public final class OutboxRelayWorker {
    private final InMemoryTransactionalStore store;
    private final BrokerPublisher publisher;

    public OutboxRelayWorker(InMemoryTransactionalStore store, BrokerPublisher publisher) {
        this.store = store;
        this.publisher = publisher;
    }

    public int publishPending() {
        int sentCount = 0;
        for (OutboxMessage message : store.getPendingMessages()) {
            publisher.publish(message.getId(), message.getEventType(), message.getPayload());
            message.markPublished();
            sentCount++;
        }
        return sentCount;
    }
}
```

---

## 5. Продукционни Java Инструменти и Unit Тестове (`JUnit 5`)

### Популярни библиотеки в Java / Spring екосистемата:
* **Resilience4j:** Водещата лека библиотека за Java 17/21+ (наследник на Netflix Hystrix), предлагаща модули за `Retry`, `CircuitBreaker`, `RateLimiter`, `Bulkhead` и `TimeLimiter` с пълна интеграция в Spring Boot 3 и Micrometer.
* **Spring Modulith (Event Publication Registry):** Осигурява вграден Transactional Outbox върху JDBC, JPA или MongoDB с автоматично преизпращане на незавършени събития.
* **Debezium (CDC — Change Data Capture):** Чете директно Transaction Log-а на PostgreSQL/MySQL и публикува записите от таблицата `outbox` в Apache Kafka без нужда от Polling Worker.

### Unit Тестове (`JUnit 5`):

```java
package com.devlibrary.resilience;

import org.junit.jupiter.api.Test;

import java.math.BigDecimal;
import java.time.Clock;
import java.time.Duration;
import java.time.Instant;
import java.time.ZoneId;
import java.time.ZoneOffset;
import java.util.ArrayList;
import java.util.List;
import java.util.UUID;
import java.util.concurrent.atomic.AtomicInteger;

import static org.junit.jupiter.api.Assertions.*;

class ResiliencePatternsTest {

    static final class MutableClock extends Clock {
        private Instant current;

        MutableClock(Instant initial) {
            this.current = initial;
        }

        void advance(Duration duration) {
            this.current = this.current.plus(duration);
        }

        @Override
        public ZoneId getZone() { return ZoneOffset.UTC; }

        @Override
        public Clock withZone(ZoneId zone) { return this; }

        @Override
        public Instant instant() { return current; }
    }

    @Test
    void circuitBreakerTransitionsClosedOpenHalfOpenClosed() throws Exception {
        MutableClock clock = new MutableClock(Instant.parse("2026-01-01T12:00:00Z"));
        CircuitBreaker cb = new CircuitBreaker(2, Duration.ofSeconds(30), clock);

        // 1-ва и 2-ра грешка -> отварят веригата
        assertThrows(TransientException.class, () -> cb.execute(() -> {
            throw new TransientException("Downstream 503");
        }));
        assertEquals(CircuitState.CLOSED, cb.getState());

        assertThrows(TransientException.class, () -> cb.execute(() -> {
            throw new TransientException("Downstream 503");
        }));
        assertEquals(CircuitState.OPEN, cb.getState());

        // Докато е OPEN -> Fail Fast без да вика операцията
        assertThrows(CircuitOpenException.class, () -> cb.execute(() -> "Should not run"));

        // След 30 секунди -> HALF_OPEN -> при успех се затваря
        clock.advance(Duration.ofSeconds(30));
        assertEquals(CircuitState.HALF_OPEN, cb.getState());

        String response = cb.execute(() -> "OK");
        assertEquals("OK", response);
        assertEquals(CircuitState.CLOSED, cb.getState());
    }

    @Test
    void idempotentPaymentProcessorPreventsDuplicateCharge() {
        AtomicInteger gatewayCalls = new AtomicInteger(0);
        IdempotentPaymentProcessor processor = new IdempotentPaymentProcessor(
                (orderId, amount) -> "TX-" + gatewayCalls.incrementAndGet()
        );

        PaymentResponse first = processor.processPayment("idem-key-42", "ORD-1", new BigDecimal("75.00"));
        PaymentResponse second = processor.processPayment("idem-key-42", "ORD-1", new BigDecimal("75.00"));

        assertEquals(1, gatewayCalls.get());
        assertEquals(first, second);
        assertEquals("TX-1", second.transactionId());
    }

    @Test
    void outboxRelayWorkerPublishesPendingMessagesOnce() {
        InMemoryTransactionalStore store = new InMemoryTransactionalStore();
        List<String> publishedEvents = new ArrayList<>();

        store.createOrderWithOutbox("ORD-99", new BigDecimal("499.99"));

        OutboxRelayWorker relay = new OutboxRelayWorker(
                store,
                (UUID id, String eventType, String payload) -> publishedEvents.add(eventType)
        );

        assertEquals(1, relay.publishPending());
        assertEquals(0, relay.publishPending());
        assertEquals(1, publishedEvents.size());
        assertEquals("OrderCreated", publishedEvents.get(0));
    }
}
```

---

[⬅️ Предишна](05-03-Resilience-And-Distributed-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](06-00-API-Gateway-And-Service-Mesh.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

