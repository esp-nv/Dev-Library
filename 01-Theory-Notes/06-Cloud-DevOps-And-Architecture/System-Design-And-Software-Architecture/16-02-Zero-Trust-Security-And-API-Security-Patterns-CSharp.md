[⬅️ Предишна](16-01-Zero-Trust-Security-And-API-Security-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-03-Zero-Trust-Security-And-API-Security-Patterns-JavaScript.md)

---

# 🔷 16-02. Zero-Trust Security, OAuth2/OIDC & API Security Patterns — C# / .NET 8+

**Резюме:** Продукционна имплементация на ключовите шаблони за **Zero-Trust Security и API защита** в **C# / .NET 8+**. Покрива **Strict JWT Validator (Algorithm Pinning, Key Rotation по `kid`, валидация на `iss`/`aud`/`exp`/`nbf`)**, **ABAC Policy Engine (Attribute-Based Access Control с Fail-Closed гаранция и защита срещу BOLA/IDOR)**, **HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay прозорец и `CryptographicOperations.FixedTimeEquals` срещу Timing Side-Channel атаки)**, продукционни .NET инструменти (**Microsoft.AspNetCore.Authentication.JwtBearer**, **Duende IdentityServer / OpenIddict**, **IAuthorizationHandler**, **YARP Reverse Proxy**) и изолирани **xUnit** тестове.

---

## 1. Strict JWT Validator (Algorithm Pinning & Key Rotation по `kid`)

Имплементира криптографска верификация на JWT чрез стандартните класове в `System.Security.Cryptography` и `System.Text.Json`, като блокира атаки тип `"alg": "none"`, Key Confusion и изтекли/подправени токени:

