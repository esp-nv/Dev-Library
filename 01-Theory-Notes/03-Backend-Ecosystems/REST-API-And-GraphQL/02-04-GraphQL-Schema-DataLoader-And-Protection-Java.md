[⬅️ Предишна](02-03-GraphQL-Schema-DataLoader-And-Protection-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-05-GraphQL-Schema-DataLoader-And-Protection-PHP-Laravel.md)

---

# ☕ 02-04. GraphQL Schema, Resolvers, Batching (DataLoader) & Query Protection — Java

**Резюме:** Продукционна имплементация на ключовите GraphQL механизми в **Java 21+**. Покрива асинхронен **`AsyncDataLoader<K, V>`** с `CompletableFuture`, `ScheduledExecutorService` micro-window coalescing и per-request кеширане за елиминиране на **проблема N+1**, **Query Depth & Complexity Guard (`QueryProtectionGuard`)**, интеграция със **Spring for GraphQL (`@BatchMapping`)** и изолирани **`JUnit 5`** тестове.

---

## 1. Асинхронен Batching `DataLoader` (`CompletableFuture`)

Обединява паралелните `load(key)` заявки в общ пакет чрез кратко micro-window, изпълнява еднократно `batchLoadFn(keys)` и разпределя резултатите към съответните `CompletableFuture<V>` задачи:

```java
package com.devlibrary.graphql;

import java.time.Duration;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.locks.ReentrantLock;
import java.util.function.Function;

public final class DataLoaderException extends RuntimeException {
    public DataLoaderException(String message) {
        super(message);
    }
}

public final class AsyncDataLoader<K, V> implements AutoCloseable {

    private record BatchItem<K, V>(K key, CompletableFuture<V> future) {}

    private final Function<List<K>, CompletableFuture<List<V>>> batchLoadFn;
    private final int maxBatchSize;
    private final long coalesceMillis;
    private final ScheduledExecutorService scheduler;
    private final Map<K, CompletableFuture<V>> cache = new HashMap<>();
    private final List<BatchItem<K, V>> queue = new ArrayList<>();
    private final ReentrantLock lock = new ReentrantLock();
    private boolean dispatchScheduled = false;

    public AsyncDataLoader(
            Function<List<K>, CompletableFuture<List<V>>> batchLoadFn,
            int maxBatchSize,
            Duration coalesceWindow
    ) {
        if (maxBatchSize <= 0) {
            throw new IllegalArgumentException("maxBatchSize трябва да бъде положително число.");
        }
        this.batchLoadFn = Objects.requireNonNull(batchLoadFn);
        this.maxBatchSize = maxBatchSize;
        this.coalesceMillis = coalesceWindow != null ? Math.max(0L, coalesceWindow.toMillis()) : 2L;
        this.scheduler = Executors.newSingleThreadScheduledExecutor(r -> {
            Thread t = new Thread(r, "graphql-dataloader-scheduler");
            t.setDaemon(true);
            return t;
        });
    }

    public CompletableFuture<V> load(K key) {
        Objects.requireNonNull(key, "Ключът за DataLoader не може да бъде null.");

        lock.lock();
        try {
            CompletableFuture<V> cached = cache.get(key);
            if (cached != null) {
                return cached;
            }

            CompletableFuture<V> future = new CompletableFuture<>();
            cache.put(key, future);
            queue.add(new BatchItem<>(key, future));

            if (!dispatchScheduled) {
                dispatchScheduled = true;
                scheduler.schedule(this::dispatch, coalesceMillis, TimeUnit.MILLISECONDS);
            }

            return future;
        } finally {
            lock.unlock();
        }
    }

    public void clear(K key) {
        lock.lock();
        try {
            if (key == null) {
                cache.clear();
            } else {
                cache.remove(key);
            }
        } finally {
            lock.unlock();
        }
    }

    private void dispatch() {
        List<BatchItem<K, V>> batch;
        lock.lock();
        try {
            dispatchScheduled = false;
            if (queue.isEmpty()) {
                return;
            }
            batch = new ArrayList<>(queue);
            queue.clear();
        } finally {
            lock.unlock();
        }

        for (int offset = 0; offset < batch.size(); offset += maxBatchSize) {
            int end = Math.min(batch.size(), offset + maxBatchSize);
            List<BatchItem<K, V>> chunk = batch.subList(offset, end);
            executeChunk(chunk);
        }
    }

    private void executeChunk(List<BatchItem<K, V>> chunk) {
        List<K> keys = chunk.stream().map(BatchItem::key).toList();
        try {
            batchLoadFn.apply(keys).whenComplete((values, throwable) -> {
                if (throwable != null) {
                    failChunk(chunk, throwable);
                    return;
                }
                if (values == null || values.size() != keys.size()) {
                    failChunk(chunk, new DataLoaderException(
                            "batchLoadFn върна " + (values == null ? 0 : values.size()) +
                            " елемента за " + keys.size() + " ключа."
                    ));
                    return;
                }
                for (int i = 0; i < chunk.size(); i++) {
                    chunk.get(i).future().complete(values.get(i));
                }
            });
        } catch (Throwable ex) {
            failChunk(chunk, ex);
        }
    }

    private void failChunk(List<BatchItem<K, V>> chunk, Throwable error) {
        lock.lock();
        try {
            for (BatchItem<K, V> item : chunk) {
                cache.remove(item.key());
            }
        } finally {
            lock.unlock();
        }
        for (BatchItem<K, V> item : chunk) {
            item.future().completeExceptionally(error);
        }
    }

    @Override
    public void close() {
        scheduler.shutdownNow();
    }
}
```

