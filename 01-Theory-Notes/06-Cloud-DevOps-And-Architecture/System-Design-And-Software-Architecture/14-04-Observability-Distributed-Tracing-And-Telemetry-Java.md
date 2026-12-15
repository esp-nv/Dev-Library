[⬅️ Предишна](14-03-Observability-Distributed-Tracing-And-Telemetry-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 14-04. Observability, Distributed Tracing & Telemetry — Java

**Резюме:** Продукционна имплементация на ключовите шаблони за наблюдаемост и разпределено проследяване в **Java 21+**. Покрива **W3C Trace Context Parser & Propagator** (`traceparent` валидация, генериране и предаване на контекст през `ThreadLocal<T>`, напълно съвместим и с Project Loom Virtual Threads), **Distributed Tracer & Structured Log Correlator** (йерархични Spans чрез `AutoCloseable` с автоматично инжектиране на `trace_id` и `span_id`), **RED Metrics & Percentile Histogram Calculator (`p50`, `p95`, `p99`)**, **SLO & Error Budget Burn-Rate Evaluator**, продукционни JVM инструменти (**OpenTelemetry Java Agent**, **Micrometer Observation API**, **SLF4J MDC + Logback**) и изолирани **JUnit 5** тестове.

---

## 1. W3C Trace Context Parser & Distributed Tracer (`AutoCloseable` + `ThreadLocal`)

В Java 21+ `AutoCloseable` в комбинация с `try-with-resources` гарантира безопасното затваряне на всеки `SpanScope` и възстановяването на родителския контекст в `ThreadLocal` дори при хвърлено изключение:

```java
package com.devlibrary.architecture.observability;

import java.security.SecureRandom;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HexFormat;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Queue;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.ConcurrentLinkedQueue;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

public record TraceContext(
        String traceId,
        String spanId,
        String traceFlags,
        String version
) {
    private static final Pattern TRACEPARENT_PATTERN = Pattern.compile(
            "^(?<version>[0-9a-f]{2})-(?<traceId>[0-9a-f]{32})-(?<spanId>[0-9a-f]{16})-(?<flags>[0-9a-f]{2})$"
    );

    public TraceContext(String traceId, String spanId, String traceFlags) {
        this(traceId, spanId, traceFlags, "00");
    }

    public boolean isSampled() {
        return (Integer.parseInt(traceFlags, 16) & 0x01) == 0x01;
    }

    public String toTraceparent() {
        return version + "-" + traceId + "-" + spanId + "-" + traceFlags;
    }

    public static TraceContext fromTraceparent(String headerValue) {
        if (headerValue == null || headerValue.isBlank()) {
            throw new IllegalArgumentException("W3C traceparent хедърът не може да е празен.");
        }

        String normalized = headerValue.trim().toLowerCase(Locale.ROOT);
        Matcher matcher = TRACEPARENT_PATTERN.matcher(normalized);
        if (!matcher.matches()) {
            throw new IllegalArgumentException("Невалиден W3C traceparent формат: '" + headerValue + "'.");
        }

        String version = matcher.group("version");
        if ("ff".equals(version)) {
            throw new IllegalArgumentException("Невалидна версия 'ff' в W3C traceparent.");
        }

        String traceId = matcher.group("traceId");
        String spanId = matcher.group("spanId");
        if ("0".repeat(32).equals(traceId) || "0".repeat(16).equals(spanId)) {
            throw new IllegalArgumentException("traceId и spanId не могат да бъдат изцяло нули.");
        }

        return new TraceContext(traceId, spanId, matcher.group("flags"), version);
    }
}

final class SpanScope implements AutoCloseable {
    private final String serviceName;
    private final String operationName;
    private final String traceId;
    private final String spanId;
    private final String parentSpanId;
    private final long startNanos;
    private final java.util.function.Consumer<SpanScope> onComplete;
    private final Map<String, Object> attributes = new ConcurrentHashMap<>();

    private String status = "OK";
    private double durationMs;
    private boolean closed;

    SpanScope(
            String serviceName,
            String operationName,
            String traceId,
            String spanId,
            String parentSpanId,
            java.util.function.Consumer<SpanScope> onComplete
    ) {
        this.serviceName = serviceName;
        this.operationName = operationName;
        this.traceId = traceId;
        this.spanId = spanId;
        this.parentSpanId = parentSpanId;
        this.onComplete = onComplete;
        this.startNanos = System.nanoTime();
    }

    public String serviceName() { return serviceName; }
    public String operationName() { return operationName; }
    public String traceId() { return traceId; }
    public String spanId() { return spanId; }
    public String parentSpanId() { return parentSpanId; }
    public String status() { return status; }
    public double durationMs() { return durationMs; }
    public Map<String, Object> attributes() { return attributes; }

    public void recordException(Throwable ex) {
        this.status = "ERROR";
        this.attributes.put("error.type", ex.getClass().getSimpleName());
        this.attributes.put("error.message", ex.getMessage());
    }

    @Override
    public void close() {
        if (closed) return;
        closed = true;
        this.durationMs = (System.nanoTime() - startNanos) / 1_000_000.0;
        onComplete.accept(this);
    }
}

final class DistributedTracer {
    private static final ThreadLocal<TraceContext> CURRENT_CONTEXT = new ThreadLocal<>();
    private static final SecureRandom SECURE_RANDOM = new SecureRandom();
    private static final HexFormat HEX = HexFormat.of();

    private final String serviceName;
    private final Queue<SpanScope> completedSpans = new ConcurrentLinkedQueue<>();

    public DistributedTracer(String serviceName) {
        this.serviceName = serviceName;
    }

    public List<SpanScope> completedSpans() {
        return List.copyOf(completedSpans);
    }

    private static String newTraceId() {
        byte[] bytes = new byte[16];
        SECURE_RANDOM.nextBytes(bytes);
        return HEX.formatHex(bytes);
    }

    private static String newSpanId() {
        byte[] bytes = new byte[8];
        SECURE_RANDOM.nextBytes(bytes);
        return HEX.formatHex(bytes);
    }

    public SpanScope startSpan(String operationName) {
        return startSpan(operationName, null);
    }

    public SpanScope startSpan(String operationName, Map<String, String> incomingHeaders) {
        TraceContext parentCtx = CURRENT_CONTEXT.get();
        if (parentCtx == null && incomingHeaders != null) {
            String raw = incomingHeaders.entrySet().stream()
                    .filter(e -> "traceparent".equalsIgnoreCase(e.getKey()))
                    .map(Map.Entry::getValue)
                    .findFirst()
                    .orElse(null);
            if (raw != null && !raw.isBlank()) {
                parentCtx = TraceContext.fromTraceparent(raw);
            }
        }

        String traceId = parentCtx != null ? parentCtx.traceId() : newTraceId();
        String parentSpanId = parentCtx != null ? parentCtx.spanId() : null;
        String spanId = newSpanId();
        String flags = parentCtx != null ? parentCtx.traceFlags() : "01";

        TraceContext previous = CURRENT_CONTEXT.get();
        CURRENT_CONTEXT.set(new TraceContext(traceId, spanId, flags));

        return new SpanScope(serviceName, operationName, traceId, spanId, parentSpanId, completed -> {
            if (previous == null) {
                CURRENT_CONTEXT.remove();
            } else {
                CURRENT_CONTEXT.set(previous);
            }
            if ("01".equals(flags)) {
                completedSpans.add(completed);
            }
        });
    }

    public static void injectHeaders(Map<String, String> headers) {
        TraceContext ctx = CURRENT_CONTEXT.get();
        if (ctx != null) {
            headers.put("traceparent", ctx.toTraceparent());
        }
    }

    public String formatCorrelatedLog(String level, String message, Map<String, Object> fields) {
        TraceContext ctx = CURRENT_CONTEXT.get();
        Map<String, Object> record = new LinkedHashMap<>();
        record.put("service", serviceName);
        record.put("level", level.toUpperCase(Locale.ROOT));
        record.put("message", message);
        record.put("trace_id", ctx != null ? ctx.traceId() : null);
        record.put("span_id", ctx != null ? ctx.spanId() : null);
        if (fields != null) {
            record.putAll(fields);
        }
        return toJsonObject(record);
    }

    private static String toJsonObject(Map<String, Object> map) {
        StringBuilder sb = new StringBuilder("{");
        boolean first = true;
        for (Map.Entry<String, Object> entry : map.entrySet()) {
            if (!first) sb.append(",");
            first = false;
            sb.append("\"").append(escapeJson(entry.getKey())).append("\":");
            Object val = entry.getValue();
            if (val == null) {
                sb.append("null");
            } else if (val instanceof Number || val instanceof Boolean) {
                sb.append(val);
            } else {
                sb.append("\"").append(escapeJson(val.toString())).append("\"");
            }
        }
        return sb.append("}").toString();
    }

    private static String escapeJson(String input) {
        return input.replace("\\", "\\\\").replace("\"", "\\\"");
    }
}
```

---

## 2. RED Metrics Recorder & Percentile Calculator (`p50`, `p95`, `p99`)

Потокобезопасен колектор за **Rate**, **Errors** и персентили на латентността (**Duration**):

```java
package com.devlibrary.architecture.observability;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;

public record RedMetricsSnapshot(
        int totalRequests,
        int errorRequests,
        double errorRate,
        double p50Ms,
        double p95Ms,
        double p99Ms
) {}

final class RedMetricsCollector {
    private final List<Double> latenciesMs = new ArrayList<>();
    private int errorCount;

    public synchronized void record(double durationMs, boolean isError) {
        if (durationMs < 0.0) {
            throw new IllegalArgumentException("Латентността не може да е отрицателна.");
        }
        latenciesMs.add(durationMs);
        if (isError) {
            errorCount++;
        }
    }

    private static double percentile(List<Double> sortedValues, double p) {
        if (sortedValues.isEmpty()) return 0.0;
        int rank = (int) Math.ceil((p / 100.0) * sortedValues.size()) - 1;
        int idx = Math.max(0, Math.min(rank, sortedValues.size() - 1));
        return sortedValues.get(idx);
    }

    public synchronized RedMetricsSnapshot snapshot() {
        int total = latenciesMs.size();
        if (total == 0) {
            return new RedMetricsSnapshot(0, 0, 0.0, 0.0, 0.0, 0.0);
        }

        List<Double> ordered = new ArrayList<>(latenciesMs);
        Collections.sort(ordered);

        return new RedMetricsSnapshot(
                total,
                errorCount,
                (double) errorCount / total,
                percentile(ordered, 50.0),
                percentile(ordered, 95.0),
                percentile(ordered, 99.0)
        );
    }
}
```

---

## 3. SLO & Error Budget Burn-Rate Evaluator

Изчислява оставащия **Error Budget** и **Burn Rate** за SRE Alerting:

```java
package com.devlibrary.architecture.observability;

public record SloEvaluation(
        double sloTarget,
        double observedAvailability,
        double errorBudgetTotal,
        double errorBudgetRemainingRatio,
        double burnRate,
        boolean isBudgetExhausted
) {}

final class SloEvaluator {
    private SloEvaluator() {}

    public static SloEvaluation evaluate(double sloTarget, long totalRequests, long failedRequests) {
        if (sloTarget <= 0.0 || sloTarget >= 1.0) {
            throw new IllegalArgumentException("SLO целта трябва да е между 0 и 1 (напр. 0.999).");
        }
        if (totalRequests <= 0) {
            throw new IllegalArgumentException("Общият брой заявки трябва да е > 0.");
        }

        double allowedErrorRate = 1.0 - sloTarget;
        double observedErrorRate = (double) failedRequests / totalRequests;
        double observedAvailability = 1.0 - observedErrorRate;

        double consumedRatio = observedErrorRate / allowedErrorRate;
        double remainingRatio = Math.max(0.0, 1.0 - consumedRatio);

        return new SloEvaluation(
                sloTarget,
                observedAvailability,
                allowedErrorRate,
                remainingRatio,
                consumedRatio,
                observedErrorRate > allowedErrorRate
        );
    }
}
```

---

## 4. Продукционни Инструменти в Java / JVM Екосистемата

* **OpenTelemetry Java Agent (`opentelemetry-javaagent.jar`):** Zero-code bytecode instrumentation агент, който се подава през `-javaagent:` и автоматично инструментира **Spring Boot**, **Quarkus**, **Micronaut**, **JDBC/Hibernate**, **Apache Kafka**, **gRPC** и HTTP клиенти без промяна в бизнес кода.
* **Micrometer Observation API (`io.micrometer:micrometer-observation`):** Стандартният слой за наблюдаемост в Spring Boot 3+, който с един общ `Observation` API генерира едновременно **Metrics** (за Prometheus/Datadog) и **Distributed Traces** (през OpenTelemetry или Brave).
* **SLF4J MDC + Logback (`logstash-logback-encoder`):** Автоматично вгражда `traceId` и `spanId` от Mapped Diagnostic Context (MDC) в структурирани JSON логове за ELK, Grafana Loki или Splunk.

---

## 5. Unit Тестове (JUnit 5)

```java
package com.devlibrary.architecture.observability;

import org.junit.jupiter.api.Test;

import java.util.HashMap;
import java.util.Map;

import static org.junit.jupiter.api.Assertions.*;

class ObservabilityPatternsTest {

    @Test
    void w3cTraceparent_PropagatesAcrossServiceBoundaries() {
        DistributedTracer gateway = new DistributedTracer("api-gateway");
        DistributedTracer shippingSvc = new DistributedTracer("shipping-service");

        Map<String, String> wireHeaders = new HashMap<>();
        String rootTraceId;
        String rootSpanId;
        String childSpanId;

        try (SpanScope rootSpan = gateway.startSpan("POST /shipments")) {
            rootTraceId = rootSpan.traceId();
            rootSpanId = rootSpan.spanId();

            DistributedTracer.injectHeaders(wireHeaders);
            assertTrue(wireHeaders.containsKey("traceparent"));

            // Вторият микросървис приема хедъра и създава Child Span
            try (SpanScope childSpan = shippingSvc.startSpan("CreateLabel", wireHeaders)) {
                childSpanId = childSpan.spanId();
                String logJson = shippingSvc.formatCorrelatedLog(
                        "info", "Label generated", Map.of("carrier", "DHL")
                );

                assertTrue(logJson.contains("\"trace_id\":\"" + rootTraceId + "\""));
                assertTrue(logJson.contains("\"span_id\":\"" + childSpanId + "\""));
                assertEquals(rootSpanId, childSpan.parentSpanId());
            }
        }

        assertEquals(1, shippingSvc.completedSpans().size());
        assertEquals(rootTraceId, shippingSvc.completedSpans().get(0).traceId());
        assertNotEquals(rootSpanId, childSpanId);
    }

    @Test
    void traceContext_ThrowsException_OnInvalidHeader() {
        assertThrows(IllegalArgumentException.class, () ->
                TraceContext.fromTraceparent("00-00000000000000000000000000000000-00f067aa0ba902b7-01"));

        assertThrows(IllegalArgumentException.class, () ->
                TraceContext.fromTraceparent("invalid-traceparent"));
    }

    @Test
    void redMetricsCollector_ComputesTailPercentilesAccurately() {
        RedMetricsCollector collector = new RedMetricsCollector();

        for (int i = 0; i < 95; i++) {
            collector.record(10.0 + (i % 10), false);
        }
        for (int i = 0; i < 4; i++) {
            collector.record(75.0, false);
        }
        collector.record(550.0, true);

        RedMetricsSnapshot snap = collector.snapshot();
        assertEquals(100, snap.totalRequests());
        assertEquals(1, snap.errorRequests());
        assertEquals(0.01, snap.errorRate(), 1e-6);
        assertTrue(snap.p50Ms() <= 20.0);
        assertEquals(75.0, snap.p95Ms());
        assertEquals(550.0, snap.p99Ms());
    }

    @Test
    void sloEvaluator_DetectsHealthyAndExhaustedErrorBudgets() {
        SloEvaluation healthy = SloEvaluator.evaluate(0.999, 10_000, 5);
        assertFalse(healthy.isBudgetExhausted());
        assertEquals(0.5, healthy.burnRate(), 1e-6);
        assertEquals(0.5, healthy.errorBudgetRemainingRatio(), 1e-6);

        SloEvaluation breached = SloEvaluator.evaluate(0.999, 10_000, 40);
        assertTrue(breached.isBudgetExhausted());
        assertEquals(4.0, breached.burnRate(), 1e-6);
        assertEquals(0.0, breached.errorBudgetRemainingRatio(), 1e-6);
    }
}
```

---

[⬅️ Предишна](14-03-Observability-Distributed-Tracing-And-Telemetry-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

