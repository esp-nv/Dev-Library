[⬅️ Предишна](16-03-Zero-Trust-Security-And-API-Security-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 16-04. Zero-Trust Security, OAuth2/OIDC & API Security Patterns — Java 21+

**Резюме:** Продукционна имплементация на ключовите шаблони за **Zero-Trust Security и API защита** в **Java 21+**. Покрива **Strict JWT Validator (Algorithm Pinning, Key Rotation по `kid`, валидация на `iss`/`aud`/`exp`/`nbf`)**, **ABAC Policy Engine (Attribute-Based Access Control с Fail-Closed гаранция и защита срещу BOLA/IDOR)**, **HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay прозорец и `MessageDigest.isEqual` срещу Timing Side-Channel атаки)**, продукционни Java инструменти (**Spring Security OAuth2 Resource Server**, **Nimbus JOSE + JWT**, **Keycloak / Spring Authorization Server**, **Open Policy Agent (OPA)**) и изолирани **JUnit 5** тестове.

---

## 1. Strict JWT Validator (Algorithm Pinning & Key Rotation по `kid`)

Имплементира криптографска верификация на JWT чрез стандартните класове в `javax.crypto.Mac`, `java.security.MessageDigest` и `java.util.Base64`, като блокира атаки тип `"alg": "none"`, Key Confusion и подправени токени:

```java
package io.devlibrary.security.zerotrust;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.MessageDigest;
import java.time.Instant;
import java.util.Base64;
import java.util.Collections;
import java.util.HashMap;
import java.util.HexFormat;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.Set;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import javax.crypto.Mac;
import javax.crypto.spec.SecretKeySpec;

public final class SecurityValidationException extends RuntimeException {
    public SecurityValidationException(String message) {
        super(message);
    }

    public SecurityValidationException(String message, Throwable cause) {
        super(message, cause);
    }
}

final class Base64UrlCodec {
    private static final Base64.Encoder ENCODER = Base64.getUrlEncoder().withoutPadding();
    private static final Base64.Decoder DECODER = Base64.getUrlDecoder();

    private Base64UrlCodec() {}

    static String encode(byte[] data) {
        return ENCODER.encodeToString(data);
    }

    static byte[] decode(String segment) {
        return DECODER.decode(segment);
    }
}

/**
 * Компактен, самодостатъчен JSON сериализатор/парсър за плоски JWT claims без външни библиотеки.
 */
final class MinimalJsonCodec {
    private static final Pattern STRING_FIELD = Pattern.compile("\"([^\"]+)\"\\s*:\\s*\"([^\"]*)\"");
    private static final Pattern NUMBER_FIELD = Pattern.compile("\"([^\"]+)\"\\s*:\\s*(-?\\d+)");

    private MinimalJsonCodec() {}

    static String toJson(Map<String, Object> map) {
        var sb = new StringBuilder("{");
        boolean first = true;
        for (var entry : map.entrySet()) {
            if (!first) {
                sb.append(',');
            }
            first = false;
            sb.append('"').append(escape(entry.getKey())).append("\":");
            Object val = entry.getValue();
            if (val instanceof Number || val instanceof Boolean) {
                sb.append(val);
            } else {
                sb.append('"').append(escape(String.valueOf(val))).append('"');
            }
        }
        return sb.append('}').toString();
    }

    static Map<String, Object> parseObject(String json) {
        String trimmed = json == null ? "" : json.trim();
        if (!trimmed.startsWith("{") || !trimmed.endsWith("}")) {
            throw new IllegalArgumentException("Невалиден JSON обект.");
        }
        Map<String, Object> result = new LinkedHashMap<>();

        Matcher strMatcher = STRING_FIELD.matcher(trimmed);
        while (strMatcher.find()) {
            result.put(strMatcher.group(1), strMatcher.group(2));
        }

        Matcher numMatcher = NUMBER_FIELD.matcher(trimmed);
        while (numMatcher.find()) {
            String key = numMatcher.group(1);
            if (!result.containsKey(key)) {
                result.put(key, Long.parseLong(numMatcher.group(2)));
            }
        }
        return result;
    }

    private static String escape(String value) {
        return value.replace("\\", "\\\\").replace("\"", "\\\"");
    }
}

public record VerifiedJwtClaims(
    String subject,
    String issuer,
    String audience,
    List<String> scopes,
    long issuedAt,
    long notBefore,
    long expiresAt,
    Map<String, Object> rawClaims
) {}

public final class StrictJwtService {
    private static final Set<String> ALLOWED_ALGORITHMS = Set.of("HS256");

    private final Map<String, byte[]> keyring;
    private final String activeKid;
    private final String expectedIssuer;
    private final String expectedAudience;
    private final long clockSkewSeconds;

    public StrictJwtService(
        Map<String, byte[]> keyring,
        String activeKid,
        String expectedIssuer,
        String expectedAudience,
        long clockSkewSeconds
    ) {
        Objects.requireNonNull(keyring, "keyring");
        if (!keyring.containsKey(activeKid)) {
            throw new IllegalArgumentException("Активният ключ '" + activeKid + "' липсва в keyring.");
        }
        Map<String, byte[]> copy = new HashMap<>();
        keyring.forEach((k, v) -> copy.put(k, v.clone()));
        this.keyring = Collections.unmodifiableMap(copy);
        this.activeKid = activeKid;
        this.expectedIssuer = Objects.requireNonNull(expectedIssuer);
        this.expectedAudience = Objects.requireNonNull(expectedAudience);
        this.clockSkewSeconds = clockSkewSeconds;
    }

    public String issueToken(
        String subject,
        List<String> scopes,
        long ttlSeconds,
        Map<String, Object> extraClaims,
        Instant now
    ) {
        long currentTs = (now != null ? now : Instant.now()).getEpochSecond();

        Map<String, Object> header = new LinkedHashMap<>();
        header.put("alg", "HS256");
        header.put("typ", "JWT");
        header.put("kid", activeKid);

        Map<String, Object> payload = new LinkedHashMap<>();
        payload.put("iss", expectedIssuer);
        payload.put("aud", expectedAudience);
        payload.put("sub", subject);
        payload.put("iat", currentTs);
        payload.put("nbf", currentTs);
        payload.put("exp", currentTs + ttlSeconds);
        payload.put("scope", String.join(" ", scopes));

        if (extraClaims != null) {
            payload.putAll(extraClaims);
        }

        String encodedHeader = Base64UrlCodec.encode(MinimalJsonCodec.toJson(header).getBytes(StandardCharsets.UTF_8));
        String encodedPayload = Base64UrlCodec.encode(MinimalJsonCodec.toJson(payload).getBytes(StandardCharsets.UTF_8));
        String signingInput = encodedHeader + "." + encodedPayload;

        byte[] signature = hmacSha256(keyring.get(activeKid), signingInput.getBytes(StandardCharsets.US_ASCII));
        return signingInput + "." + Base64UrlCodec.encode(signature);
    }

    public VerifiedJwtClaims verifyToken(String token, Instant now) {
        if (token == null || token.isBlank()) {
            throw new SecurityValidationException("JWT токенът е празен.");
        }
        String[] parts = token.split("\\.");
        if (parts.length != 3) {
            throw new SecurityValidationException("Невалидна JWT структура (очакват се 3 сегмента).");
        }

        Map<String, Object> header;
        Map<String, Object> payload;
        byte[] providedSig;
        try {
            header = MinimalJsonCodec.parseObject(new String(Base64UrlCodec.decode(parts[0]), StandardCharsets.UTF_8));
            payload = MinimalJsonCodec.parseObject(new String(Base64UrlCodec.decode(parts[1]), StandardCharsets.UTF_8));
            providedSig = Base64UrlCodec.decode(parts[2]);
        } catch (Exception ex) {
            throw new SecurityValidationException("Неуспешно декодиране на JWT сегментите.", ex);
        }

        Object algObj = header.get("alg");
        if (!(algObj instanceof String alg) || !ALLOWED_ALGORITHMS.contains(alg)) {
            throw new SecurityValidationException("Забранен или неподдържан алгоритъм: '" + algObj + "'.");
        }

        Object kidObj = header.get("kid");
        if (!(kidObj instanceof String kid) || !keyring.containsKey(kid)) {
            throw new SecurityValidationException("Непознат или липсващ Key ID (kid): '" + kidObj + "'.");
        }

        byte[] signingInput = (parts[0] + "." + parts[1]).getBytes(StandardCharsets.US_ASCII);
        byte[] expectedSig = hmacSha256(keyring.get(kid), signingInput);

              // Constant-time сравнение на подписа срещу Timing Side-Channel атаки
        if (!MessageDigest.isEqual(expectedSig, providedSig)) {
            throw new SecurityValidationException("Невалиден криптографски подпис на JWT токена.");
        }

        if (!expectedIssuer.equals(payload.get("iss"))) {
            throw new SecurityValidationException("Невалиден Issuer (iss).");
        }

        if (!expectedAudience.equals(payload.get("aud"))) {
            throw new SecurityValidationException("Невалиден Audience (aud).");
        }

        if (!(payload.get("exp") instanceof Long exp)) {
            throw new SecurityValidationException("Липсващ или невалиден 'exp' claim.");
        }

        long nbf = payload.get("nbf") instanceof Long parsedNbf ? parsedNbf : 0L;
        long iat = payload.get("iat") instanceof Long parsedIat ? parsedIat : 0L;
        long currentTs = (now != null ? now : Instant.now()).getEpochSecond();

        if (currentTs >= exp + clockSkewSeconds) {
            throw new SecurityValidationException("JWT токенът е изтекъл (exp).");
        }

        if (currentTs < nbf - clockSkewSeconds) {
            throw new SecurityValidationException("JWT токенът все още не е активен (nbf).");
        }

        String subject = payload.get("sub") instanceof String sub ? sub : "";
        String scopeStr = payload.get("scope") instanceof String sc ? sc : "";
        List<String> scopes = scopeStr.isBlank() ? List.of() : List.of(scopeStr.split("\\s+"));

        return new VerifiedJwtClaims(
            subject,
            expectedIssuer,
            expectedAudience,
            scopes,
            iat,
            nbf,
            exp,
            Collections.unmodifiableMap(payload)
        );
    }

    static byte[] hmacSha256(byte[] key, byte[] data) {
        try {
            Mac mac = Mac.getInstance("HmacSHA256");
            mac.init(new SecretKeySpec(key, "HmacSHA256"));
            return mac.doFinal(data);
        } catch (GeneralSecurityException ex) {
            throw new IllegalStateException("Грешка при изчисление на HMAC-SHA256.", ex);
        }
    }
}
````

---

## 2. ABAC Policy Engine (Fail-Closed & BOLA / IDOR Protection)

Оценява атрибути на субекта, ресурса, действието и средата с **Explicit DENY** приоритет и **Fail-Closed (Deny-by-Default)** поведение:

```java
package io.devlibrary.security.zerotrust;