```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace DevLibrary.Security.ZeroTrust;

public sealed class SecurityValidationException(string message, Exception? inner = null)
    : Exception(message, inner);

internal static class Base64UrlCodec
{
    public static string Encode(ReadOnlySpan<byte> data) =>
        Convert.ToBase64String(data)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    public static byte[] Decode(string segment)
    {
        var padded = segment.Replace('-', '+').Replace('_', '/');
        var mod = padded.Length % 4;
        if (mod > 0)
        {
            padded = padded.PadRight(padded.Length + (4 - mod), '=');
        }
        return Convert.FromBase64String(padded);
    }
}

public sealed record VerifiedJwtClaims(
    string Subject,
    string Issuer,
    IReadOnlyList<string> Audiences,
    IReadOnlyList<string> Scopes,
    long IssuedAt,
    long NotBefore,
    long ExpiresAt,
    IReadOnlyDictionary<string, JsonElement> RawClaims);

public sealed class StrictJwtService
{
    private static readonly HashSet<string> AllowedAlgorithms = new(StringComparer.Ordinal) { "HS256" };

    private readonly Dictionary<string, byte[]> _keyring;
    private readonly string _activeKid;
    private readonly string _expectedIssuer;
    private readonly string _expectedAudience;
    private readonly long _clockSkewSeconds;

    public StrictJwtService(
        IReadOnlyDictionary<string, byte[]> keyring,
        string activeKid,
        string expectedIssuer,
        string expectedAudience,
        long clockSkewSeconds = 30)
    {
        if (!keyring.ContainsKey(activeKid))
            throw new ArgumentException($"Активният ключ '{activeKid}' липсва в keyring.", nameof(activeKid));

        _keyring = keyring.ToDictionary(k => k.Key, v => v.Value.ToArray(), StringComparer.Ordinal);
        _activeKid = activeKid;
        _expectedIssuer = expectedIssuer;
        _expectedAudience = expectedAudience;
        _clockSkewSeconds = clockSkewSeconds;
    }

    public string IssueToken(
        string subject,
        IEnumerable<string> scopes,
        long ttlSeconds = 900,
        IReadOnlyDictionary<string, object>? extraClaims = null,
        DateTimeOffset? now = null)
    {
        var currentTs = (now ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        var header = new Dictionary<string, object>
        {
            ["alg"] = "HS256",
            ["typ"] = "JWT",
            ["kid"] = _activeKid
        };

        var payload = new Dictionary<string, object>
        {
            ["iss"] = _expectedIssuer,
            ["aud"] = _expectedAudience,
            ["sub"] = subject,
            ["iat"] = currentTs,
            ["nbf"] = currentTs,
            ["exp"] = currentTs + ttlSeconds,
            ["scope"] = string.Join(' ', scopes)
        };

        if (extraClaims is not null)
        {
            foreach (var kv in extraClaims)
            {
                payload[kv.Key] = kv.Value;
            }
        }

        var encodedHeader = Base64UrlCodec.Encode(JsonSerializer.SerializeToUtf8Bytes(header));
        var encodedPayload = Base64UrlCodec.Encode(JsonSerializer.SerializeToUtf8Bytes(payload));
        var signingInput = Encoding.ASCII.GetBytes($"{encodedHeader}.{encodedPayload}");

        var signature = HMACSHA256.HashData(_keyring[_activeKid], signingInput);
        return $"{encodedHeader}.{encodedPayload}.{Base64UrlCodec.Encode(signature)}";
    }

    public VerifiedJwtClaims VerifyToken(string token, DateTimeOffset? now = null)
    {
        var parts = token.Split('.');
        if (parts.Length != 3)
            throw new SecurityValidationException("Невалидна JWT структура (очакват се 3 сегмента).");

        Dictionary<string, JsonElement>? header;
        Dictionary<string, JsonElement>? payload;
        byte[] providedSig;

        try
        {
            header = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Base64UrlCodec.Decode(parts[0]));
            payload = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(Base64UrlCodec.Decode(parts[1]));
            providedSig = Base64UrlCodec.Decode(parts[2]);
        }
        catch (Exception ex)
        {
            throw new SecurityValidationException("Неуспешно декодиране на JWT сегментите.", ex);
        }

        if (header is null || payload is null)
            throw new SecurityValidationException("Празен JWT header или payload.");

        var alg = header.TryGetValue("alg", out var algEl) && algEl.ValueKind == JsonValueKind.String
            ? algEl.GetString()
            : null;

        if (alg is null || !AllowedAlgorithms.Contains(alg))
            throw new SecurityValidationException($"Забранен или неподдържан алгоритъм: '{alg}'.");

        var kid = header.TryGetValue("kid", out var kidEl) && kidEl.ValueKind == JsonValueKind.String
            ? kidEl.GetString()
            : null;

        if (kid is null || !_keyring.TryGetValue(kid, out var signingKey))
            throw new SecurityValidationException($"Непознат или липсващ Key ID (kid): '{kid}'.");

        var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
        var expectedSig = HMACSHA256.HashData(signingKey, signingInput);

        // Constant-time сравнение на подписа срещу Timing Side-Channel атаки
        if (!CryptographicOperations.FixedTimeEquals(expectedSig, providedSig))
            throw new SecurityValidationException("Невалиден криптографски подпис на JWT токена.");

        if (!payload.TryGetValue("iss", out var issEl) || issEl.GetString() != _expectedIssuer)
            throw new SecurityValidationException("Невалиден Issuer (iss).");

        var audiences = ExtractAudiences(payload);
        if (!audiences.Contains(_expectedAudience, StringComparer.Ordinal))
            throw new SecurityValidationException("Невалиден Audience (aud).");

        var currentTs = (now ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        if (!payload.TryGetValue("exp", out var expEl) || !expEl.TryGetInt64(out var exp))
            throw new SecurityValidationException("Липсващ или невалиден 'exp' claim.");

        var nbf = payload.TryGetValue("nbf", out var nbfEl) && nbfEl.TryGetInt64(out var parsedNbf) ? parsedNbf : 0L;
        var iat = payload.TryGetValue("iat", out var iatEl) && iatEl.TryGetInt64(out var parsedIat) ? parsedIat : 0L;

        if (currentTs >= exp + _clockSkewSeconds)
            throw new SecurityValidationException("JWT токенът е изтекъл (exp).");

        if (currentTs < nbf - _clockSkewSeconds)
            throw new SecurityValidationException("JWT токенът все още не е активен (nbf).");

        var sub = payload.TryGetValue("sub", out var subEl) ? subEl.GetString() ?? string.Empty : string.Empty;
        var scopes = payload.TryGetValue("scope", out var scopeEl) && scopeEl.ValueKind == JsonValueKind.String
            ? (scopeEl.GetString() ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            : [];

        return new VerifiedJwtClaims(sub, _expectedIssuer, audiences, scopes, iat, nbf, exp, payload);
    }

    private static List<string> ExtractAudiences(IReadOnlyDictionary<string, JsonElement> payload)
    {
        if (!payload.TryGetValue("aud", out var audEl))
            return [];

        if (audEl.ValueKind == JsonValueKind.String && audEl.GetString() is { } singleAud)
            return [singleAud];

        if (audEl.ValueKind == JsonValueKind.Array)
            return audEl.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.String)
                .Select(e => e.GetString()!)
                .ToList();

        return [];
    }
}
```

