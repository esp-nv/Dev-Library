[⬅️ Предишна](10-01-Observability-And-Distributed-Tracing-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-03-Observability-And-Distributed-Tracing-JavaScript.md)

---

# 🔷 10-02. Observability & Distributed Tracing — C# (.NET 8+)

**Резюме:** Продукционна имплементация на шаблоните за наблюдаемост и разпределено проследяване в **C# / .NET 8+**. .NET има уникално предимство в екосистемата: стандартите **OpenTelemetry** и **W3C Trace Context (`traceparent`)** са вградени директно в стандартната библиотека (`System.Diagnostics.Activity` и `System.Diagnostics.Metrics.Meter`) без външни зависимости в библиотечния код. Покрива **W3C Context Propagation** (`ActivityContext.TryParse`), **Distributed Tracing с `ActivitySource` и `ActivityListener`**, **Trace-Correlated Structured JSON Logger** (`Activity.Current`), **RED Metrics с `Meter` и `MeterListener`**, продукционни .NET инструменти (**OpenTelemetry .NET SDK**, **Serilog**, **Prometheus / Grafana**) и изолирани **xUnit** тестове.

---

## 1. W3C Trace Context (`traceparent`) & Distributed Tracing с `ActivitySource`

В .NET **`Activity` е еквивалентът на OpenTelemetry Span**, а **`ActivitySource` е еквивалентът на Tracer**. Благодарение на `AsyncLocal<Activity>` в runtime-а, `Activity.Current` автоматично се пренася през `async`/`await` вериги и поддържа вградения стандарт **W3C `traceparent`**:

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace DevLibrary.Observability;

public static class W3CTracePropagator
{
    public const string TraceParentHeader = "traceparent";
    public const string TraceStateHeader = "tracestate";

    /// <summary>
    /// Инжектира текущия W3C traceparent и tracestate в изходящи HTTP/Message headers.
    /// </summary>
    public static void Inject(Activity? activity, IDictionary<string, string> headers)
    {
        if (activity is null || string.IsNullOrEmpty(activity.Id))
            return;

        headers[TraceParentHeader] = activity.Id; // В .NET 5+ DefaultIdFormat е ActivityIdFormat.W3C
        if (!string.IsNullOrEmpty(activity.TraceStateString))
        {
            headers[TraceStateHeader] = activity.TraceStateString;
        }
    }

    /// <summary>
    /// Извлича входящ W3C ActivityContext от HTTP/Message headers.
    /// </summary>
    public static ActivityContext Extract(IReadOnlyDictionary<string, string> headers)
    {
        if (!headers.TryGetValue(TraceParentHeader, out var traceParent) ||
            string.IsNullOrWhiteSpace(traceParent))
        {
            return default;
        }

        headers.TryGetValue(TraceStateHeader, out var traceState);

        return ActivityContext.TryParse(traceParent, traceState, isRemote: true, out var context)
            ? context
            : default;
    }
}

public sealed class CheckoutTracingService : IDisposable
{
    private readonly ActivitySource _activitySource;

    public CheckoutTracingService(string serviceName = "DevLibrary.CheckoutService", string version = "1.0.0")
    {
        _activitySource = new ActivitySource(serviceName, version);
    }

    public string ProcessOrder(string orderId, decimal amount, IReadOnlyDictionary<string, string> incomingHeaders)
    {
        ActivityContext parentContext = W3CTracePropagator.Extract(incomingHeaders);

        using Activity? span = _activitySource.StartActivity(
            name: "ProcessOrder",
            kind: ActivityKind.Server,
            parentContext: parentContext);

        span?.SetTag("order.id", orderId);
        span?.SetTag("order.amount", amount);

        try
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Сумата трябва да е положителна.");
            }

            // Вътрешен child span (автоматично наследява Activity.Current като parent)
            using (Activity? dbSpan = _activitySource.StartActivity("db.insert_order", ActivityKind.Client))
            {
                dbSpan?.SetTag("db.system", "postgresql");
                dbSpan?.SetTag("db.operation", "INSERT");
            }

