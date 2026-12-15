[⬅️ Предишна](14-01-Observability-Distributed-Tracing-And-Telemetry-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-03-Observability-Distributed-Tracing-And-Telemetry-JavaScript.md)

---

# 🔷 14-02. Observability, Distributed Tracing & Telemetry — C# / .NET

**Резюме:** Продукционна имплементация на ключовите шаблони за наблюдаемост и разпределено проследяване в **C# / .NET 8+**. Покрива **W3C Trace Context Parser & Propagator** (`traceparent` валидация, генериране и предаване на контекст през `AsyncLocal<T>`), **Distributed Tracer & Structured Log Correlator** (йерархични Spans чрез `IDisposable` с автоматично инжектиране на `trace_id` и `span_id`), **RED Metrics & Percentile Histogram Calculator (`p50`, `p95`, `p99`)**, **SLO & Error Budget Burn-Rate Evaluator**, нативните .NET инструменти (**`System.Diagnostics.Activity`**, **`System.Diagnostics.Metrics.Meter`**, **OpenTelemetry .NET**, **Serilog**) и изолирани **xUnit** тестове.

---

## 1. W3C Trace Context Parser & Distributed Tracer (`AsyncLocal<T>`)

В .NET рантайма W3C Trace Context е вграден директно чрез `System.Diagnostics.Activity`. По-долу е чиста продукционна имплементация на целия механизъм, показваща как `AsyncLocal<T>` пази контекста през `async/await` граници и как се изгражда йерархията от Spans:

```csharp
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;

namespace DevLibrary.Architecture.Observability;

public sealed record TraceContext(
    string TraceId,
    string SpanId,
    string TraceFlags = "01",
    string Version = "00")
{
    private static readonly Regex TraceparentRegex = new(
        @"^(?<version>[0-9a-f]{2})-(?<traceId>[0-9a-f]{32})-(?<spanId>[0-9a-f]{16})-(?<flags>[0-9a-f]{2})$",
        RegexOptions.Compiled);

    public bool IsSampled => (Convert.ToByte(TraceFlags, 16) & 0x01) == 0x01;

    public string ToTraceparent() => $"{Version}-{TraceId}-{SpanId}-{TraceFlags}";

    public static TraceContext FromTraceparent(string headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
            throw new FormatException("W3C traceparent хедърът не може да е празен.");

        var normalized = headerValue.Trim().ToLowerInvariant();
        var match = TraceparentRegex.Match(normalized);
        if (!match.Success)
            throw new FormatException($"Невалиден W3C traceparent формат: '{headerValue}'.");

        var version = match.Groups["version"].Value;
        if (version == "ff")
            throw new FormatException("Невалидна версия 'ff' в W3C traceparent.");

        var traceId = match.Groups["traceId"].Value;
        var spanId = match.Groups["spanId"].Value;
        if (traceId == new string('0', 32) || spanId == new string('0', 16))
            throw new FormatException("traceId и spanId не могат да бъдат изцяло нули.");

        return new TraceContext(traceId, spanId, match.Groups["flags"].Value, version);
    }
}

public sealed class SpanScope : IDisposable
{
    private readonly Action<SpanScope> _onComplete;
    private readonly long _startTimestamp;
    private bool _disposed;

    public string ServiceName { get; }
    public string OperationName { get; }
    public string TraceId { get; }
    public string SpanId { get; }
    public string? ParentSpanId { get; }
    public string Status { get; private set; } = "OK";
    public double DurationMs { get; private set; }
    public Dictionary<string, object?> Attributes { get; } = new();

    internal SpanScope(
        string serviceName,
        string operationName,
        string traceId,
        string spanId,
        string? parentSpanId,
        Action<SpanScope> onComplete)
    {
        ServiceName = serviceName;
        OperationName = operationName;
        TraceId = traceId;
        SpanId = spanId;
        ParentSpanId = parentSpanId;
        _onComplete = onComplete;
        _startTimestamp = Stopwatch.GetTimestamp();
    }

    public void RecordException(Exception ex)
    {
        Status = "ERROR";
        Attributes["error.type"] = ex.GetType().Name;
        Attributes["error.message"] = ex.Message;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        DurationMs = Stopwatch.GetElapsedTime(_startTimestamp).TotalMilliseconds;
        _onComplete(this);
    }
}

public sealed class DistributedTracer
{
    private static readonly AsyncLocal<TraceContext?> CurrentContext = new();
    private readonly ConcurrentQueue<SpanScope> _completedSpans = new();

    public string ServiceName { get; }
    public IReadOnlyCollection<SpanScope> CompletedSpans => _completedSpans.ToArray();

    public DistributedTracer(string serviceName)
    {
        ServiceName = serviceName;
    }

    private static string NewTraceId() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
    private static string NewSpanId() => Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();

    public SpanScope StartSpan(
        string operationName,
        IDictionary<string, string>? incomingHeaders = null)
    {
        var parentCtx = CurrentContext.Value;
        if (parentCtx is null && incomingHeaders is not null)
        {
            var raw = incomingHeaders.FirstOrDefault(
                kv => kv.Key.Equals("traceparent", StringComparison.OrdinalIgnoreCase)).Value;
            if (!string.IsNullOrWhiteSpace(raw))
                parentCtx = TraceContext.FromTraceparent(raw);
        }

        var traceId = parentCtx?.TraceId ?? NewTraceId();
        var parentSpanId = parentCtx?.SpanId;
        var spanId = NewSpanId();
        var flags = parentCtx?.TraceFlags ?? "01";

        var previous = CurrentContext.Value;
        CurrentContext.Value = new TraceContext(traceId, spanId, flags);

        return new SpanScope(ServiceName, operationName, traceId, spanId, parentSpanId, completed =>
        {
            CurrentContext.Value = previous;
            if (flags == "01")
                _completedSpans.Enqueue(completed);
        });
    }

    public static void InjectHeaders(IDictionary<string, string> headers)
    {
        var ctx = CurrentContext.Value;
        if (ctx is not null)
            headers["traceparent"] = ctx.ToTraceparent();
    }

    public string FormatCorrelatedLog(string level, string message, IReadOnlyDictionary<string, object?>? fields = null)
    {
        var ctx = CurrentContext.Value;
        var payload = new Dictionary<string, object?>
        {
            ["service"] = ServiceName,
            ["level"] = level.ToUpperInvariant(),
            ["message"] = message,
            ["trace_id"] = ctx?.TraceId,
            ["span_id"] = ctx?.SpanId
        };

        if (fields is not null)
        {
            foreach (var (key, value) in fields)
                payload[key] = value;
        }

        return JsonSerializer.Serialize(payload);
    }
}
```

