[⬅️ Предишна](08-01-Observability-Telemetry-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-03-Observability-Telemetry-JavaScript.md)

---

# 🟣 Тема 08: Observability & Telemetry — C# (.NET) SDK

Асинхронна продукционна имплементация за .NET 8+ чрез **AWSSDK.CloudWatch** и **Azure.Monitor.OpenTelemetry.Exporter** (с нативния `System.Diagnostics.Metrics`).

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <PackageReference Include="AWSSDK.CloudWatch" Version="3.7.303" />
  <PackageReference Include="Azure.Monitor.OpenTelemetry.Exporter" Version="1.3.0" />
  <PackageReference Include="OpenTelemetry" Version="1.8.1" />
</ItemGroup>
```

---

## 2. Amazon Web Services — CloudWatch Custom Metrics

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.CloudWatch;
using Amazon.CloudWatch.Model;

public sealed class AwsCloudWatchService : IDisposable
{
    private readonly IAmazonCloudWatch _cwClient;
    private readonly string _namespace;

    public AwsCloudWatchService(string metricNamespace, RegionEndpoint region)
    {
        _namespace = metricNamespace;
        _cwClient = new AmazonCloudWatchClient(region);
    }

    public async Task PutMetricAsync(
        string metricName, double value, StandardUnit unit, string envTag, CancellationToken ct = default)
    {
        var request = new PutMetricDataRequest
        {
            Namespace = _namespace,
            MetricData = new List<MetricDatum>
            {
                new MetricDatum
                {
                    MetricName = metricName,
                    Value = value,
                    Unit = unit,
                    TimestampUtc = DateTime.UtcNow,
                    Dimensions = new List<Dimension>
                    {
                        new Dimension { Name = "Environment", Value = envTag }
                    }
                }
            }
        };

        await _cwClient.PutMetricDataAsync(request, ct);
    }

    public void Dispose() => _cwClient.Dispose();
}
```

---

## 3. Microsoft Azure — Azure Monitor OpenTelemetry Exporter

В .NET стандартният клас `Meter` (`System.Diagnostics.Metrics`) се свързва директно с експортера на Azure Monitor.

```csharp
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using Azure.Monitor.OpenTelemetry.Exporter;
using OpenTelemetry;
using OpenTelemetry.Metrics;

public sealed class AzureMonitorMetricsService : System.IDisposable
{
    private readonly MeterProvider _meterProvider;
    private readonly Meter _meter;
    private readonly Counter<long> _ordersCounter;

    public AzureMonitorMetricsService(string connectionString)
    {
        _meter = new Meter("Shop.OrdersService", "1.0.0");
        _ordersCounter = _meter.CreateCounter<long>("orders_processed_total");

        _meterProvider = Sdk.CreateMeterProviderBuilder()
            .AddMeter("Shop.OrdersService")
            .AddAzureMonitorMetricExporter(options => options.ConnectionString = connectionString)
            .Build();
    }

    public void IncrementOrders(string environment = "Production")
    {
        _ordersCounter.Add(1, new KeyValuePair<string, object?>("environment", environment));
    }

    public void Dispose()
    {
        _meterProvider.Dispose();
        _meter.Dispose();
    }
}
```

---

## 4. Пример за употреба

```csharp
using System;
using System.Threading.Tasks;
using Amazon;
using Amazon.CloudWatch;

public class Program
{
    public static async Task Main()
    {
        // AWS CloudWatch пример
        using var awsCw = new AwsCloudWatchService("Shop/OrdersService", RegionEndpoint.EUCentral1);
        await awsCw.PutMetricAsync("OrderProcessingLatency", 38.2, StandardUnit.Milliseconds, "Production");
        Console.WriteLine("AWS CloudWatch метриката е записана.");

        // Azure Monitor пример
        using var azureMetrics = new AzureMonitorMetricsService(
            "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://azure.com");
        azureMetrics.IncrementOrders("Production");
        Console.WriteLine("Azure Monitor метриката е изпратена.");
    }
}
```

---

[⬅️ Предишна](08-01-Observability-Telemetry-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-03-Observability-Telemetry-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
