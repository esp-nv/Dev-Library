[⬅️ Предишна](08-01-Rate-Limiting-And-Load-Shedding-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-03-Rate-Limiting-And-Load-Shedding-JavaScript.md)

---

# 🔷 08-02. Rate Limiting & Load Shedding — C# (.NET 8+)

**Резюме:** Продукционна имплементация на шаблоните за контрол на трафика и самозащита на сървъри в **C# / .NET 8+**. Покрива потокобезопасен **Token Bucket Rate Limiter** с `TimeProvider` и точно изчисляване на `RetryAfter`, **Sliding Window Counter** с $O(1)$ памет срещу Boundary Burst ефекта, **Priority-Based Adaptive Load Shedder (AIMD + Concurrency Limit)** за защита при претоварване, модерни .NET инструменти (**`System.Threading.RateLimiting`**, **ASP.NET Core Rate Limiting Middleware**, **Polly v8**) и изолирани **xUnit** тестове.

---

## 1. Token Bucket Rate Limiter (с Burst и `RetryAfter`)

Позволява кратки пикове до `Capacity`, докато дългосрочната скорост е ограничена до `RefillRatePerSecond`. Използва `TimeProvider` за детерминистично тестване:

```csharp
using System;
using System.Collections.Concurrent;

namespace DevLibrary.TrafficControl;

public sealed record RateLimitDecision(bool Allowed, double Remaining, TimeSpan RetryAfter);

public sealed class TokenBucketLimiter
{
    private sealed record BucketState(double Tokens, DateTimeOffset LastRefill);

    private readonly double _capacity;
    private readonly double _refillRatePerSecond;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, BucketState> _buckets = new();
    private readonly object _syncLock = new();

    public TokenBucketLimiter(
        double capacity,
        double refillRatePerSecond,
        TimeProvider? timeProvider = null)
    {
        if (capacity <= 0 || refillRatePerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Капацитетът и скоростта трябва да са > 0.");

        _capacity = capacity;
        _refillRatePerSecond = refillRatePerSecond;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public RateLimitDecision Allow(string key, double cost = 1.0)
    {
        if (cost <= 0)
            throw new ArgumentOutOfRangeException(nameof(cost), "cost трябва да е > 0.");

        lock (_syncLock)
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            BucketState state = _buckets.GetOrAdd(key, _ => new BucketState(_capacity, now));

            double elapsedSeconds = Math.Max(0.0, (now - state.LastRefill).TotalSeconds);
            double tokens = Math.Min(_capacity, state.Tokens + elapsedSeconds * _refillRatePerSecond);

            if (tokens >= cost)
            {
                tokens -= cost;
                _buckets[key] = new BucketState(tokens, now);
                return new RateLimitDecision(true, tokens, TimeSpan.Zero);
            }

            _buckets[key] = new BucketState(tokens, now);
            double deficit = cost - tokens;
            TimeSpan retryAfter = TimeSpan.FromSeconds(deficit / _refillRatePerSecond);
            return new RateLimitDecision(false, tokens, retryAfter);
        }
    }
}
```

---

## 2. Sliding Window Counter ($O(1)$ Памет)

Избягва двойния пик на границата между два фиксирани прозореца (**Boundary Burst**), като комбинира брояча на предишния и текущия прозорец спрямо изминалото време:

```csharp
using System;
using System.Collections.Concurrent;

namespace DevLibrary.TrafficControl;

public sealed class SlidingWindowCounterLimiter
{
    private sealed record WindowState(long CurrentWindowId, int CurrentCount, long PrevWindowId, int PrevCount);

    private readonly int _limit;
    private readonly TimeSpan _window;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, WindowState> _state = new();
    private readonly object _syncLock = new();

    public SlidingWindowCounterLimiter(
        int limit,
        TimeSpan window,
        TimeProvider? timeProvider = null)
    {
        if (limit <= 0 || window <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(limit), "limit и window трябва да са > 0.");

        _limit = limit;
        _window = window;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public RateLimitDecision Allow(string key)
    {
        lock (_syncLock)
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            long windowTicks = _window.Ticks;
            long nowTicks = now.UtcTicks;

            long windowId = nowTicks / windowTicks;
            long elapsedTicks = nowTicks % windowTicks;
            double elapsedRatio = (double)elapsedTicks / windowTicks;
            double prevWeight = 1.0 - elapsedRatio;

            WindowState current = _state.GetOrAdd(
                key,
                _ => new WindowState(windowId, 0, windowId - 1, 0));

            long currId = current.CurrentWindowId;
            int currCount = current.CurrentCount;
            int prevCount = current.PrevCount;

            if (currId != windowId)
            {
                prevCount = (currId == windowId - 1) ? currCount : 0;
                currId = windowId;
                currCount = 0;
            }

            double estimated = (prevCount * prevWeight) + currCount;
            if (estimated + 1.0 <= _limit)
            {
                currCount++;
                _state[key] = new WindowState(currId, currCount, windowId - 1, prevCount);
                double remaining = Math.Max(0.0, _limit - (estimated + 1.0));
                return new RateLimitDecision(true, remaining, TimeSpan.Zero);
            }

            _state[key] = new WindowState(currId, currCount, windowId - 1, prevCount);
            TimeSpan retryAfter = TimeSpan.FromTicks(Math.Max(1, windowTicks - elapsedTicks));
            return new RateLimitDecision(false, 0.0, retryAfter);
        }
    }
}
```

