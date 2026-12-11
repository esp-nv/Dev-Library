[⬅️ Предишна](08-02-Observability-Telemetry-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-04-Observability-Telemetry-Java.md)

---

# 🟨 Тема 08: Observability & Telemetry — JavaScript (Node.js) SDK

Модулна ES6+ имплементация за Node.js чрез **AWS SDK v3 (`@aws-sdk/client-cloudwatch`)** и **`@azure/monitor-opentelemetry`**.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "@aws-sdk/client-cloudwatch": "^3.550.0",
    "@azure/monitor-opentelemetry": "^1.4.0",
    "@opentelemetry/api": "^1.8.0"
  }
}
```

---

## 2. Amazon Web Services — CloudWatch Custom Metrics

```javascript
import { CloudWatchClient, PutMetricDataCommand } from "@aws-sdk/client-cloudwatch";

export class AwsCloudWatchService {
    constructor(namespace, region = "eu-central-1") {
        this.client = new CloudWatchClient({ region });
        this.namespace = namespace;
    }

    async putMetric(metricName, value, unit = "Count", dimensions = []) {
        const command = new PutMetricDataCommand({
            Namespace: this.namespace,
            MetricData: [
                {
                    MetricName: metricName,
                    Value: value,
                    Unit: unit,
                    Timestamp: new Date(),
                    Dimensions: dimensions
                }
            ]
        });

        await this.client.send(command);
    }
}
```

---

## 3. Microsoft Azure — Azure Monitor OpenTelemetry

`useAzureMonitor` трябва да се извика в самото начало на приложението преди импортиране на HTTP или база данни модули, за да се активира автоматичната инструментация.

```javascript
import { useAzureMonitor } from "@azure/monitor-opentelemetry";
import { metrics, trace } from "@opentelemetry/api";

export function initAzureTelemetry(connectionString) {
    useAzureMonitor({
        azureMonitorExporterOptions: { connectionString }
    });
}

export class AzureTelemetryTracker {
    constructor(serviceName = "orders-service") {
        this.tracer = trace.getTracer(serviceName);
        const meter = metrics.getMeter(serviceName);
        this.ordersCounter = meter.createCounter("orders_processed_total");
    }

    recordOrder(orderId, env = "Production") {
        const span = this.tracer.startSpan("ProcessOrder");
        span.setAttribute("order.id", orderId);
        this.ordersCounter.add(1, { environment: env });
        span.end();
    }
}
```

---

## 4. Пример за употреба

```javascript
async function main() {
    // AWS CloudWatch пример
    const cw = new AwsCloudWatchService("Shop/OrdersService", "eu-central-1");
    await cw.putMetric("OrderProcessingLatency", 31.7, "Milliseconds", [
        { Name: "Environment", Value: "Production" }
    ]);
    console.log("AWS CloudWatch метриката е изпратена.");

    // Azure Monitor пример
    initAzureTelemetry(
        "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://azure.com"
    );
    const tracker = new AzureTelemetryTracker();
    tracker.recordOrder("ORD-9001");
    console.log("Azure Monitor телеметрията е записана.");
}

main().catch(console.error);
```

---

[⬅️ Предишна](08-02-Observability-Telemetry-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-04-Observability-Telemetry-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