---

## 2. Защита от Дълбоки и Сложни Заявки (`QueryProtectionGuard`)

Обхожда селекционното дърво на GraphQL заявката **преди** изпълнение на резолвърите и отхвърля заявки, надвишаващи максималната дълбочина (`maxDepth`) или ценовия бюджет (`maxComplexity`):

```java
package com.devlibrary.graphql;

import java.util.List;
import java.util.Map;

public final class QueryProtectionGuard {

    public record SelectionNode(
            String name,
            Map<String, Object> arguments,
            List<SelectionNode> children
    ) {
        public SelectionNode(String name) {
            this(name, Map.of(), List.of());
        }

        public SelectionNode(String name, List<SelectionNode> children) {
            this(name, Map.of(), children);
        }
    }

    public record ValidationMetrics(int depth, int complexity) {}

    public static final class GraphQLSecurityException extends RuntimeException {
        private final String code;

        public GraphQLSecurityException(String code, String message) {
            super(message);
            this.code = code;
        }

        public String getCode() {
            return code;
        }
    }

    private final int maxDepth;
    private final int maxComplexity;
    private final Map<String, Integer> fieldWeights;
    private final Map<String, String> listMultipliers;

    public QueryProtectionGuard(
            int maxDepth,
            int maxComplexity,
            Map<String, Integer> fieldWeights,
            Map<String, String> listMultipliers
    ) {
        this.maxDepth = maxDepth;
        this.maxComplexity = maxComplexity;
        this.fieldWeights = fieldWeights != null ? fieldWeights : Map.of();
        this.listMultipliers = listMultipliers != null ? listMultipliers : Map.of();
    }

    public ValidationMetrics validate(List<SelectionNode> roots) {
        int maxSeenDepth = 0;
        int totalCost = 0;

        for (SelectionNode root : roots) {
            ValidationMetrics m = inspect(root, 1);
            maxSeenDepth = Math.max(maxSeenDepth, m.depth());
            totalCost += m.complexity();
        }

        if (maxSeenDepth > maxDepth) {
            throw new GraphQLSecurityException(
                    "QUERY_MAX_DEPTH_EXCEEDED",
                    "Дълбочината на заявката (" + maxSeenDepth + ") надвишава лимита (" + maxDepth + ")."
            );
        }

        if (totalCost > maxComplexity) {
            throw new GraphQLSecurityException(
                    "QUERY_MAX_COMPLEXITY_EXCEEDED",
                    "Сложността на заявката (" + totalCost + ") надвишава бюджета (" + maxComplexity + ")."
            );
        }

        return new ValidationMetrics(maxSeenDepth, totalCost);
    }

    private ValidationMetrics inspect(SelectionNode node, int currentDepth) {
        int baseWeight = fieldWeights.getOrDefault(node.name(), 1);
        int multiplier = 1;

        String argName = listMultipliers.get(node.name());
        if (argName != null && node.arguments() != null && node.arguments().containsKey(argName)) {
            Object raw = node.arguments().get(argName);
            if (raw instanceof Number num && num.intValue() > 0) {
                multiplier = num.intValue();
            }
        }

        List<SelectionNode> children = node.children();
        if (children == null || children.isEmpty()) {
            return new ValidationMetrics(currentDepth, baseWeight);
        }

        int deepestBranch = currentDepth;
        int childrenCost = 0;

        for (SelectionNode child : children) {
            ValidationMetrics childMetrics = inspect(child, currentDepth + 1);
            deepestBranch = Math.max(deepestBranch, childMetrics.depth());
            childrenCost += childMetrics.complexity();
        }

        int nodeCost = baseWeight + (multiplier * childrenCost);
        return new ValidationMetrics(deepestBranch, nodeCost);
    }
}
```