---

## 2. RED Metrics Recorder & Percentile Calculator (`p50`, `p95`, `p99`)

Потокобезопасен колектор за **Rate**, **Errors** и персентили на латентността (**Duration**):

```csharp
public sealed record RedMetricsSnapshot(
    int TotalRequests,
    int ErrorRequests,
    double ErrorRate,
    double P50Ms,
    double P95Ms,
    double P99Ms);

public sealed class RedMetricsCollector
{
    private readonly List<double> _latenciesMs = new();
    private readonly object _sync = new();
    private int _errorCount;

    public void Record(double durationMs, bool isError = false)
    {
        if (durationMs < 0)
            throw new ArgumentOutOfRangeException(nameof(durationMs), "Латентността не може да е отрицателна.");

        lock (_sync)
        {
            _latenciesMs.Add(durationMs);
            if (isError) _errorCount++;
        }
    }

    private static double Percentile(double[] sorted, double p)
    {
        if (sorted.Length == 0) return 0.0;
        var rank = (int)Math.Ceiling((p / 100.0) * sorted.Length) - 1;
        var idx = Math.Clamp(rank, 0, sorted.Length - 1);
        return sorted[idx];
    }

    public RedMetricsSnapshot Snapshot()
    {
        double[] ordered;
        int errors;

        lock (_sync)
        {
            if (_latenciesMs.Count == 0)
                return new RedMetricsSnapshot(0, 0, 0.0, 0.0, 0.0, 0.0);

            ordered = _latenciesMs.ToArray();
            errors = _errorCount;
        }

        Array.Sort(ordered);
        var total = ordered.Length;

        return new RedMetricsSnapshot(
            TotalRequests: total,
            ErrorRequests: errors,
            ErrorRate: (double)errors / total,
            P50Ms: Percentile(ordered, 50.0),
            P95Ms: Percentile(ordered, 95.0),
            P99Ms: Percentile(ordered, 99.0));
    }
}
```

---

## 3. SLO & Error Budget Burn-Rate Evaluator

Изчислява оставащия **Error Budget** и **Burn Rate** за SRE Alerting:

