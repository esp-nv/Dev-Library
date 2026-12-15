[⬅️ Предишна](16-02-Zero-Trust-Security-And-API-Security-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-04-Zero-Trust-Security-And-API-Security-Patterns-Java.md)

---

# 🟨 16-03. Zero-Trust Security, OAuth2/OIDC & API Security Patterns — JavaScript / Node.js 20+

**Резюме:** Продукционна имплементация на ключовите шаблони за **Zero-Trust Security и API защита** в **Node.js 20+ (ESM)**. Покрива **Strict JWT Validator (Algorithm Pinning, Key Rotation по `kid`, валидация на `iss`/`aud`/`exp`/`nbf`)**, **ABAC Policy Engine (Attribute-Based Access Control с Fail-Closed гаранция и защита срещу BOLA/IDOR)**, **HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay прозорец и `crypto.timingSafeEqual` срещу Timing Side-Channel атаки)**, продукционни Node.js инструменти (**`jose`**, **OpenID Client (`openid-client`)**, **`@casl/ability`**, **Fastify / Helmet**) и изолирани **`node:test`** тестове.

---

## 1. Strict JWT Validator (Algorithm Pinning & Key Rotation по `kid`)

Имплементира криптографска верификация на JWT чрез стандартния модул `node:crypto` без външни зависимости, като блокира атаки тип `"alg": "none"`, Key Confusion и подправени токени:

```javascript
import crypto from "node:crypto";

export class SecurityValidationError extends Error {
  constructor(message) {
    super(message);
    this.name = "SecurityValidationError";
  }
}

export function base64UrlEncode(input) {
  const buf = Buffer.isBuffer(input) ? input : Buffer.from(input, "utf8");
  return buf.toString("base64url");
}

export function base64UrlDecode(segment) {
  return Buffer.from(segment, "base64url");
}

export class StrictJwtService {
  static ALLOWED_ALGORITHMS = new Set(["HS256"]);

  constructor({
    keyring,
    activeKid,
    expectedIssuer,
    expectedAudience,
    clockSkewSeconds = 30,
  }) {
    if (!keyring || !keyring[activeKid]) {
      throw new Error(`Активният ключ '${activeKid}' липсва в keyring.`);
    }
    this.keyring = new Map(
      Object.entries(keyring).map(([kid, secret]) => [
        kid,
        Buffer.isBuffer(secret) ? secret : Buffer.from(secret, "utf8"),
      ])
    );
    this.activeKid = activeKid;
    this.expectedIssuer = expectedIssuer;
    this.expectedAudience = expectedAudience;
    this.clockSkewSeconds = clockSkewSeconds;
  }

  issueToken({
    subject,
    scopes = [],
    ttlSeconds = 900,
    extraClaims = {},
    nowSeconds = Math.floor(Date.now() / 1000),
  }) {
    const header = {
      alg: "HS256",
      typ: "JWT",
      kid: this.activeKid,
    };

    const payload = {
      iss: this.expectedIssuer,
      aud: this.expectedAudience,
      sub: subject,
      iat: nowSeconds,
      nbf: nowSeconds,
      exp: nowSeconds + ttlSeconds,
      scope: scopes.join(" "),
      ...extraClaims,
    };

    const encodedHeader = base64UrlEncode(JSON.stringify(header));
    const encodedPayload = base64UrlEncode(JSON.stringify(payload));
    const signingInput = `${encodedHeader}.${encodedPayload}`;

    const signature = crypto
      .createHmac("sha256", this.keyring.get(this.activeKid))
      .update(signingInput, "ascii")
      .digest();

    return `${signingInput}.${base64UrlEncode(signature)}`;
  }

  verifyToken(token, nowSeconds = Math.floor(Date.now() / 1000)) {
    if (typeof token !== "string") {
      throw new SecurityValidationError("JWT токенът трябва да бъде низ.");
    }

    const parts = token.split(".");
    if (parts.length !== 3) {
      throw new SecurityValidationError(
        "Невалидна JWT структура (очакват се 3 сегмента)."
      );
    }

    const [encodedHeader, encodedPayload, encodedSig] = parts;
    let header;
    let payload;
    let providedSig;

    try {
      header = JSON.parse(base64UrlDecode(encodedHeader).toString("utf8"));
      payload = JSON.parse(base64UrlDecode(encodedPayload).toString("utf8"));
      providedSig = base64UrlDecode(encodedSig);
    } catch {
      throw new SecurityValidationError("Неуспешно декодиране на JWT сегментите.");
    }

    if (!header || typeof header !== "object" || !payload || typeof payload !== "object") {
      throw new SecurityValidationError("Празен или невалиден JWT header/payload.");
    }

    if (!StrictJwtService.ALLOWED_ALGORITHMS.has(header.alg)) {
      throw new SecurityValidationError(
        `Забранен или неподдържан алгоритъм: '${header.alg}'.`
      );
    }

    if (typeof header.kid !== "string" || !this.keyring.has(header.kid)) {
      throw new SecurityValidationError(
        `Непознат или липсващ Key ID (kid): '${header.kid}'.`
      );
    }

    const signingInput = `${encodedHeader}.${encodedPayload}`;
    const expectedSig = crypto
      .createHmac("sha256", this.keyring.get(header.kid))
      .update(signingInput, "ascii")
      .digest();

    // Constant-time сравнение на подписа срещу Timing Side-Channel атаки
    if (
      expectedSig.length !== providedSig.length ||
      !crypto.timingSafeEqual(expectedSig, providedSig)
    ) {
      throw new SecurityValidationError(
        "Невалиден криптографски подпис на JWT токена."
      );
    }

    if (payload.iss !== this.expectedIssuer) {
      throw new SecurityValidationError("Невалиден Issuer (iss).");
    }

    const validAud =
      payload.aud === this.expectedAudience ||
      (Array.isArray(payload.aud) && payload.aud.includes(this.expectedAudience));

    if (!validAud) {
      throw new SecurityValidationError("Невалиден Audience (aud).");
    }

    if (typeof payload.exp !== "number" || nowSeconds >= payload.exp + this.clockSkewSeconds) {
      throw new SecurityValidationError("JWT токенът е изтекъл (exp).");
    }

    const nbf = typeof payload.nbf === "number" ? payload.nbf : 0;
    if (nowSeconds < nbf - this.clockSkewSeconds) {
      throw new SecurityValidationError("JWT токенът все още не е активен (nbf).");
    }

    return payload;
  }
}
```