import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.function.Predicate;

public enum PolicyEffect {
    ALLOW,
    DENY
}

public record AccessRequest(
    Map<String, Object> subject,
    Map<String, Object> resource,
    String action,
    Map<String, Object> environment
) {
    public AccessRequest {
        subject = subject != null ? Map.copyOf(subject) : Map.of();
        resource = resource != null ? Map.copyOf(resource) : Map.of();
        action = Objects.requireNonNull(action);
        environment = environment != null ? Map.copyOf(environment) : Map.of();
    }
}

public record PolicyRule(
    String name,
    PolicyEffect effect,
    Predicate<AccessRequest> condition
) {}

public record PolicyDecision(boolean isAllowed, String reason) {}

public final class AbacPolicyEngine {
    private final List<PolicyRule> rules = new ArrayList<>();

    public void addRule(PolicyRule rule) {
        rules.add(Objects.requireNonNull(rule));
    }

    public PolicyDecision evaluate(AccessRequest request) {
        String matchedAllow = null;

        for (PolicyRule rule : rules) {
            if (rule.condition().test(request)) {
                if (rule.effect() == PolicyEffect.DENY) {
                    return new PolicyDecision(false, "DENIED by rule '" + rule.name() + "'");
                }
                if (matchedAllow == null) {
                    matchedAllow = rule.name();
                }
            }
        }

        if (matchedAllow != null) {
            return new PolicyDecision(true, "ALLOWED by rule '" + matchedAllow + "'");
        }

        return new PolicyDecision(false, "DENIED by default (Fail-Closed)");
    }
}
```

---

## 3. HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay Protection)

Подписва и верифицира Webhook заявки с защита срещу Replay атаки и Timing Side-Channel уязвимости:

```java
package io.devlibrary.security.zerotrust;

import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.time.Instant;
import java.util.HashMap;
import java.util.HexFormat;
import java.util.Map;

public final class WebhookSignatureVerifier {
    private final byte[] secret;
    private final long maxAgeSeconds;

    public WebhookSignatureVerifier(byte[] sharedSecret, long maxAgeSeconds) {
        if (sharedSecret == null || sharedSecret.length == 0) {
            throw new IllegalArgumentException("Webhook тайният ключ не може да е празен.");
        }
        this.secret = sharedSecret.clone();
        this.maxAgeSeconds = maxAgeSeconds;
    }

    public String sign(byte[] rawBody, long timestamp) {
        String digestHex = computeHexDigest(rawBody, timestamp);
        return "t=" + timestamp + ",v1=" + digestHex;
    }