---

## 2. ABAC Policy Engine (Fail-Closed & BOLA / IDOR Protection)

Оценява атрибути на субекта, ресурса, действието и средата с **Explicit DENY** приоритет и **Fail-Closed (Deny-by-Default)** поведение:

```csharp
namespace DevLibrary.Security.ZeroTrust;

public enum PolicyEffect
{
    Allow,
    Deny
}

public sealed record AccessRequest(
    IReadOnlyDictionary<string, object> Subject,
    IReadOnlyDictionary<string, object> Resource,
    string Action,
    IReadOnlyDictionary<string, object>? Environment = null)
{
    public IReadOnlyDictionary<string, object> Env { get; } =
        Environment ?? new Dictionary<string, object>();
}

public sealed record PolicyRule(
    string Name,
    PolicyEffect Effect,
    Func<AccessRequest, bool> Condition);

public sealed record PolicyDecision(bool IsAllowed, string Reason);

public sealed class AbacPolicyEngine
{
    private readonly List<PolicyRule> _rules = [];

    public void AddRule(PolicyRule rule) => _rules.Add(rule);

    public PolicyDecision Evaluate(AccessRequest request)
    {
        string? matchedAllow = null;

        foreach (var rule in _rules)
        {
            if (rule.Condition(request))
            {
                if (rule.Effect == PolicyEffect.Deny)
                    return new PolicyDecision(false, $"DENIED by rule '{rule.Name}'");

                matchedAllow ??= rule.Name;
            }
        }

        return matchedAllow is not null
            ? new PolicyDecision(true, $"ALLOWED by rule '{matchedAllow}'")
            : new PolicyDecision(false, "DENIED by default (Fail-Closed)");
    }
}
```

---

## 3. HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay Protection)

Подписва и верифицира Webhook заявки с защита срещу Replay атаки и Timing Side-Channel уязвимости:

```csharp
using System.Security.Cryptography;
using System.Text;

namespace DevLibrary.Security.ZeroTrust;

public sealed class WebhookSignatureVerifier
{
    private readonly byte[] _secret;
    private readonly long _maxAgeSeconds;

    public WebhookSignatureVerifier(byte[] sharedSecret, long maxAgeSeconds = 300)
    {
        if (sharedSecret is null || sharedSecret.Length == 0)
            throw new ArgumentException("Webhook тайният ключ не може да е празен.", nameof(sharedSecret));

        _secret = sharedSecret.ToArray();
        _maxAgeSeconds = maxAgeSeconds;
    }

    public string Sign(ReadOnlySpan<byte> rawBody, long timestamp)
    {
        var digestHex = ComputeHexDigest(rawBody, timestamp);
        return $"t={timestamp},v1={digestHex}";
    }

    public bool Verify(ReadOnlySpan<byte> rawBody, string? signatureHeader, DateTimeOffset? now = null)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader))
            throw new SecurityValidationException("Липсва X-Webhook-Signature хедър.");

        var parts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var item in signatureHeader.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = item.IndexOf('=');
            if (idx > 0)
            {
                parts[item[..idx].Trim()] = item[(idx + 1)..].Trim();
            }
        }

        if (!parts.TryGetValue("t", out var tsStr) || !parts.TryGetValue("v1", out var providedHex))
            throw new SecurityValidationException("Невалиден формат на X-Webhook-Signature.");

        if (!long.TryParse(tsStr, out var timestamp))
            throw new SecurityValidationException("Невалиден timestamp в подписа.");

        var currentTs = (now ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        if (Math.Abs(currentTs - timestamp) > _maxAgeSeconds)
            throw new SecurityValidationException("Webhook заявката е извън допустимия времеви прозорец (Replay защита).");

        var expectedHex = ComputeHexDigest(rawBody, timestamp);
        var expectedBytes = Encoding.ASCII.GetBytes(expectedHex);
        var providedBytes = Encoding.ASCII.GetBytes(providedHex.ToLowerInvariant());

        if (!CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
            throw new SecurityValidationException("Невалиден HMAC-SHA256 подпис на Webhook заявката.");

        return true;
    }

    private string ComputeHexDigest(ReadOnlySpan<byte> rawBody, long timestamp)
    {
        var prefix = Encoding.ASCII.GetBytes($"{timestamp}.");
        var payload = new byte[prefix.Length + rawBody.Length];
        prefix.CopyTo(payload, 0);
        rawBody.CopyTo(payload.AsSpan(prefix.Length));

        var hash = HMACSHA256.HashData(_secret, payload);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **`Microsoft.AspNetCore.Authentication.JwtBearer`:** Автоматично извлича и кешира `/.well-known/openid-configuration` и `jwks_uri`, валидира асиметрични подписи (`RS256`, `ES256`) и интегрира claims директно в `HttpContext.User`.
* **Resource-Based Authorization (`IAuthorizationHandler<TRequirement, TResource>`):** Стандартният механизъм в ASP.NET Core за защита срещу **BOLA / IDOR**, който проверява правата върху конкретния зареден домейн обект (`Invoice`, `Document`) преди връщане на отговор.
* **Duende IdentityServer / OpenIddict:** Продукционни OAuth 2.1 и OpenID Connect сървъри за .NET с вградена поддръжка за PKCE, DPoP, Token Exchange (RFC 8693) и автоматична ротация на ключове.
* **Certificate Authentication (`Microsoft.AspNetCore.Authentication.Certificate`) & YARP:** Валидация на клиентски X.509 сертификати при **mTLS** комуникация между микросървиси.

---

## 5. Unit Тестове (`xUnit`)

```csharp
using System.Text;
using System.Text.Json;
using Xunit;

namespace DevLibrary.Security.ZeroTrust.Tests;

public sealed class ZeroTrustSecurityTests
{
    [Fact]
    public void JwtValidation_EnforcesAlgorithmPinning_AndKeyRotation()
    {
        var keyring = new Dictionary<string, byte[]>
        {
            ["key-2026-01"] = "super-secret-signing-key-v1-32bytes!"u8.ToArray(),
            ["key-2026-02"] = "rotated-signing-key-v2-32bytes-new!"u8.ToArray()
        };

        var jwtSvc = new StrictJwtService(
            keyring,
            activeKid: "key-2026-02",
            expectedIssuer: "devlibrary.io",
            expectedAudience: "billing-api");

        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(1_700_000_000);
        var token = jwtSvc.IssueToken(
            subject: "user-77",
            scopes: ["invoices:read"],
            ttlSeconds: 600,
            now: issuedAt);

        var claims = jwtSvc.VerifyToken(token, issuedAt.AddSeconds(100));
        Assert.Equal("user-77", claims.Subject);
        Assert.Contains("invoices:read", claims.Scopes);

        // Атака с подмяна на алгоритъма на "none" трябва да бъде отхвърлена
        var segments = token.Split('.');
        var noneHeader = Base64UrlCodec.Encode(
            JsonSerializer.SerializeToUtf8Bytes(new { alg = "none", typ = "JWT" }));
        var forgedNone = \$"{noneHeader}.{segments[1]}.";

        var algEx = Assert.Throws<SecurityValidationException>(
            () => jwtSvc.VerifyToken(forgedNone, issuedAt.AddSeconds(100)));
        Assert.Contains("Забранен или неподдържан алгоритъм", algEx.Message);

        // Изтекъл токен трябва да бъде отхвърлен
        var expEx = Assert.Throws<SecurityValidationException>(
            () => jwtSvc.VerifyToken(token, issuedAt.AddSeconds(700)));
        Assert.Contains("изтекъл", expEx.Message);
    }