---

## 3. Priority-Based Adaptive Load Shedder (Concurrency + AIMD)

Защитава микросървиса при пиково натоварване чрез комбинация от **Concurrency Limiting (AIMD)** и **Priority Shedding** (`Critical`, `Normal`, `Low`):

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DevLibrary.TrafficControl;

public enum RequestPriority
{
    Critical = 1, // Плащания, автентикация
    Normal = 2,   // Стандартен потребителски трафик
    Low = 3       // Аналитика, фонови синхронизации
}

public sealed class LoadSheddingException(string message) : Exception(message);

public sealed class AdaptiveLoadShedder
{
    private double _limit;
    private readonly double _minLimit;
    private readonly double _maxLimit;
    private readonly TimeSpan _targetLatency;
    private readonly TimeProvider _timeProvider;
    private readonly object _syncLock = new();
    private int _inFlight;

    public AdaptiveLoadShedder(
        int initialLimit = 20,
        int minLimit = 4,
        int maxLimit = 200,
        TimeSpan? targetLatency = null,
        TimeProvider? timeProvider = null)
    {
        _limit = initialLimit;
        _minLimit = minLimit;
        _maxLimit = maxLimit;
        _targetLatency = targetLatency ?? TimeSpan.FromMilliseconds(150);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public int CurrentLimit
    {
        get { lock (_syncLock) return (int)_limit; }
    }

    public int InFlight
    {
        get { lock (_syncLock) return _inFlight; }
    }

    public async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> action,
        RequestPriority priority = RequestPriority.Normal,
        CancellationToken ct = default)
    {
        lock (_syncLock)
        {
            int limit = (int)_limit;
            if (_inFlight >= limit)
            {
                throw new LoadSheddingException($"Сървърът е претоварен (inFlight={_inFlight}, limit={limit}).");
            }

            double utilization = (double)_inFlight / Math.Max(1, limit);
            if (priority == RequestPriority.Low && utilization >= 0.70)
            {
                throw new LoadSheddingException($"Отхвърлена LOW заявка при {utilization:P0} натоварване.");
            }
            if (priority == RequestPriority.Normal && utilization >= 0.90)
            {
                throw new LoadSheddingException($"Отхвърлена NORMAL заявка при {utilization:P0} натоварване.");
            }

            _inFlight++;
        }

        long startTimestamp = _timeProvider.GetTimestamp();
        bool failed = false;
        try
        {
            return await action(ct).ConfigureAwait(false);
        }
        catch
        {
            failed = true;
            throw;
        }
        finally
        {
            TimeSpan duration = _timeProvider.GetElapsedTime(startTimestamp);
            lock (_syncLock)
            {
                _inFlight--;
                if (failed || duration > _targetLatency)
                {
                    // Multiplicative Decrease
                    _limit = Math.Max(_minLimit, _limit * 0.75);
                }
                else
                {
                    // Additive Increase
                    _limit = Math.Min(_maxLimit, _limit + 1.0);
                }
            }
        }
    }
}
```

---

## 4. Продукционни Инструменти в .NET 8+ Екосистемата

* **`System.Threading.RateLimiting`:** Вградена в .NET 7/8+ високопроизводителна библиотека без външни зависимости с готови имплементации: `TokenBucketRateLimiter`, `SlidingWindowRateLimiter`, `FixedWindowRateLimiter` и `ConcurrencyLimiter`.
* **ASP.NET Core Rate Limiting Middleware (`AddRateLimiter`):** Интегрира `System.Threading.RateLimiting` директно в HTTP pipeline-а на Kestrel с поддръжка на партициониране по `HttpContext` (User ID, IP, API Key), опашки с приоритет и персонализирани `OnRejected` отговори (`429 Too Many Requests` + `Retry-After`).
* **Polly v8 (`ResiliencePipeline`):** Включва модерни стратегии за Rate Limiting и Concurrency Limiting на ниво клиент или сървис с вградена OpenTelemetry телеметрия.

---

## 5. Unit Тестове (`xUnit` + `FakeTimeProvider`)

```csharp
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DevLibrary.TrafficControl.Tests;

