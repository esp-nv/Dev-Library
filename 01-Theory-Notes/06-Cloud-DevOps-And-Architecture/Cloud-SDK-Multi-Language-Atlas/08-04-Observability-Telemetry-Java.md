[⬅️ Предишна](08-03-Observability-Telemetry-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-00-Next-Topic.md)

---

# ☕ Тема 08: Observability & Telemetry — Java SDK

Продукционна имплементация за Java 17+ чрез **AWS SDK for Java v2 (`cloudwatch`)** и **Azure Monitor OpenTelemetry Exporter**.

---

## 1. Инсталация на зависимости (`pom.xml`)

```xml
<dependencies>
    <!-- AWS SDK for Java v2 CloudWatch -->
    <dependency>
        <groupId>software.amazon.awssdk</groupId>
        <artifactId>cloudwatch</artifactId>
        <version>2.25.20</version>
    </dependency>

    <!-- Azure Monitor OpenTelemetry Exporter -->
    <dependency>
        <groupId>com.azure</groupId>
        <artifactId>azure-monitor-opentelemetry-exporter</artifactId>
        <version>1.0.0-beta.24</version>
    </dependency>
    <dependency>
        <groupId>io.opentelemetry</groupId>
        <artifactId>opentelemetry-sdk</artifactId>
        <version>1.37.0</version>
    </dependency>
</dependencies>
```

---

## 2. Amazon Web Services — CloudWatch Custom Metrics

```java
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.cloudwatch.CloudWatchClient;
import software.amazon.awssdk.services.cloudwatch.model.*;

import java.time.Instant;

public class AwsCloudWatchService implements AutoCloseable {

    private final CloudWatchClient client;
    private final String namespace;

    public AwsCloudWatchService(String namespace, Region region) {
        this.namespace = namespace;
        this.client = CloudWatchClient.builder().region(region).build();
    }

    public void putMetric(String metricName, double value, StandardUnit unit, String envTag) {
        Dimension dimension = Dimension.builder()
                .name("Environment")
                .value(envTag)
                .build();

        MetricDatum datum = MetricDatum.builder()
                .metricName(metricName)
                .value(value)
                .unit(unit)
                .timestamp(Instant.now())
                .dimensions(dimension)
                .build();

        client.putMetricData(PutMetricDataRequest.builder()
                .namespace(namespace)
                .metricData(datum)
                .build());
    }

    @Override
    public void close() {
        client.close();
    }
}
```

---

## 3. Microsoft Azure — Azure Monitor OpenTelemetry Exporter

```java
import com.azure.monitor.opentelemetry.exporter.AzureMonitorExporterBuilder;
import io.opentelemetry.api.common.AttributeKey;
import io.opentelemetry.api.common.Attributes;
import io.opentelemetry.api.metrics.LongCounter;
import io.opentelemetry.api.metrics.Meter;
import io.opentelemetry.sdk.OpenTelemetrySdk;
import io.opentelemetry.sdk.metrics.SdkMeterProvider;
import io.opentelemetry.sdk.metrics.export.PeriodicMetricReader;

import java.time.Duration;

public class AzureMonitorMetricsService implements AutoCloseable {

    private final SdkMeterProvider meterProvider;
    private final LongCounter ordersCounter;

    public AzureMonitorMetricsService(String connectionString) {
        var exporter = new AzureMonitorExporterBuilder()
                .connectionString(connectionString)
                .buildMetricExporter();

        this.meterProvider = SdkMeterProvider.builder()
                .registerMetricReader(PeriodicMetricReader.builder(exporter)
                        .setInterval(Duration.ofSeconds(30))
                        .build())
                .build();

        OpenTelemetrySdk openTelemetry = OpenTelemetrySdk.builder()
                .setMeterProvider(meterProvider)
                .build();

        Meter meter = openTelemetry.getMeter("Shop.OrdersService");
        this.ordersCounter = meter.counterBuilder("orders_processed_total")
                .setDescription("Общ брой обработени поръчки")
                .build();
    }

    public void incrementOrders(String environment) {
        ordersCounter.add(1, Attributes.of(AttributeKey.stringKey("environment"), environment));
    }

    @Override
    public void close() {
        meterProvider.close();
    }
}
```

---

## 4. Пример за употреба

```java
import software.amazon.awssdk.regions.Region;
import software.amazon.awssdk.services.cloudwatch.model.StandardUnit;

public class Main {
    public static void main(String[] args) {
        // AWS CloudWatch пример
        try (AwsCloudWatchService cw = new AwsCloudWatchService("Shop/OrdersService", Region.EU_CENTRAL_1)) {
            cw.putMetric("OrderProcessingLatency", 29.4, StandardUnit.MILLISECONDS, "Production");
            System.out.println("AWS CloudWatch метриката е записана.");
        }

        // Azure Monitor пример
        try (AzureMonitorMetricsService azureMetrics = new AzureMonitorMetricsService(
                "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://azure.com")) {
            azureMetrics.incrementOrders("Production");
            System.out.println("Azure Monitor метриката е изпратена.");
        }
    }
}
```

---

[⬅️ Предишна](08-03-Observability-Telemetry-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-00-Next-Topic.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