---

## 2. ABAC Policy Engine (Fail-Closed & BOLA / IDOR Protection)

Оценява атрибути на субекта, ресурса, действието и средата с **Explicit DENY** приоритет и **Fail-Closed (Deny-by-Default)** поведение:

```javascript
export class AbacPolicyEngine {
  constructor() {
    this.rules = [];
  }

  addRule({ name, effect, condition }) {
    if (effect !== "ALLOW" && effect !== "DENY") {
      throw new Error("Effect трябва да бъде 'ALLOW' или 'DENY'.");
    }
    this.rules.push({ name, effect, condition });
  }

  evaluate({ subject, resource, action, environment = {} }) {
    const request = { subject, resource, action, environment };
    let matchedAllow = null;

    for (const rule of this.rules) {
      if (rule.condition(request)) {
        if (rule.effect === "DENY") {
          return {
            isAllowed: false,
            reason: `DENIED by rule '${rule.name}'`,
          };
        }
        if (matchedAllow === null) {
          matchedAllow = rule.name;
        }
      }
    }

    if (matchedAllow !== null) {
      return {
        isAllowed: true,
        reason: `ALLOWED by rule '${matchedAllow}'`,
      };
    }

    return {
      isAllowed: false,
      reason: "DENIED by default (Fail-Closed)",
    };
  }
}
```

---

## 3. HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay Protection)

Подписва и верифицира входящи Webhook заявки чрез обвързване на `timestamp` и суровото тяло (`rawBody`), предотвратявайки Replay атаки и Timing Side-Channel уязвимости:

```javascript
export class WebhookSignatureVerifier {
  constructor(sharedSecret, maxAgeSeconds = 300) {
    if (!sharedSecret || sharedSecret.length === 0) {
      throw new Error("Webhook тайният ключ не може да е празен.");
    }
    this.secret = Buffer.isBuffer(sharedSecret)
      ? sharedSecret
      : Buffer.from(sharedSecret, "utf8");
    this.maxAgeSeconds = maxAgeSeconds;
  }

  sign(rawBody, timestamp) {
    const bodyBuf = Buffer.isBuffer(rawBody) ? rawBody : Buffer.from(rawBody, "utf8");
    const digest = this.#computeDigest(bodyBuf, timestamp);
    return `t=${timestamp},v1=${digest}`;
  }

  verify(rawBody, signatureHeader, nowSeconds = Math.floor(Date.now() / 1000)) {
    if (!signatureHeader || typeof signatureHeader !== "string") {
      throw new SecurityValidationError("Липсва X-Webhook-Signature хедър.");
    }

    const parts = Object.create(null);
    for (const item of signatureHeader.split(",")) {
      const idx = item.indexOf("=");
      if (idx > 0) {
        parts[item.slice(0, idx).trim()] = item.slice(idx + 1).trim();
      }
    }

    if (!parts.t || !parts.v1) {
      throw new SecurityValidationError("Невалиден формат на X-Webhook-Signature.");
    }

    const timestamp = Number(parts.t);
    if (!Number.isInteger(timestamp)) {
      throw new SecurityValidationError("Невалиден timestamp в подписа.");
    }

    if (Math.abs(nowSeconds - timestamp) > this.maxAgeSeconds) {
      throw new SecurityValidationError(
        "Webhook заявката е извън допустимия времеви прозорец (Replay защита)."
      );
    }

    const bodyBuf = Buffer.isBuffer(rawBody) ? rawBody : Buffer.from(rawBody, "utf8");
    const expectedDigest = this.#computeDigest(bodyBuf, timestamp);

    const expectedBuf = Buffer.from(expectedDigest, "ascii");
    const providedBuf = Buffer.from(parts.v1.toLowerCase(), "ascii");

    if (
      expectedBuf.length !== providedBuf.length ||
      !crypto.timingSafeEqual(expectedBuf, providedBuf)
    ) {
      throw new SecurityValidationError(
        "Невалиден HMAC-SHA256 подпис на Webhook заявката."
      );
    }

    return true;
  }

  #computeDigest(bodyBuf, timestamp) {
    const prefix = Buffer.from(`${timestamp}.`, "ascii");
    return crypto
      .createHmac("sha256", this.secret)
      .update(Buffer.concat([prefix, bodyBuf]))
      .digest("hex");
  }
}
```

---
## 4. Продукционни Инструменти в Node.js Екосистемата

* **`jose` (Panva):** Златният стандарт за JWT, JWS, JWE и JWKS в JavaScript/TypeScript (`createRemoteJWKSet` + `jwtVerify` с вградено кеширане и защита срещу key confusion).
* **`openid-client`:** Сертифициран OAuth 2.1 / OpenID Connect клиент за Node.js с поддръжка за PKCE, DPoP (Demonstrating Proof-of-Possession) и автоматичен discovery.
* **`@casl/ability` / Open Policy Agent (`@open-policy-agent/opa-wasm`):** Декларативна оторизация и защита срещу **BOLA / IDOR** на ниво домейн обекти и полета.
* **Fastify (`@fastify/helmet`, `@fastify/rate-limit`, `fastify-raw-body`):** Защита на HTTP хедъри, rate limiting и запазване на суровия `rawBody` буфер за криптографска верификация на Webhooks.

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from "node:test";
import assert from "node:assert/strict";