## 3. Продукционна Интеграция със Spring for GraphQL

В **Spring Boot 3+ / Spring for GraphQL** анотацията `@BatchMapping` автоматично регистрира и управлява per-request `DataLoader` чрез `BatchLoaderRegistry`, а `MaxQueryDepthInstrumentation` и `MaxQueryComplexityInstrumentation` (от `graphql-java`) защитават endpoint-а:

```java
// Примерен скелет за Spring for GraphQL (spring-boot-starter-graphql)
package com.devlibrary.graphql.web;

import graphql.analysis.MaxQueryComplexityInstrumentation;
import graphql.analysis.MaxQueryDepthInstrumentation;
import graphql.execution.instrumentation.Instrumentation;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.graphql.data.method.annotation.BatchMapping;
import org.springframework.graphql.data.method.annotation.QueryMapping;
import org.springframework.stereotype.Controller;

import java.math.BigDecimal;
import java.util.List;
import java.util.Map;
import java.util.stream.Collectors;

@Controller
public class OrderGraphQLController {

    public record Customer(String id, String email, String fullName) {}
    public record Order(String id, String customerId, BigDecimal totalAmount, String currency) {}

    @QueryMapping
    public List<Order> orders() {
        return List.of(
                new Order("ord-1", "cust-10", new BigDecimal("49.90"), "EUR"),
                new Order("ord-2", "cust-20", new BigDecimal("89.00"), "EUR"),
                new Order("ord-3", "cust-10", new BigDecimal("15.50"), "EUR")
        );
    }

    // Решава проблема N+1 автоматично: извиква се веднъж за всички поръчки в заявката
    @BatchMapping(typeName = "Order", field = "customer")
    public Map<Order, Customer> customers(List<Order> orders) {
        List<String> customerIds = orders.stream().map(Order::customerId).distinct().toList();
        // Единствена заявка към БД: SELECT * FROM customers WHERE id IN (:customerIds)
        Map<String, Customer> byId = customerIds.stream()
                .collect(Collectors.toMap(
                        id -> id,
                        id -> new Customer(id, id + "@example.com", "Client " + id)
                ));

        return orders.stream()
                .collect(Collectors.toMap(order -> order, order -> byId.get(order.customerId())));
    }
}

@Configuration
class GraphQLSecurityConfig {

    @Bean
    public Instrumentation maxDepthInstrumentation() {
        return new MaxQueryDepthInstrumentation(6);
    }

    @Bean
    public Instrumentation maxComplexityInstrumentation() {
        return new MaxQueryComplexityInstrumentation(1000);
    }
}
```

---

## 4. Unit Тестове (`JUnit 5`)

