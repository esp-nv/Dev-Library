[⬅️ Предишна](11-01-API-Design-And-Communication-Protocols-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-03-API-Design-And-Communication-Protocols-JavaScript.md)

---

# 🔷 11-02. API Design & Communication Protocols — C# (.NET 8+)

**Резюме:** Продукционна имплементация на ключовите шаблони за проектиране на модерни API и комуникационни протоколи в **C# / .NET 8+**. Покрива **Idempotency Key Handler** (защита срещу дублирани `POST` операции с откриване на `422 Conflict` при променено тяло), **Opaque Cursor (Keyset) Pagination** с HMAC-SHA256 подпис срещу клиентска манипулация, **Webhook HMAC-SHA256 Signer & Verifier** със защита срещу **Replay Attacks** и **Timing Attacks** чрез `CryptographicOperations.FixedTimeEquals`, стандартизирани **RFC 9457 Problem Details** грешки, продукционни .NET инструменти (**ASP.NET Core Minimal APIs**, **Grpc.AspNetCore**, **HotChocolate GraphQL**) и **xUnit** тестове.

---

## 1. Idempotency Key Handler (Безопасни Повторения на `POST` Заявки)

Осигурява точно-веднъж изпълнение (`Exactly-Once`) при мрежови прекъсвания и повторения на мутиращи HTTP заявки чрез атомарно заключване по `Idempotency-Key` и SHA-256 хеш на каноничния payload:

```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DevLibrary.ApiDesign;

public sealed class IdempotencyConflictException(string message) : Exception(message);

public sealed record ApiResponse(int StatusCode, string JsonBody);

public sealed class IdempotencyProcessor
{
    private enum EntryState { InProgress, Completed }

    private sealed class IdempotencyRecord
    {
        public required string PayloadHash { get; init; }
        public required EntryState State { get; set; }
        public required DateTimeOffset ExpiresAt { get; set; }
        public ApiResponse? Response { get; set; }
    }

    private readonly TimeSpan _ttl;
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<string, IdempotencyRecord> _records = new(StringComparer.Ordinal);
    private readonly object _syncLock = new();

    public IdempotencyProcessor(TimeSpan? ttl = null, TimeProvider? timeProvider = null)
    {
        _ttl = ttl ?? TimeSpan.FromHours(24);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    private static string ComputePayloadHash(string rawJson)
    {
        using var doc = JsonDocument.Parse(rawJson);
        var canonical = JsonSerializer.Serialize(doc.RootElement);
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return Convert.ToHexString(hashBytes);
    }

    public async Task<(ApiResponse Response, bool IsReplayed)> ExecuteAsync(
        string idempotencyKey,
        string requestJson,
        Func<string, Task<ApiResponse>> handler,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("Idempotency-Key не може да бъде празен.", nameof(idempotencyKey));

        var payloadHash = ComputePayloadHash(requestJson);
        var now = _timeProvider.GetUtcNow();
        IdempotencyRecord record;

        lock (_syncLock)
        {
            if (_records.TryGetValue(idempotencyKey, out var existing) && existing.ExpiresAt > now)
            {
                if (!string.Equals(existing.PayloadHash, payloadHash, StringComparison.Ordinal))
                    throw new IdempotencyConflictException("Idempotency-Key вече е използван с различно тяло на заявката.");

                if (existing.State == EntryState.InProgress)
                    throw new IdempotencyConflictException("Заявка с този Idempotency-Key се обработва в момента.");

                return (existing.Response!, true);
            }

            record = new IdempotencyRecord
            {
                PayloadHash = payloadHash,
                State = EntryState.InProgress,
                ExpiresAt = now.Add(_ttl)
            };
            _records[idempotencyKey] = record;
        }

        try
        {
            var response = await handler(requestJson).ConfigureAwait(false);
            lock (_syncLock)
            {
                record.State = EntryState.Completed;
                record.Response = response;
                record.ExpiresAt = _timeProvider.GetUtcNow().Add(_ttl);
            }
            return (response, false);
        }
        catch
        {
            lock (_syncLock)
            {
                _records.Remove(idempotencyKey);
            }
            throw;
        }
    }
}
```

---

## 2. Opaque Cursor (Keyset) Pagination с HMAC-SHA256 Подпис

Кодира позицията (`CreatedAtUtc`, `Id`) в непрозрачен Base64URL токен и я подписва с `HMACSHA256`, като използва `CryptographicOperations.FixedTimeEquals` за проверка в константно време:

```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DevLibrary.ApiDesign;

public sealed class InvalidCursorException(string message) : Exception(message);

public sealed record OrderItem(string Id, DateTimeOffset CreatedAtUtc, decimal TotalAmount);

public sealed record CursorPosition(DateTimeOffset CreatedAtUtc, string Id);

public sealed record CursorPage<T>(IReadOnlyList<T> Items, string? NextCursor, bool HasMore);

public sealed class CursorPaginator
{
    private readonly byte[] _secret;

    public CursorPaginator(byte[] signingSecret)
    {
        if (signingSecret.Length < 16)
            throw new ArgumentException("Тайният ключ трябва да е поне 16 байта.", nameof(signingSecret));
        _secret = [.. signingSecret];
    }

    public string EncodeCursor(CursorPosition pos)
    {
        var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(new { ts = pos.CreatedAtUtc, id = pos.Id });
        var fullMac = HMACSHA256.HashData(_secret, jsonBytes);
        var shortMac = fullMac.AsSpan(0, 16);

        var combined = new byte[jsonBytes.Length + 1 + shortMac.Length];
        jsonBytes.CopyTo(combined, 0);
        combined[jsonBytes.Length] = (byte)'.';
        shortMac.CopyTo(combined.AsSpan(jsonBytes.Length + 1));

        return Convert.ToBase64String(combined)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public CursorPosition DecodeCursor(string cursor)
    {
        try
        {
            var base64 = cursor.Replace('-', '+').Replace('_', '/');
            var padding = (4 - base64.Length % 4) % 4;
            if (padding > 0) base64 += new string('=', padding);

            var decoded = Convert.FromBase64String(base64);
            var dotIndex = Array.LastIndexOf(decoded, (byte)'.');
            if (dotIndex <= 0 || decoded.Length - dotIndex - 1 != 16)
                throw new InvalidCursorException("Невалиден формат на курсора.");

            var jsonSpan = decoded.AsSpan(0, dotIndex);
            var providedMac = decoded.AsSpan(dotIndex + 1, 16);

            var expectedFullMac = HMACSHA256.HashData(_secret, jsonSpan);
            var expectedMac = expectedFullMac.AsSpan(0, 16);

            if (!CryptographicOperations.FixedTimeEquals(providedMac, expectedMac))
                throw new InvalidCursorException("Подписът на курсора е невалиден.");

            using var doc = JsonDocument.Parse(jsonSpan.ToArray());
            var ts = doc.RootElement.GetProperty("ts").GetDateTimeOffset();
            var id = doc.RootElement.GetProperty("id").GetString()!;
            return new CursorPosition(ts, id);
        }
        catch (InvalidCursorException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidCursorException($"Грешка при декодиране на курсора: {ex.Message}");
        }
    }

    public CursorPage<OrderItem> Paginate(IEnumerable<OrderItem> sortedDescendingItems, int limit, string? cursor = null)
    {
        if (limit <= 0) throw new ArgumentOutOfRangeException(nameof(limit), "Limit трябва да е > 0.");

        var startPos = cursor is not null ? DecodeCursor(cursor) : null;

        var filtered = sortedDescendingItems.Where(item =>
            startPos is null ||
            item.CreatedAtUtc < startPos.CreatedAtUtc ||
            (item.CreatedAtUtc == startPos.CreatedAtUtc && string.CompareOrdinal(item.Id, startPos.Id) < 0));

        var window = filtered.Take(limit + 1).ToList();
        var hasMore = window.Count > limit;
        var pageItems = hasMore ? window.Take(limit).ToList() : window;

        string? nextCursor = null;
        if (hasMore && pageItems.Count > 0)
        {
            var last = pageItems[^1];
            nextCursor = EncodeCursor(new CursorPosition(last.CreatedAtUtc, last.Id));
        }

        return new CursorPage<OrderItem>(pageItems, nextCursor, hasMore);
    }
}
```

---

## 3. Webhook HMAC-SHA256 Signer/Verifier & RFC 9457 `ProblemDetails`

Използва `TimeProvider` (вграден в .NET 8) за тестируема защита срещу **Replay Attacks** и `CryptographicOperations.FixedTimeEquals` срещу **Timing Attacks**:

```csharp
using System.Security.Cryptography;
using System.Text;

namespace DevLibrary.ApiDesign;

public sealed class WebhookVerificationException(string message) : Exception(message);

public sealed record ProblemDetailsDto(
    string Type,
    string Title,
    int Status,
    string Detail,
    string Instance,
    string? TraceId = null);

public sealed class WebhookSigner
{
    private readonly byte[] _secret;
    private readonly TimeSpan _tolerance;
    private readonly TimeProvider _timeProvider;

    public WebhookSigner(ReadOnlySpan<byte> secret, TimeSpan? tolerance = null, TimeProvider? timeProvider = null)
    {
        _secret = secret.ToArray();
        _tolerance = tolerance ?? TimeSpan.FromMinutes(5);
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public (string TimestampHeader, string SignatureHeader) Sign(ReadOnlySpan<byte> rawBody, long? unixTimestamp = null)
    {
        var ts = unixTimestamp ?? _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        var prefix = Encoding.UTF8.GetBytes(\$"{ts}.");

        var signedPayload = new byte[prefix.Length + rawBody.Length];
        prefix.CopyTo(signedPayload, 0);
        rawBody.CopyTo(signedPayload.AsSpan(prefix.Length));

        var hash = HMACSHA256.HashData(_secret, signedPayload);
        var hex = Convert.ToHexString(hash).ToLowerInvariant();
        return (ts.ToString(), \$"v1={hex}");
    }

    public void Verify(ReadOnlySpan<byte> rawBody, string timestampHeader, string signatureHeader)
    {
        if (!long.TryParse(timestampHeader, out var ts))
            throw new WebhookVerificationException("Невалиден X-Timestamp header.");

        var now = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
        if (Math.Abs(now - ts) > (long)_tolerance.TotalSeconds)
            throw new WebhookVerificationException("Webhook timestamp е извън допустимия прозорец (Replay защита).");

        var (_, expectedSignature) = Sign(rawBody, ts);

        var providedBytes = Encoding.UTF8.GetBytes(signatureHeader.Trim());
        var expectedBytes = Encoding.UTF8.GetBytes(expectedSignature);

        if (!CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes))
            throw new WebhookVerificationException("Невалиден HMAC-SHA256 подпис.");
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **ASP.NET Core Minimal APIs + `IProblemDetailsService`:** Вградена поддръжка на **RFC 9457 (`application/problem+json`)**, OpenAPI спецификация и високопроизводителен Kestrel HTTP/2 & HTTP/3 сървър.
* **Grpc.AspNetCore:** Първокласна интеграция на **gRPC** и **Protocol Buffers** в .NET с автоматично генериране на сървърни и клиентски класове от `.proto` файлове и поддръжка на Unary и Streaming RPC.
* **HotChocolate:** Водещата GraphQL платформа за .NET с вградени `DataLoader`-и, анализатори на сложността на заявките и стриктно типово генериране от C# класове.

---

## 5. Unit Тестове (`xUnit`)

```csharp
using System.Text;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace DevLibrary.ApiDesign.Tests;

public sealed class ApiDesignPatternsTests
{
    [Fact]
    public async Task IdempotencyProcessor_ReplaysResponseAndBlocksPayloadChange()
    {
        var processor = new IdempotencyProcessor();
        var calls = 0;

        Task<ApiResponse> ChargeAsync(string json)
        {
            calls++;
            return Task.FromResult(new ApiResponse(201, """{"paymentId":"pay_777"}"""));
        }

        var (resp1, replayed1) = await processor.ExecuteAsync("idem-key-01", """{"amount":50}""", ChargeAsync);
        Assert.Equal(201, resp1.StatusCode);
        Assert.False(replayed1);
        Assert.Equal(1, calls);

        // Повторение със същия ключ и същия payload -> кеширан отговор
        var (resp2, replayed2) = await processor.ExecuteAsync("idem-key-01", """{"amount":50}""", ChargeAsync);
        Assert.Equal(resp1, resp2);
        Assert.True(replayed2);
        Assert.Equal(1, calls);

        // Същият ключ с различна сума -> IdempotencyConflictException
        await Assert.ThrowsAsync<IdempotencyConflictException>(() =>
            processor.ExecuteAsync("idem-key-01", """{"amount":500}""", ChargeAsync));
    }

    [Fact]
    public void CursorPaginator_PaginatesReliablyAndDetectsTampering()
    {
        var paginator = new CursorPaginator(Encoding.UTF8.GetBytes("secret-signing-key-dotnet-2026"));
        var baseTime = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        OrderItem[] items =
        [
            new OrderItem("ord-3", baseTime.AddMinutes(3), 30m),
            new OrderItem("ord-2", baseTime.AddMinutes(2), 20m),
            new OrderItem("ord-1", baseTime.AddMinutes(1), 10m),
        ];

        var page1 = paginator.Paginate(items, limit: 2);
        Assert.Equal(["ord-3", "ord-2"], page1.Items.Select(x => x.Id));
        Assert.True(page1.HasMore);
        Assert.NotNull(page1.NextCursor);

        var page2 = paginator.Paginate(items, limit: 2, cursor: page1.NextCursor);
        Assert.Equal(["ord-1"], page2.Items.Select(x => x.Id));
        Assert.False(page2.HasMore);
        Assert.Null(page2.NextCursor);

        var tamperedCursor = page1.NextCursor![..^2] + "AA";
        Assert.Throws<InvalidCursorException>(() => paginator.Paginate(items, limit: 2, cursor: tamperedCursor));
    }

    [Fact]
    public void WebhookSigner_VerifiesSignatureAndBlocksReplayAttacks()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 12, 14, 14, 0, 0, TimeSpan.Zero));
        var signer = new WebhookSigner(Encoding.UTF8.GetBytes("whsec_dotnet_key_123456"), TimeSpan.FromMinutes(5), fakeTime);

        var body = """{"event":"invoice.paid"}"""u8;
        var (ts, sig) = signer.Sign(body);

        signer.Verify(body, ts, sig);

        // Replay атака след 6 минути
        fakeTime.Advance(TimeSpan.FromMinutes(6));
        Assert.Throws<WebhookVerificationException>(() => signer.Verify(body, ts, sig));
    }
}
```

---

[⬅️ Предишна](11-01-API-Design-And-Communication-Protocols-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](11-03-API-Design-And-Communication-Protocols-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