describe("Zero-Trust Security & API Security Patterns", () => {
  it("StrictJwtService enforces algorithm pinning, key rotation and expiration", () => {
    const jwtSvc = new StrictJwtService({
      keyring: {
        "key-2026-01": "super-secret-signing-key-v1-32bytes!",
        "key-2026-02": "rotated-signing-key-v2-32bytes-new!",
      },
      activeKid: "key-2026-02",
      expectedIssuer: "devlibrary.io",
      expectedAudience: "billing-api",
    });

    const issuedAt = 1_700_000_000;
    const token = jwtSvc.issueToken({
      subject: "user-77",
      scopes: ["invoices:read"],
      ttlSeconds: 600,
      nowSeconds: issuedAt,
    });

    const claims = jwtSvc.verifyToken(token, issuedAt + 100);
    assert.equal(claims.sub, "user-77");
    assert.equal(claims.scope, "invoices:read");

    // Атака с подмяна на алгоритъма на "none" трябва да бъде отхвърлена
    const [, payloadSeg] = token.split(".");
    const noneHeader = base64UrlEncode(JSON.stringify({ alg: "none", typ: "JWT" }));
    const forgedNone = `${noneHeader}.${payloadSeg}.`;

    assert.throws(
      () => jwtSvc.verifyToken(forgedNone, issuedAt + 100),
      /Забранен или неподдържан алгоритъм/
    );

    // Изтекъл токен трябва да бъде отхвърлен
    assert.throws(
      () => jwtSvc.verifyToken(token, issuedAt + 700),
      /изтекъл/
    );
  });

  it("AbacPolicyEngine prevents BOLA/IDOR and enforces explicit DENY", () => {
    const engine = new AbacPolicyEngine();

    engine.addRule({
      name: "deny-untrusted-ip-for-confidential",
      effect: "DENY",
      condition: (r) =>
        r.resource.classification === "confidential" &&
        r.environment.isCorporateVpn !== true,
    });

    engine.addRule({
      name: "allow-owner-same-tenant",
      effect: "ALLOW",
      condition: (r) =>
        r.action === "read" &&
        r.subject.tenantId === r.resource.tenantId &&
        r.subject.userId === r.resource.ownerId,
    });

    const resource = {
      id: "doc-9",
      ownerId: "u-1",
      tenantId: "t-acme",
      classification: "confidential",
    };

    // 1. Собственик през корпоративен VPN -> ALLOW
    const okDecision = engine.evaluate({
      subject: { userId: "u-1", tenantId: "t-acme" },
      resource,
      action: "read",
      environment: { isCorporateVpn: true },
    });
    assert.equal(okDecision.isAllowed, true);

    // 2. Собственик извън VPN -> DENY (Explicit DENY печели пред ALLOW)
    const noVpnDecision = engine.evaluate({
      subject: { userId: "u-1", tenantId: "t-acme" },
      resource,
      action: "read",
      environment: { isCorporateVpn: false },
    });
    assert.equal(noVpnDecision.isAllowed, false);
    assert.match(noVpnDecision.reason, /DENIED by rule/);

    // 3. Друг потребител в същия тенант (BOLA/IDOR) -> DENY (Fail-Closed)
    const bolaDecision = engine.evaluate({
      subject: { userId: "u-attacker", tenantId: "t-acme" },
      resource,
      action: "read",
      environment: { isCorporateVpn: true },
    });
    assert.equal(bolaDecision.isAllowed, false);
  });

  it("WebhookSignatureVerifier detects payload tampering and replay attacks", () => {
    const verifier = new WebhookSignatureVerifier("whsec_live_9876543210", 300);
    const rawBody = Buffer.from('{"event":"payment.succeeded","amount":4990}', "utf8");
    const ts = 1_700_000_000;

    const sigHeader = verifier.sign(rawBody, ts);
    assert.equal(verifier.verify(rawBody, sigHeader, ts + 120), true);

    // Подправено тяло
    const tamperedBody = Buffer.from('{"event":"payment.succeeded","amount":999999}', "utf8");
    assert.throws(
      () => verifier.verify(tamperedBody, sigHeader, ts + 120),
      /Невалиден HMAC-SHA256/
    );

    // Replay атака извън 300-секундния прозорец
    assert.throws(
      () => verifier.verify(rawBody, sigHeader, ts + 305),
      /Replay защита/
    );
  });
});
```

---

[⬅️ Предишна](16-02-Zero-Trust-Security-And-API-Security-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-04-Zero-Trust-Security-And-API-Security-Patterns-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