    public boolean verify(byte[] rawBody, String signatureHeader, Instant now) {
        if (signatureHeader == null || signatureHeader.isBlank()) {
            throw new SecurityValidationException("Липсва X-Webhook-Signature хедър.");
        }

        Map<String, String> parts = new HashMap<>();
        for (String item : signatureHeader.split(",")) {
            int idx = item.indexOf('=');
            if (idx > 0) {
                parts.put(item.substring(0, idx).trim(), item.substring(idx + 1).trim());
            }
        }

        String tsStr = parts.get("t");
        String providedHex = parts.get("v1");
        if (tsStr == null || providedHex == null) {
            throw new SecurityValidationException("Невалиден формат на X-Webhook-Signature.");
        }

        long timestamp;
        try {
            timestamp = Long.parseLong(tsStr);
        } catch (NumberFormatException ex) {
            throw new SecurityValidationException("Невалиден timestamp в подписа.", ex);
        }

        long currentTs = (now != null ? now : Instant.now()).getEpochSecond();
        if (Math.abs(currentTs - timestamp) > maxAgeSeconds) {
            throw new SecurityValidationException(
                "Webhook заявката е извън допустимия времеви прозорец (Replay защита)."
            );
        }

        String expectedHex = computeHexDigest(rawBody, timestamp);
        byte[] expectedBytes = expectedHex.getBytes(StandardCharsets.US_ASCII);
        byte[] providedBytes = providedHex.toLowerCase().getBytes(StandardCharsets.US_ASCII);

        if (!MessageDigest.isEqual(expectedBytes, providedBytes)) {
            throw new SecurityValidationException("Невалиден HMAC-SHA256 подпис на Webhook заявката.");
        }

        return true;
    }