public sealed class RateLimitingAndLoadSheddingTests
{
    [Fact]
    public void TokenBucket_AllowsBurst_AndCalculatesRetryAfter()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var limiter = new TokenBucketLimiter(capacity: 5, refillRatePerSecond: 2.0, timeProvider: fakeTime);

        // 1. Изразходваме целия burst от 5 жетона
        for (int i = 0; i < 5; i++)
        {
            Assert.True(limiter.Allow("client:42").Allowed);
        }

        // 2. 6-тата заявка е отхвърлена; при 2 жетона/сек чакаме 0.5 сек за 1 жетон
        RateLimitDecision denied = limiter.Allow("client:42");
        Assert.False(denied.Allowed);
        Assert.Equal(TimeSpan.FromSeconds(0.5), denied.RetryAfter);

        // 3. След 1.0 секунда се възстановяват 2 жетона
        fakeTime.Advance(TimeSpan.FromSeconds(1));
        Assert.True(limiter.Allow("client:42").Allowed);
        Assert.True(limiter.Allow("client:42").Allowed);
        Assert.False(limiter.Allow("client:42").Allowed);
    }

    [Fact]
    public void SlidingWindow_PreventsBoundaryBurst()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var limiter = new SlidingWindowCounterLimiter(limit: 10, window: TimeSpan.FromSeconds(10), timeProvider: fakeTime);

        // Изпращаме 10 заявки в края на първия прозорец (t = 9s)
        fakeTime.Advance(TimeSpan.FromSeconds(9));
        for (int i = 0; i < 10; i++)
        {
            Assert.True(limiter.Allow("ip:1.2.3.4").Allowed);
        }

        // Преминаваме в следващия прозорец (t = 11s -> 90% тегло от стария прозорец)
        // Оценен брой = 10 * 0.9 + 0 = 9.0 -> позволена е само 1 нова заявка вместо 10!
        fakeTime.Advance(TimeSpan.FromSeconds(2));
        Assert.True(limiter.Allow("ip:1.2.3.4").Allowed);
        Assert.False(limiter.Allow("ip:1.2.3.4").Allowed);
    }

    [Fact]
    public async Task AdaptiveLoadShedder_PrioritizesCritical_AndAdaptsAimd()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var shedder = new AdaptiveLoadShedder(
            initialLimit: 10,
            minLimit: 4,
            maxLimit: 50,
            targetLatency: TimeSpan.FromMilliseconds(100),
            timeProvider: fakeTime);

        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Заемаме 7 от 10 слота (70% натоварване)
        var workers = Enumerable.Range(0, 7).Select(_ => shedder.ExecuteAsync(async _ =>
        {
            if (shedder.InFlight == 7)
                entered.TrySetResult();
            await release.Task;
            return true;
        }, RequestPriority.Critical)).ToArray();

        await entered.Task;

        // При 70% натоварване LOW се отхвърля, но NORMAL минава
        await Assert.ThrowsAsync<LoadSheddingException>(() =>
            shedder.ExecuteAsync(_ => Task.FromResult(1), RequestPriority.Low));

        int ok = await shedder.ExecuteAsync(_ => Task.FromResult(42), RequestPriority.Normal);
        Assert.Equal(42, ok);

        // Симулираме висока латентност (500ms > 100ms) -> AIMD намалява лимита (10 * 0.75 = 7)
        fakeTime.Advance(TimeSpan.FromMilliseconds(500));
        release.SetResult();
        await Task.WhenAll(workers);

        Assert.True(shedder.CurrentLimit < 10);
    }
}
```

---

[⬅️ Предишна](08-01-Rate-Limiting-And-Load-Shedding-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](08-03-Rate-Limiting-And-Load-Shedding-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