```csharp
public sealed record SloEvaluation(
    double SloTarget,
    double ObservedAvailability,
    double ErrorBudgetTotal,
    double ErrorBudgetRemainingRatio,
    double BurnRate,
    bool IsBudgetExhausted);

public static class SloEvaluator
{
    public static SloEvaluation Evaluate(double sloTarget, long totalRequests, long failedRequests)
    {
        if (sloTarget <= 0.0 || sloTarget >= 1.0)
            throw new ArgumentOutOfRangeException(nameof(sloTarget), "SLO целта трябва да е между 0 и 1.");
        if (totalRequests <= 0)
            throw new ArgumentOutOfRangeException(nameof(totalRequests), "Общият брой заявки трябва да е > 0.");

        var allowedErrorRate = 1.0 - sloTarget;
        var observedErrorRate = (double)failedRequests / totalRequests;
        var observedAvailability = 1.0 - observedErrorRate;

        var consumedRatio = observedErrorRate / allowedErrorRate;
        var remainingRatio = Math.Max(0.0, 1.0 - consumedRatio);

        return new SloEvaluation(
            SloTarget: sloTarget,
            ObservedAvailability: observedAvailability,
            ErrorBudgetTotal: allowedErrorRate,
            ErrorBudgetRemainingRatio: remainingRatio,
            BurnRate: consumedRatio,
            IsBudgetExhausted: observedErrorRate > allowedErrorRate);
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **`System.Diagnostics.Activity` & `ActivitySource`:** Вграденият в .NET BCL (Base Class Library) механизъм за Distributed Tracing, който поддържа W3C `traceparent` и `tracestate` без външни зависимости. `HttpClient` и ASP.NET Core автоматично инжектират и извличат тези хедъри.
* **`System.Diagnostics.Metrics.Meter`:** Високопроизводителното вградено API за `Counter<T>`, `Histogram<T>` и `ObservableGauge<T>`, директно съвместимо с Prometheus и OpenTelemetry.
* **OpenTelemetry .NET (`OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`):** Свързва `ActivitySource` и `Meter` към OTLP Collector (Jaeger, Tempo, Grafana, Datadog).
* **Serilog (`Serilog.Enrichers.Span`):** Автоматично обогатява всеки структуриран JSON лог запис с `TraceId` и `SpanId` от активния `Activity.Current`.

---

## 5. Unit Тестове (xUnit)

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace DevLibrary.Architecture.Observability.Tests;

public sealed class ObservabilityPatternsTests
{
    [Fact]
    public async Task W3cTraceparent_PropagatesAcrossAsyncAndServiceBoundaries()
    {
        var gateway = new DistributedTracer("api-gateway");
        var paymentSvc = new DistributedTracer("payment-service");

        var wireHeaders = new Dictionary<string, string>();
        string rootTraceId;
        string rootSpanId;
        string childTraceId;
        string childSpanId;
        string? childParentSpanId;

        using (var rootSpan = gateway.StartSpan("POST /payments"))
        {
            rootTraceId = rootSpan.TraceId;
            rootSpanId = rootSpan.SpanId;

            await Task.Delay(5);
            DistributedTracer.InjectHeaders(wireHeaders);
            Assert.True(wireHeaders.ContainsKey("traceparent"));

            // Втори микросървис приема хедъра и изпълнява асинхронна операция
            using var childSpan = paymentSvc.StartSpan("ChargeCard", incomingHeaders: wireHeaders);
            await Task.Delay(5);

            var logJson = paymentSvc.FormatCorrelatedLog("info", "Payment captured",
                new Dictionary<string, object?> { ["amount"] = 149.90 });

            using var doc = JsonDocument.Parse(logJson);
            Assert.Equal(rootTraceId, doc.RootElement.GetProperty("trace_id").GetString());
            Assert.Equal(childSpan.SpanId, doc.RootElement.GetProperty("span_id").GetString());

            childTraceId = childSpan.TraceId;
            childSpanId = childSpan.SpanId;
            childParentSpanId = childSpan.ParentSpanId;
        }

        Assert.Equal(rootTraceId, childTraceId);
        Assert.Equal(rootSpanId, childParentSpanId);
        Assert.NotEqual(rootSpanId, childSpanId);
    }

    [Fact]
    public void TraceContext_ThrowsFormatException_OnInvalidHeader()
    {
        Assert.Throws<FormatException>(() =>
            TraceContext.FromTraceparent("00-00000000000000000000000000000000-00f067aa0ba902b7-01"));

        Assert.Throws<FormatException>(() =>
            TraceContext.FromTraceparent("malformed-header"));
    }

    [Fact]
    public void RedMetricsCollector_ComputesTailPercentilesAccurately()
    {
        var collector = new RedMetricsCollector();

        for (var i = 0; i < 95; i++)
            collector.Record(10.0 + (i % 10), isError: false);

        for (var i = 0; i < 4; i++)
            collector.Record(85.0, isError: false);

        collector.Record(420.0, isError: true);

        var snap = collector.Snapshot();
        Assert.Equal(100, snap.TotalRequests);
        Assert.Equal(1, snap.ErrorRequests);
        Assert.Equal(0.01, snap.ErrorRate, precision: 4);
        Assert.True(snap.P50Ms <= 20.0);
        Assert.Equal(85.0, snap.P95Ms);
        Assert.Equal(420.0, snap.P99Ms);
    }

    [Fact]
    public void SloEvaluator_DetectsHealthyAndExhaustedErrorBudgets()
    {
        // SLO = 99.9% -> позволени 0.1% грешки
        var healthy = SloEvaluator.Evaluate(sloTarget: 0.999, totalRequests: 10_000, failedRequests: 3);
        Assert.False(healthy.IsBudgetExhausted);
        Assert.Equal(0.3, healthy.BurnRate, precision: 4);
        Assert.Equal(0.7, healthy.ErrorBudgetRemainingRatio, precision: 4);

        var breached = SloEvaluator.Evaluate(sloTarget: 0.999, totalRequests: 10_000, failedRequests: 20);
        Assert.True(breached.IsBudgetExhausted);
        Assert.Equal(2.0, breached.BurnRate, precision: 4);
        Assert.Equal(0.0, breached.ErrorBudgetRemainingRatio, precision: 4);
    }
}
```

---

[⬅️ Предишна](14-01-Observability-Distributed-Tracing-And-Telemetry-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](14-03-Observability-Distributed-Tracing-And-Telemetry-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
