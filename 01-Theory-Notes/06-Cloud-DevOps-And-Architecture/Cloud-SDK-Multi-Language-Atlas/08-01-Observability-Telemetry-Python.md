[⬅️ Предишна](08-00-Observability-Telemetry-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-02-Observability-Telemetry-CSharp.md)

---

# 🐍 Тема 08: Observability & Telemetry — Python SDK

Практическа имплементация за изпращане на персонализирани метрики и телеметрия чрез **Boto3 (CloudWatch)** и **Azure Monitor OpenTelemetry Distro**.

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
boto3>=1.34.0
azure-monitor-opentelemetry>=1.6.0
opentelemetry-api>=1.24.0
```

---

## 2. Amazon Web Services — CloudWatch Custom Metrics

```python
import boto3
from botocore.exceptions import ClientError


class AwsCloudWatchMetrics:
    def __init__(self, namespace: str, region_name: str = "eu-central-1"):
        self.client = boto3.client("cloudwatch", region_name=region_name)
        self.namespace = namespace

    def record_metric(self, metric_name: str, value: float, unit: str = "Count", dimensions: dict[str, str] | None = None) -> None:
        """Публикува персонализирана метрика в Amazon CloudWatch."""
        metric_data = {
            "MetricName": metric_name,
            "Value": value,
            "Unit": unit
        }

        if dimensions:
            metric_data["Dimensions"] = [
                {"Name": k, "Value": v} for k, v in dimensions.items()
            ]

        try:
            self.client.put_metric_data(
                Namespace=self.namespace,
                MetricData=[metric_data]
            )
        except ClientError as exc:
            raise RuntimeError(f"CloudWatch PutMetricData грешка: {exc}") from exc
```

---

## 3. Microsoft Azure — Azure Monitor OpenTelemetry

`configure_azure_monitor()` автоматично инструментира HTTP заявките, логовете и метриките и ги изпраща към Application Insights.

```python
import logging
from azure.monitor.opentelemetry import configure_azure_monitor
from opentelemetry import metrics, trace


class AzureTelemetryService:
    def __init__(self, connection_string: str, service_name: str = "orders-service"):
        configure_azure_monitor(connection_string=connection_string)
        self.tracer = trace.get_tracer(service_name)
        self.meter = metrics.get_meter(service_name)
        self.orders_counter = self.meter.create_counter(
            name="orders_processed_total",
            description="Общ брой обработени поръчки"
        )

    def track_order_processing(self, order_id: str, environment: str = "prod") -> None:
        """Създава Distributed Trace Span, лог и метрика."""
        with self.tracer.start_as_current_span("ProcessOrder") as span:
            span.set_attribute("order.id", order_id)
            logging.info("Успешна обработка на поръчка %s", order_id)
            self.orders_counter.add(1, {"environment": environment})
```

---

## 4. Пример за употреба

```python
if __name__ == "__main__":
    # AWS CloudWatch пример
    cw = AwsCloudWatchMetrics(namespace="Shop/OrdersService")
    cw.record_metric(
        metric_name="OrderProcessingLatency",
        value=42.5,
        unit="Milliseconds",
        dimensions={"Environment": "Production"}
    )
    print("AWS CloudWatch метриката е изпратена.")

    # Azure Monitor / Application Insights пример
    azure_tel = AzureTelemetryService(
        connection_string="InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://azure.com"
    )
    azure_tel.track_order_processing(order_id="ORD-9001")
    print("Azure Monitor телеметрията е записана.")
```

---

[⬅️ Предишна](08-00-Observability-Telemetry-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-02-Observability-Telemetry-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