            span?.SetStatus(ActivityStatusCode.Ok);
            return $"CONFIRMED:{orderId}";
        }
        catch (Exception ex)
        {
            span?.SetStatus(ActivityStatusCode.Error, ex.Message);
            span?.AddEvent(new ActivityEvent("exception", tags: new ActivityTagsCollection
            {
                { "exception.type", ex.GetType().FullName },
                { "exception.message", ex.Message }
            }));
            throw;
        }
    }

    public void Dispose() => _activitySource.Dispose();
}
```

---

## 2. Trace-Correlated Structured JSON Logger

Автоматично прикачва `TraceId`, `SpanId` и `TraceFlags` от `Activity.Current` към всеки структуриран JSON лог ред, без разработчикът да ги подава ръчно:

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;

namespace DevLibrary.Observability;

public sealed class StructuredTraceLogger
{
    private readonly string _serviceName;
    private readonly List<string> _sink;

    public StructuredTraceLogger(string serviceName, List<string>? sink = null)
    {
        _serviceName = serviceName;
        _sink = sink ?? [];
    }

    public IReadOnlyList<string> Entries => _sink;

    public void Log(string level, string message, IReadOnlyDictionary<string, object?>? fields = null)
    {
        Activity? current = Activity.Current;

        var payload = new Dictionary<string, object?>
        {
            ["timestamp"] = DateTimeOffset.UtcNow.ToString("O"),
            ["level"] = level.ToUpperInvariant(),
            ["service"] = _serviceName,
            ["message"] = message,
            ["trace_id"] = current?.TraceId.ToString(),
            ["span_id"] = current?.SpanId.ToString(),
            ["sampled"] = current?.Recorded ?? false
        };

        if (fields is not null)
        {
            foreach (var (key, value) in fields)
            {
                payload[key] = value;
            }
        }

        _sink.Add(JsonSerializer.Serialize(payload));
    }
}
```

---

## 3. RED Metrics с `System.Diagnostics.Metrics.Meter`

Използва вградените в .NET `Counter<long>` (Rate & Errors) и `Histogram<double>` (Duration разпределение за изчисляване на P50/P95/P99 в Prometheus/OTel):

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace DevLibrary.Observability;

public sealed class HttpRedMetrics : IDisposable
{
    private readonly Meter _meter;
    private readonly Counter<long> _requestsTotal;
    private readonly Counter<long> _errorsTotal;
    private readonly Histogram<double> _requestDurationMs;

    public HttpRedMetrics(string meterName = "DevLibrary.Http.RedMetrics")
    {
        _meter = new Meter(meterName, "1.0.0");

        _requestsTotal = _meter.CreateCounter<long>(
            name: "http.server.requests",
            unit: "{request}",
            description: "Общ брой обработени HTTP заявки (Rate).");

        _errorsTotal = _meter.CreateCounter<long>(
            name: "http.server.errors",
            unit: "{error}",
            description: "Общ брой неуспешни HTTP заявки (Errors).");

        _requestDurationMs = _meter.CreateHistogram<double>(
            name: "http.server.duration",
            unit: "ms",
            description: "Време за изпълнение на HTTP заявките (Duration).");
    }

    public void RecordRequest(string route, int statusCode, double durationMs)
    {
        var tags = new TagList
        {
            { "http.route", route },
            { "http.status_code", statusCode }
        };

        _requestsTotal.Add(1, tags);
        _requestDurationMs.Record(durationMs, tags);

        if (statusCode >= 500)
        {
            _errorsTotal.Add(1, tags);
        }
    }