    private String computeHexDigest(byte[] rawBody, long timestamp) {
        byte[] prefix = (timestamp + ".").getBytes(StandardCharsets.US_ASCII);
        byte[] payload = new byte[prefix.length + rawBody.length];
        System.arraycopy(prefix, 0, payload, 0, prefix.length);
        System.arraycopy(rawBody, 0, payload, prefix.length, rawBody.length);

        byte[] hash = StrictJwtService.hmacSha256(secret, payload);
        return HexFormat.of().formatHex(hash);
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **Spring Security OAuth2 Resource Server (`spring-boot-starter-oauth2-resource-server`):** Автоматично извлича и кешира публичните ключове от `jwk-set-uri`, валидира JWT токени (`RS256`, `ES256`) и интегрира `JwtAuthenticationConverter` с `@PreAuthorize` и `@PostAuthorize` (за защита срещу **BOLA / IDOR**).
* **Nimbus JOSE + JWT (`com.nimbusds:nimbus-jose-jwt`):** Индустриалният стандарт в Java за JWS, JWE, JWKS ротация, DPoP (Demonstrating Proof-of-Possession) и асиметрична криптография.
* **Keycloak / Spring Authorization Server:** Продукционни OAuth 2.1 / OpenID Connect сървъри с поддръжка за PKCE, Token Exchange (RFC 8693) и клиентски сертификати (**mTLS**).
* **SPIFFE / SPIRE & Istio mTLS:** Автоматично издаване и ротация на краткоживущи X.509 SVID сертификати за mTLS автентикация между Java микросървиси в Kubernetes.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package io.devlibrary.security.zerotrust;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.nio.charset.StandardCharsets;
import java.time.Instant;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import org.junit.jupiter.api.Test;

class ZeroTrustSecurityTest {

    @Test
    void jwtValidationEnforcesAlgorithmPinningAndKeyRotation() {
        Map<String, byte[]> keyring = Map.of(
            "key-2026-01", "super-secret-signing-key-v1-32bytes!".getBytes(StandardCharsets.UTF_8),
            "key-2026-02", "rotated-signing-key-v2-32bytes-new!".getBytes(StandardCharsets.UTF_8)
        );

        var jwtSvc = new StrictJwtService(
            keyring,
            "key-2026-02",
            "devlibrary.io",
            "billing-api",
            30L
        );

        Instant issuedAt = Instant.ofEpochSecond(1_700_000_000L);
        String token = jwtSvc.issueToken(
            "user-77",
            List.of("invoices:read"),
            600L,
            Map.of(),
            issuedAt
        );

        VerifiedJwtClaims claims = jwtSvc.verifyToken(token, issuedAt.plusSeconds(100));
        assertEquals("user-77", claims.subject());
        assertTrue(claims.scopes().contains("invoices:read"));

        // Атака с подмяна на алгоритъма на "none" трябва да бъде отхвърлена
        String[] segments = token.split("\\.");
        String noneHeader = Base64UrlCodec.encode(
            """{"alg":"none","typ":"JWT"}""".getBytes(StandardCharsets.UTF_8)
        );
        String forgedNone = noneHeader + "." + segments[1] + ".";

        var algEx = assertThrows(
            SecurityValidationException.class,
            () -> jwtSvc.verifyToken(forgedNone, issuedAt.plusSeconds(100))
        );
        assertTrue(algEx.getMessage().contains("Забранен или неподдържан алгоритъм"));

        // Изтекъл токен трябва да бъде отхвърлен
        var expEx = assertThrows(
            SecurityValidationException.class,
            () -> jwtSvc.verifyToken(token, issuedAt.plusSeconds(700))
        );
        assertTrue(expEx.getMessage().contains("изтекъл"));
    }

    @Test
    void abacEnginePreventsBolaAndEnforcesExplicitDeny() {
        var engine = new AbacPolicyEngine();

        engine.addRule(new PolicyRule(
            "deny-untrusted-ip-for-confidential",
            PolicyEffect.DENY,
            r -> "confidential".equals(r.resource().get("classification"))
                && !Boolean.TRUE.equals(r.environment().get("isCorporateVpn"))
        ));

        engine.addRule(new PolicyRule(
            "allow-owner-same-tenant",
            PolicyEffect.ALLOW,
            r -> "read".equals(r.action())
                && Objects.equals(r.subject().get("tenantId"), r.resource().get("tenantId"))
                && Objects.equals(r.subject().get("userId"), r.resource().get("ownerId"))
        ));

        Map<String, Object> resource = Map.of(
            "id", "doc-9",
            "ownerId", "u-1",
            "tenantId", "t-acme",
            "classification", "confidential"
        );

        // 1. Собственик през корпоративен VPN -> ALLOW
        PolicyDecision okDecision = engine.evaluate(new AccessRequest(
            Map.of("userId", "u-1", "tenantId", "t-acme"),
            resource,
            "read",
            Map.of("isCorporateVpn", true)
        ));
        assertTrue(okDecision.isAllowed());

        // 2. Собственик извън VPN -> DENY (Explicit DENY печели пред ALLOW)
        PolicyDecision noVpnDecision = engine.evaluate(new AccessRequest(
            Map.of("userId", "u-1", "tenantId", "t-acme"),
            resource,
            "read",
            Map.of("isCorporateVpn", false)
        ));
        assertFalse(noVpnDecision.isAllowed());
        assertTrue(noVpnDecision.reason().contains("DENIED by rule"));

        // 3. Друг потребител в същия тенант (BOLA/IDOR) -> DENY (Fail-Closed)
        PolicyDecision bolaDecision = engine.evaluate(new AccessRequest(
            Map.of("userId", "u-attacker", "tenantId", "t-acme"),
            resource,
            "read",
            Map.of("isCorporateVpn", true)
        ));
        assertFalse(bolaDecision.isAllowed());
    }

    @Test
    void webhookVerifierDetectsTamperingAndReplayAttacks() {
        var verifier = new WebhookSignatureVerifier(
            "whsec_live_9876543210".getBytes(StandardCharsets.UTF_8),
            300L
        );
        byte[] rawBody = """{"event":"payment.succeeded","amount":4990}""".getBytes(StandardCharsets.UTF_8);
        long ts = 1_700_000_000L;

        String sigHeader = verifier.sign(rawBody, ts);
        assertTrue(verifier.verify(rawBody, sigHeader, Instant.ofEpochSecond(ts + 120)));

        // Подправено тяло
        byte[] tamperedBody = """{"event":"payment.succeeded","amount":999999}""".getBytes(StandardCharsets.UTF_8);
        var tamperEx = assertThrows(
            SecurityValidationException.class,
            () -> verifier.verify(tamperedBody, sigHeader, Instant.ofEpochSecond(ts + 120))
        );
        assertTrue(tamperEx.getMessage().contains("Невалиден HMAC-SHA256"));

        // Replay атака извън 300-секундния прозорец
        var replayEx = assertThrows(
            SecurityValidationException.class,
            () -> verifier.verify(rawBody, sigHeader, Instant.ofEpochSecond(ts + 305))
        );
        assertTrue(replayEx.getMessage().contains("Replay защита"));
    }
}
```

---

[⬅️ Предишна](16-03-Zero-Trust-Security-And-API-Security-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
