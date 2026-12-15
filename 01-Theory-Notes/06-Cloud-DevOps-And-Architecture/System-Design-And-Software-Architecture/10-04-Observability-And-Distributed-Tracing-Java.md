[⬅️ Предишна](10-03-Observability-And-Distributed-Tracing-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 10-04. Observability & Distributed Tracing — Java 21+

**Резюме:** Продукционна имплементация на шаблоните за наблюдаемост и разпределено проследяване в **Java 21+**. Покрива **W3C Trace Context (`traceparent`)** парсване и инжектиране, **Distributed Tracer & Span Tree** с автоматично пренасяне на контекста чрез `ThreadLocal` (напълно съвместим с **Java 21 Virtual Threads**), **Trace-Correlated Structured JSON Logger** (аналог на SLF4J MDC), **RED Metrics & Latency Percentile Histogram (P50/P95/P99)**, продукционни Java инструменти (**OpenTelemetry Java Agent**, **Micrometer Tracing**, **Logstash Logback Encoder**) и изолирани **JUnit 5** тестове.

---

## 1. W3C Trace Context (`traceparent`) & Context Propagation

Имплементира стандарта **W3C `traceparent`** (`00-<32-hex-trace-id>-<16-hex-span-id>-<2-hex-flags>`) с криптографски сигурно генериране на 128-битов `traceId` и 64-битов `spanId`:

```java
package com.devlibrary.observability;

import java.security.SecureRandom;
import java.util.HexFormat;
import java.util.Objects;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

public record SpanContext(String traceId, String spanId, int traceFlags) {

    private static final Pattern TRACEPARENT_PATTERN = Pattern.compile(
            "^(?<version>[0-9a-f]{2})-(?<traceId>[0-9a-f]{32})-(?<spanId>[0-9a-f]{16})-(?<flags>[0-9a-f]{2})$"
    );
    private static final String ZERO_TRACE_ID = "0".repeat(32);
    private static final String ZERO_SPAN_ID = "0".repeat(16);
    private static final SecureRandom RANDOM = new SecureRandom();
    private static final HexFormat HEX = HexFormat.of();

    public SpanContext {
        Objects.requireNonNull(traceId);
        Objects.requireNonNull(spanId);
    }

    public boolean isSampled() {
        return (traceFlags & 0x01) == 0x01;
    }

    public String toTraceparent() {
        return String.format("00-%s-%s-%02x", traceId, spanId, traceFlags & 0xFF);
    }

    public static Optional<SpanContext> fromTraceparent(String header) {
        if (header == null || header.isBlank()) {
            return Optional.empty();
        }
        Matcher matcher = TRACEPARENT_PATTERN.matcher(header.trim().toLowerCase());
        if (!matcher.matches()) {
            return Optional.empty();
        }

        String version = matcher.group("version");
        String traceId = matcher.group("traceId");
        String spanId = matcher.group("spanId");
        int flags = Integer.parseInt(matcher.group("flags"), 16);

        if ("ff".equals(version) || ZERO_TRACE_ID.equals(traceId) || ZERO_SPAN_ID.equals(spanId)) {
            return Optional.empty();
        }
        return Optional.of(new SpanContext(traceId, spanId, flags));
    }

    public static SpanContext createRoot(boolean sampled) {
        return new SpanContext(randomHex(16), randomHex(8), sampled ? 0x01 : 0x00);
    }

    public SpanContext createChild() {
        return new SpanContext(this.traceId, randomHex(8), this.traceFlags);
    }

    private static String randomHex(int byteCount) {
        byte[] bytes = new byte[byteCount];
        RANDOM.nextBytes(bytes);
        return HEX.formatHex(bytes);
    }
}
```

---

## 2. Distributed Tracer (`AutoCloseable` Span Scope) и Structured Trace-Correlated Logger

Използва `ThreadLocal<SpanContext>` (който в **Java 21** автоматично се изолира за всяка **Virtual Thread** нишка) и `AutoCloseable` scope (`try-with-resources`), за да гарантира правилно затваряне на Span-овете и автоматично вмъкване на `trace_id` и `span_id` в JSON логовете:

```java
package com.devlibrary.observability;

import java.time.Instant;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.Optional;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.function.LongSupplier;
import java.util.stream.Collectors;

public final class DistributedTracer {

    public enum SpanStatus {
        UNSET, OK, ERROR
    }

    public static final class SpanRecord {
        private final String name;
        private final SpanContext context;
        private final String parentSpanId;
        private final long startTimeNs;
        private final Map<String, Object> attributes;
        private long endTimeNs;
        private SpanStatus status = SpanStatus.UNSET;
        private String errorMessage;

        SpanRecord(String name, SpanContext context, String parentSpanId, long startTimeNs, Map<String, Object> attrs) {
            this.name = name;
            this.context = context;
            this.parentSpanId = parentSpanId;
            this.startTimeNs = startTimeNs;
            this.attributes = new LinkedHashMap<>(attrs);
        }

        public String name() { return name; }
        public SpanContext context() { return context; }
        public String parentSpanId() { return parentSpanId; }
        public SpanStatus status() { return status; }
        public String errorMessage() { return errorMessage; }
        public double durationMs() { return (endTimeNs - startTimeNs) / 1_000_000.0; }

        public void setAttribute(String key, Object value) {
            attributes.put(key, value);
        }

        public void recordException(Throwable ex) {
            this.status = SpanStatus.ERROR;
            this.errorMessage = ex.getClass().getSimpleName() + ": " + ex.getMessage();
        }
    }

    public interface SpanScope extends AutoCloseable {
        SpanRecord span();
        @Override
        void close();
    }

    public static final class InMemorySpanExporter {
        private final List<SpanRecord> finishedSpans = new CopyOnWriteArrayList<>();

        public void export(SpanRecord span) {
            if (span.context().isSampled()) {
                finishedSpans.add(span);
            }
        }

        public List<SpanRecord> finishedSpans() {
            return List.copyOf(finishedSpans);
        }
    }

    private static final ThreadLocal<SpanContext> CURRENT_CONTEXT = new ThreadLocal<>();

    private final String serviceName;
    private final InMemorySpanExporter exporter;
    private final LongSupplier clockNs;

    public DistributedTracer(String serviceName, InMemorySpanExporter exporter, LongSupplier clockNs) {
        this.serviceName = Objects.requireNonNull(serviceName);
        this.exporter = Objects.requireNonNull(exporter);
        this.clockNs = Objects.requireNonNull(clockNs);
    }

    public DistributedTracer(String serviceName, InMemorySpanExporter exporter) {
        this(serviceName, exporter, System::nanoTime);
    }

    public static Optional<SpanContext> currentContext() {
        return Optional.ofNullable(CURRENT_CONTEXT.get());
    }

    public SpanScope startSpan(String name, SpanContext remoteParent, Map<String, Object> attributes) {
        SpanContext previous = CURRENT_CONTEXT.get();
        SpanContext effectiveParent = remoteParent != null ? remoteParent : previous;

        SpanContext nextCtx = (effectiveParent == null)
                ? SpanContext.createRoot(true)
                : effectiveParent.createChild();
        String parentId = (effectiveParent == null) ? null : effectiveParent.spanId();

        Map<String, Object> attrs = new LinkedHashMap<>();
        attrs.put("service.name", serviceName);
        if (attributes != null) {
            attrs.putAll(attributes);
        }

        SpanRecord record = new SpanRecord(name, nextCtx, parentId, clockNs.getAsLong(), attrs);
        CURRENT_CONTEXT.set(nextCtx);

        return new SpanScope() {
            @Override
            public SpanRecord span() {
                return record;
            }

            @Override
            public void close() {
                if (record.status == SpanStatus.UNSET) {
                    record.status = SpanStatus.OK;
                }
                record.endTimeNs = clockNs.getAsLong();
                if (previous == null) {
                    CURRENT_CONTEXT.remove();
                } else {
                    CURRENT_CONTEXT.set(previous);
                }
                exporter.export(record);
            }
        };
    }

    public static final class StructuredTraceLogger {
        private final String serviceName;
        private final List<String> sink = new CopyOnWriteArrayList<>();

        public StructuredTraceLogger(String serviceName) {
            this.serviceName = serviceName;
        }

        public List<String> entries() {
            return Collections.unmodifiableList(sink);
        }

        public void log(String level, String message, Map<String, Object> fields) {
            SpanContext ctx = CURRENT_CONTEXT.get();
            Map<String, Object> payload = new LinkedHashMap<>();
            payload.put("timestamp", Instant.now().toString());
            payload.put("level", level.toUpperCase());
            payload.put("service", serviceName);
            payload.put("message", message);
            payload.put("trace_id", ctx != null ? ctx.traceId() : null);
            payload.put("span_id", ctx != null ? ctx.spanId() : null);
            if (fields != null) {
                payload.putAll(fields);
            }
            sink.add(toJson(payload));
        }

        private static String toJson(Map<String, Object> map) {
            return map.entrySet().stream()
                    .map(e -> "\"" + escape(e.getKey()) + "\":" + formatValue(e.getValue()))
                    .collect(Collectors.joining(",", "{", "}"));
        }

        private static String formatValue(Object val) {
            if (val == null) return "null";
            if (val instanceof Number || val instanceof Boolean) return val.toString();
            return "\"" + escape(val.toString()) + "\"";
        }

        private static String escape(String s) {
            return s.replace("\\", "\\\\").replace("\"", "\\\"");
        }
    }
}
```

---

## 3. RED Metrics & Latency Percentile Histogram (P50 / P95 / P99)

Потокобезопасен колектор на **Rate**, **Errors** и **Duration** с фиксирани хистограмни кофи за изчисляване на персентили с O(1) памет:

```java
package com.devlibrary.observability;

import java.util.Arrays;
import java.util.concurrent.atomic.LongAdder;

public final class RedMetricsCollector {

    private final double[] bounds;
    private final LongAdder[] bucketCounts;
    private final LongAdder totalRequests = new LongAdder();
    private final LongAdder totalErrors = new LongAdder();

    public RedMetricsCollector(double... bucketBoundsMs) {
        double[] copy = bucketBoundsMs.length == 0
                ? new double[]{5, 10, 25, 50, 100, 250, 500, 1000, 5000}
                : bucketBoundsMs.clone();
        Arrays.sort(copy);
        this.bounds = copy;
        this.bucketCounts = new LongAdder[this.bounds.length + 1];
        for (int i = 0; i < this.bucketCounts.length; i++) {
            this.bucketCounts[i] = new LongAdder();
        }
    }

    public void observe(double durationMs, boolean isError) {
        if (durationMs < 0) {
            throw new IllegalArgumentException("durationMs не може да е отрицателно число.");
        }
        totalRequests.increment();
        if (isError) {
            totalErrors.increment();
        }

        int idx = Arrays.binarySearch(bounds, durationMs);
        int bucketIndex = (idx >= 0) ? idx : (-idx - 1);
        bucketCounts[bucketIndex].increment();
    }

    public long totalRequests() {
        return totalRequests.sum();
    }

    public double errorRate() {
        long total = totalRequests.sum();
        return total == 0 ? 0.0 : (double) totalErrors.sum() / total;
    }

    public double estimatePercentile(double percentile) {
        if (percentile <= 0.0 || percentile > 100.0) {
            throw new IllegalArgumentException("percentile трябва да е в (0, 100].");
        }
        long total = totalRequests.sum();
        if (total == 0) {
            return 0.0;
        }

        long targetRank = (long) Math.ceil((percentile / 100.0) * total);
        long cumulative = 0;
        for (int i = 0; i < bucketCounts.length; i++) {
            cumulative += bucketCounts[i].sum();
            if (cumulative >= targetRank) {
                return (i < bounds.length) ? bounds[i] : Double.POSITIVE_INFINITY;
            }
        }
        return Double.POSITIVE_INFINITY;
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **OpenTelemetry Java Agent (`opentelemetry-javaagent.jar`):** Zero-code байткод инструментация чрез `-javaagent:opentelemetry-javaagent.jar`, която автоматично инструментира **Spring Boot**, **Tomcat / Netty**, **JDBC / Hibernate**, **Apache Kafka**, **gRPC** и **RestTemplate / WebClient**, пренасяйки W3C `traceparent` и попълвайки SLF4J MDC (`trace_id`, `span_id`).
* **Micrometer Tracing + Micrometer Observation API:** Стандартната абстракция в **Spring Boot 3+**, която обединява метрики и трейсове през един общ `Observation` API и поддържа както OpenTelemetry, така и Zipkin/Brave.
* **Logback + `logstash-logback-encoder`:** Структурирано JSON логване в Java, което автоматично сериализира MDC полетата (`trace_id`, `span_id`) и stack trace-овете на изключенията за поглъщане от Grafana Loki / ELK.

---

## 5. Unit Тестове (`JUnit 5` + Virtual Threads)

```java
package com.devlibrary.observability;

import static org.junit.jupiter.api.Assertions.*;

import com.devlibrary.observability.DistributedTracer.InMemorySpanExporter;
import com.devlibrary.observability.DistributedTracer.SpanStatus;
import com.devlibrary.observability.DistributedTracer.StructuredTraceLogger;
import java.time.Duration;
import java.util.Map;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;
import org.junit.jupiter.api.Test;

final class ObservabilityAndTracingTest {

    @Test
    void w3cTraceparentParseAndSerialize() {
        String header = "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01";
        SpanContext ctx = SpanContext.fromTraceparent(header).orElseThrow();

        assertEquals("4bf92f3577b34da6a3ce929d0e0e4736", ctx.traceId());
        assertEquals("00f067aa0ba902b7", ctx.spanId());
        assertTrue(ctx.isSampled());
        assertEquals(header, ctx.toTraceparent());

        // Невалиден header (нулев traceId)
        assertTrue(SpanContext.fromTraceparent("00-00000000000000000000000000000000-00f067aa0ba902b7-01").isEmpty());
    }

    @Test
    void distributedTracingPropagatesAcrossServicesAndCorrelatesLogs() {
        var exporterGw = new InMemorySpanExporter();
        var exporterPay = new InMemorySpanExporter();

        var tracerGw = new DistributedTracer("api-gateway", exporterGw);
        var tracerPay = new DistributedTracer("payment-service", exporterPay);
        var logger = new StructuredTraceLogger("payment-service");

        String outgoingTraceparent;
        String rootTraceId;

        // 1. Вход в API Gateway
        try (var rootScope = tracerGw.startSpan("POST /checkout", null, Map.of("http.method", "POST"))) {
            rootTraceId = rootScope.span().context().traceId();
            try (var clientScope = tracerGw.startSpan("call-payment-service", null, Map.of())) {
                outgoingTraceparent = clientScope.span().context().toTraceparent();
            }
        }

        // 2. Извличане на W3C контекст в Payment Service
        SpanContext remoteParent = SpanContext.fromTraceparent(outgoingTraceparent).orElseThrow();

        assertThrows(IllegalStateException.class, () -> {
            try (var payScope = tracerPay.startSpan("process-payment", remoteParent, Map.of())) {
                try {
                    logger.log("ERROR", "Картата е отхвърлена", Map.of("orderId", "ORD-55"));
                    throw new IllegalStateException("Card declined");
                } catch (RuntimeException ex) {
                    payScope.span().recordException(ex);
                    throw ex;
                }
            }
        });

        assertEquals(2, exporterGw.finishedSpans().size());
        assertEquals(1, exporterPay.finishedSpans().size());

        var paySpan = exporterPay.finishedSpans().getFirst();
        assertEquals(rootTraceId, paySpan.context().traceId());
        assertEquals(remoteParent.spanId(), paySpan.parentSpanId());
        assertEquals(SpanStatus.ERROR, paySpan.status());

        String logJson = logger.entries().getFirst();
        assertTrue(logJson.contains("\"trace_id\":\"" + rootTraceId + "\""));
        assertTrue(logJson.contains("\"span_id\":\"" + paySpan.context().spanId() + "\""));
        assertTrue(logJson.contains("\"orderId\":\"ORD-55\""));
    }

    @Test
    void virtualThreadsIsolateTraceContextConcurrently() throws Exception {
        var exporter = new InMemorySpanExporter();
        var tracer = new DistributedTracer("virtual-worker", exporter);

        try (var executor = Executors.newVirtualThreadPerTaskExecutor()) {
            Future<String> f1 = executor.submit(() -> {
                try (var scope = tracer.startSpan("job-A", null, Map.of())) {
                    Thread.sleep(Duration.ofMillis(15));
                    String activeTraceId = DistributedTracer.currentContext().orElseThrow().traceId();
                    assertEquals(scope.span().context().traceId(), activeTraceId);
                    return activeTraceId;
                }
            });

            Future<String> f2 = executor.submit(() -> {
                try (var scope = tracer.startSpan("job-B", null, Map.of())) {
                    Thread.sleep(Duration.ofMillis(5));
                    String activeTraceId = DistributedTracer.currentContext().orElseThrow().traceId();
                    assertEquals(scope.span().context().traceId(), activeTraceId);
                    return activeTraceId;
                }
            });

            assertNotEquals(f1.get(), f2.get());
        }
    }

    @Test
    void redMetricsCollectorCalculatesErrorRateAndPercentiles() {
        var metrics = new RedMetricsCollector();

        for (int i = 0; i < 95; i++) {
            metrics.observe(28.0, false);
        }
        for (int i = 0; i < 5; i++) {
            metrics.observe(430.0, i < 2);
        }

        assertEquals(100L, metrics.totalRequests());
        assertEquals(0.02, metrics.errorRate(), 1e-6);
        assertEquals(50.0, metrics.estimatePercentile(50));
        assertEquals(50.0, metrics.estimatePercentile(95));
        assertEquals(500.0, metrics.estimatePercentile(99));
    }
}
```

---

[⬅️ Предишна](10-03-Observability-And-Distributed-Tracing-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