```java
package com.devlibrary.graphql;

import org.junit.jupiter.api.Test;

import java.time.Duration;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.concurrent.CompletableFuture;

import static org.junit.jupiter.api.Assertions.*;

class GraphQLPrimitivesTest {

    @Test
    void asyncDataLoaderBatchesConcurrentCallsAndCachesPerRequest() throws Exception {
        List<List<String>> batchCalls = new ArrayList<>();

        try (var loader = new AsyncDataLoader<String, String>(
                keys -> {
                    batchCalls.add(keys);
                    Map<String, String> db = Map.of(
                            "c1", "Иван Петров",
                            "c2", "Мария Георгиева"
                    );
                    List<String> results = keys.stream().map(db::get).toList();
                    return CompletableFuture.completedFuture(results);
                },
                50,
                Duration.ofMillis(5)
        )) {
            // 4 паралелни заявки (2 уникални + 1 дубликат + 1 липсващ) -> 1 batch извикване с 3 ключа
            var f1 = loader.load("c1");
            var f2 = loader.load("c2");
            var f3 = loader.load("c1");
            var f4 = loader.load("missing");

            CompletableFuture.allOf(f1, f2, f3, f4).join();

            assertEquals(1, batchCalls.size());
            assertEquals(List.of("c1", "c2", "missing"), batchCalls.getFirst());
            assertEquals("Иван Петров", f1.get());
            assertEquals("Мария Георгиева", f2.get());
            assertEquals("Иван Петров", f3.get());
            assertNull(f4.get());
        }
    }

    @Test
    void queryProtectionGuardRejectsExcessiveDepthAndComplexity() {
        var guard = new QueryProtectionGuard(
                3,
                50,
                Map.of("orders", 5, "customer", 2),
                Map.of("orders", "first")
        );

        // 1. Валидна заявка: дълбочина 3, цена = 5 + 5 * (1 + (2 + 1)) = 25 <= 50
        var validTree = List.of(
                new QueryProtectionGuard.SelectionNode(
                        "orders",
                        Map.of("first", 5),
                        List.of(
                                new QueryProtectionGuard.SelectionNode("id"),
                                new QueryProtectionGuard.SelectionNode(
                                        "customer",
                                        List.of(new QueryProtectionGuard.SelectionNode("email"))
                                )
                        )
                )
        );

        var metrics = guard.validate(validTree);
        assertEquals(3, metrics.depth());
        assertEquals(25, metrics.complexity());

        // 2. Превишена дълбочина (4 > 3)
        var tooDeep = List.of(
                new QueryProtectionGuard.SelectionNode(
                        "orders",
                        List.of(new QueryProtectionGuard.SelectionNode(
                                "customer",
                                List.of(new QueryProtectionGuard.SelectionNode(
                                        "orders",
                                        List.of(new QueryProtectionGuard.SelectionNode("id"))
                                ))
                        ))
                )
        );

        var depthEx = assertThrows(
                QueryProtectionGuard.GraphQLSecurityException.class,
                () -> guard.validate(tooDeep)
        );
        assertEquals("QUERY_MAX_DEPTH_EXCEEDED", depthEx.getCode());

        // 3. Превишена сложност: orders(first: 40) -> 5 + 40 * (1 + 2) = 125 > 50
        var tooExpensive = List.of(
                new QueryProtectionGuard.SelectionNode(
                        "orders",
                        Map.of("first", 40),
                        List.of(
                                new QueryProtectionGuard.SelectionNode("id"),
                                new QueryProtectionGuard.SelectionNode("customer")
                        )
                )
        );

        var costEx = assertThrows(
                QueryProtectionGuard.GraphQLSecurityException.class,
                () -> guard.validate(tooExpensive)
        );
        assertEquals("QUERY_MAX_COMPLEXITY_EXCEEDED", costEx.getCode());
    }
}
```

---

[⬅️ Предишна](02-03-GraphQL-Schema-DataLoader-And-Protection-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-05-GraphQL-Schema-DataLoader-And-Protection-PHP-Laravel.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