    [Fact]
    public void AbacEngine_PreventsBola_AndEnforcesExplicitDeny()
    {
        var engine = new AbacPolicyEngine();

        engine.AddRule(new PolicyRule(
            Name: "deny-untrusted-ip-for-confidential",
            Effect: PolicyEffect.Deny,
            Condition: r =>
                r.Resource.TryGetValue("classification", out var cls) && cls.Equals("confidential") &&
                (!r.Env.TryGetValue("is_corporate_vpn", out var vpn) || vpn is not true)));

        engine.AddRule(new PolicyRule(
            Name: "allow-owner-same-tenant",
            Effect: PolicyEffect.Allow,
            Condition: r =>
                r.Action == "read" &&
                Equals(r.Subject.GetValueOrDefault("tenant_id"), r.Resource.GetValueOrDefault("tenant_id")) &&
                Equals(r.Subject.GetValueOrDefault("user_id"), r.Resource.GetValueOrDefault("owner_id"))));

        var resource = new Dictionary<string, object>
        {
            ["id"] = "doc-9",
            ["owner_id"] = "u-1",
            ["tenant_id"] = "t-acme",
            ["classification"] = "confidential"
        };

        // 1. Собственик през корпоративен VPN -> ALLOW
        var okDecision = engine.Evaluate(new AccessRequest(
            Subject: new Dictionary<string, object> { ["user_id"] = "u-1", ["tenant_id"] = "t-acme" },
            Resource: resource,
            Action: "read",
            Environment: new Dictionary<string, object> { ["is_corporate_vpn"] = true }));
        Assert.True(okDecision.IsAllowed);

        // 2. Собственик извън VPN -> DENY (Explicit DENY печели пред ALLOW)
        var noVpnDecision = engine.Evaluate(new AccessRequest(
            Subject: new Dictionary<string, object> { ["user_id"] = "u-1", ["tenant_id"] = "t-acme" },
            Resource: resource,
            Action: "read",
            Environment: new Dictionary<string, object> { ["is_corporate_vpn"] = false }));
        Assert.False(noVpnDecision.IsAllowed);
        Assert.Contains("DENIED by rule", noVpnDecision.Reason);

        // 3. Друг потребител в същия тенант (BOLA/IDOR) -> DENY (Fail-Closed)
        var bolaDecision = engine.Evaluate(new AccessRequest(
            Subject: new Dictionary<string, object> { ["user_id"] = "u-attacker", ["tenant_id"] = "t-acme" },
            Resource: resource,
            Action: "read",
            Environment: new Dictionary<string, object> { ["is_corporate_vpn"] = true }));
        Assert.False(bolaDecision.IsAllowed);
    }

    [Fact]
    public void WebhookVerifier_DetectsTampering_AndReplayAttacks()
    {
        var verifier = new WebhookSignatureVerifier("whsec_live_9876543210"u8.ToArray(), maxAgeSeconds: 300);
        var rawBody = """{"event":"payment.succeeded","amount":4990}"""u8.ToArray();
        const long ts = 1_700_000_000;

        var sigHeader = verifier.Sign(rawBody, ts);
        Assert.True(verifier.Verify(rawBody, sigHeader, DateTimeOffset.FromUnixTimeSeconds(ts + 120)));

        // Подправено тяло
        var tamperedBody = """{"event":"payment.succeeded","amount":999999}"""u8.ToArray();
        var tamperEx = Assert.Throws<SecurityValidationException>(
            () => verifier.Verify(tamperedBody, sigHeader, DateTimeOffset.FromUnixTimeSeconds(ts + 120)));
        Assert.Contains("Невалиден HMAC-SHA256", tamperEx.Message);

        // Replay атака извън 300-секундния прозорец
        var replayEx = Assert.Throws<SecurityValidationException>(
            () => verifier.Verify(rawBody, sigHeader, DateTimeOffset.FromUnixTimeSeconds(ts + 305)));
        Assert.Contains("Replay защита", replayEx.Message);
    }
}
```

---

[⬅️ Предишна](16-01-Zero-Trust-Security-And-API-Security-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-03-Zero-Trust-Security-And-API-Security-Patterns-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