    public void Dispose() => _meter.Dispose();
}
```

---

## 4. Продукционни Инструменти в .NET 8+ Екосистемата

* **`OpenTelemetry.Extensions.Hosting` + `OpenTelemetry.Exporter.OpenTelemetryProtocol`:** Официалният .NET OpenTelemetry пакет, който се закача директно към вградените `ActivitySource` и `Meter` и експортира по **OTLP (gRPC/HTTP)** към **OTel Collector**, **Jaeger**, **Grafana Tempo** или **Azure Monitor**.
* **`OpenTelemetry.Instrumentation.AspNetCore` & `Http` & `SqlClient`:** Автоматична инструментация на входящи ASP.NET Core заявки, изходящи `HttpClient` повиквания (с автоматичен W3C `traceparent` header) и SQL заявки.
* **`Serilog` + `Serilog.Enrichers.Span`:** Структурирано JSON логване в .NET, което автоматично добавя `TraceId`, `SpanId` и `ParentId` от `Activity.Current` към всеки лог запис.

---

## 5. Unit Тестове (`xUnit` + `ActivityListener` + `MeterListener`)

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace DevLibrary.Observability.Tests;

public sealed class ObservabilityAndTracingTests
{
    [Fact]
    public void W3CTracePropagator_InjectsAndExtractsContextAcrossServices()
    {
        const string serviceName = "Test.CheckoutService";
        var recordedActivities = new List<Activity>();

        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == serviceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => recordedActivities.Add(activity)
        };
        ActivitySource.AddActivityListener(listener);

        // 1. Входящ W3C traceparent от API Gateway
        const string incomingTraceId = "4bf92f3577b34da6a3ce929d0e0e4736";
        const string incomingParentSpanId = "00f067aa0ba902b7";
        var headers = new Dictionary<string, string>
        {
            ["traceparent"] = \$"00-{incomingTraceId}-{incomingParentSpanId}-01"
        };

        using var service = new CheckoutTracingService(serviceName);
        string result = service.ProcessOrder("ORD-777", 99.50m, headers);

        Assert.Equal("CONFIRMED:ORD-777", result);
        Assert.Equal(2, recordedActivities.Count);

        Activity dbSpan = recordedActivities.Single(a => a.OperationName == "db.insert_order");
        Activity rootSpan = recordedActivities.Single(a => a.OperationName == "ProcessOrder");

        // И двата Span-а принадлежат на същия разпределен TraceId
        Assert.Equal(incomingTraceId, rootSpan.TraceId.ToString());
        Assert.Equal(incomingTraceId, dbSpan.TraceId.ToString());
        Assert.Equal(incomingParentSpanId, rootSpan.ParentSpanId.ToString());
        Assert.Equal(rootSpan.SpanId, dbSpan.ParentSpanId);
        Assert.Equal(ActivityStatusCode.Ok, rootSpan.Status);
    }

    [Fact]
    public async Task StructuredTraceLogger_AutomaticallyCorrelatesAsyncLogsWithActiveSpan()
    {
        using var source = new ActivitySource("Test.AsyncLogger");
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == "Test.AsyncLogger",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);

        var logger = new StructuredTraceLogger("payment-worker");
        string expectedTraceId;
        string expectedSpanId;

        using (Activity? span = source.StartActivity("ChargeCard"))
        {
            Assert.NotNull(span);
            expectedTraceId = span.TraceId.ToString();
            expectedSpanId = span.SpanId.ToString();

            await Task.Delay(5); // Симулираме асинхронна I/O операция
            logger.Log("info", "Плащането е авторизирано", new Dictionary<string, object?> { ["tx_id"] = "TX-9" });
        }

        Assert.Single(logger.Entries);
        using JsonDocument doc = JsonDocument.Parse(logger.Entries[0]);
        Assert.Equal(expectedTraceId, doc.RootElement.GetProperty("trace_id").GetString());
        Assert.Equal(expectedSpanId, doc.RootElement.GetProperty("span_id").GetString());
        Assert.Equal("TX-9", doc.RootElement.GetProperty("tx_id").GetString());
    }

    [Fact]
    public void HttpRedMetrics_RecordsRateErrorsAndDurationHistogram()
    {
        const string meterName = "Test.Http.RedMetrics";
        long totalRequests = 0;
        long totalErrors = 0;
        var durations = new List<double>();

        using var meterListener = new MeterListener();
        meterListener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == meterName)
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        meterListener.SetMeasurementEventCallback<long>((instrument, measurement, _, _) =>
        {
            if (instrument.Name == "http.server.requests") totalRequests += measurement;
            if (instrument.Name == "http.server.errors") totalErrors += measurement;
        });
        meterListener.SetMeasurementEventCallback<double>((instrument, measurement, _, _) =>
        {
            if (instrument.Name == "http.server.duration") durations.Add(measurement);
        });
        meterListener.Start();

        using var metrics = new HttpRedMetrics(meterName);
        metrics.RecordRequest("/api/orders", 200, 18.4);
        metrics.RecordRequest("/api/orders", 201, 24.1);
        metrics.RecordRequest("/api/orders", 503, 512.7);

        Assert.Equal(3, totalRequests);
        Assert.Equal(1, totalErrors);
        Assert.Equal(3, durations.Count);
        Assert.Equal(512.7, durations.Max());
    }
}
```

---

[⬅️ Предишна](10-01-Observability-And-Distributed-Tracing-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-03-Observability-And-Distributed-Tracing-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
