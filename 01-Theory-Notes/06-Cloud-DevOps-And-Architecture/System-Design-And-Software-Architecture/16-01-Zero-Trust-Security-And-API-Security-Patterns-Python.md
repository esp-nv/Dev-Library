[⬅️ Предишна](16-00-Zero-Trust-Security-And-API-Security-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-02-Zero-Trust-Security-And-API-Security-Patterns-CSharp.md)

---

# 🐍 16-01. Zero-Trust Security, OAuth2/OIDC & API Security Patterns — Python

**Резюме:** Продукционна имплементация на ключовите шаблони за **Zero-Trust Security и API защита** в **Python 3.11+**. Покрива **Strict JWT Validator (Algorithm Pinning, Key Rotation по `kid`, валидация на `iss`/`aud`/`exp`/`nbf`)**, **ABAC Policy Engine (Attribute-Based Access Control с Fail-Closed гаранция и защита срещу BOLA/IDOR)**, **HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay прозорец и `hmac.compare_digest` за защита от Timing Side-Channel атаки)**, продукционни Python инструменти (**PyJWT + cryptography**, **Authlib**, **Open Policy Agent (OPA) / Casbin**, **FastAPI Security Dependencies**) и изолирани **`pytest`** тестове.

---

## 1. Strict JWT Validator (Algorithm Pinning & JWKS Key Rotation)

Имплементира криптографска верификация на JWT без външни зависимости (чрез стандартната библиотека `hmac`, `hashlib`, `base64`, `json`), като блокира атаки тип `"alg": "none"`, key confusion и подправени токени:

```python
import base64
from dataclasses import dataclass, field
import hashlib
import hmac
import json
import time
from typing import Any, Callable

class SecurityValidationError(PermissionError):
    """Грешка при невалиден токен, подпис, времеви прозорец или отказан достъп."""

def _b64url_encode(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")

def _b64url_decode(segment: str) -> bytes:
    padding = "=" * (-len(segment) % 4)
    return base64.urlsafe_b64decode(segment + padding)

class StrictJwtService:
    """Строг JWT издател и валидатор с Algorithm Pinning и ротация на ключове по `kid`."""

    ALLOWED_ALGORITHMS = frozenset({"HS256"})

    def __init__(
        self,
        keyring: dict[str, bytes],
        active_kid: str,
        expected_issuer: str,
        expected_audience: str,
        clock_skew_seconds: int = 30,
    ) -> None:
        if active_kid not in keyring:
            raise ValueError(f"Активният ключ '{active_kid}' липсва в keyring.")
        self._keyring = dict(keyring)
        self._active_kid = active_kid
        self._expected_issuer = expected_issuer
        self._expected_audience = expected_audience
        self._clock_skew = clock_skew_seconds

    def issue_token(
        self,
        subject: str,
        scopes: list[str],
        ttl_seconds: int = 900,
        extra_claims: dict[str, Any] | None = None,
        now: float | None = None,
    ) -> str:
        current_ts = int(time.time() if now is None else now)
        header = {"alg": "HS256", "typ": "JWT", "kid": self._active_kid}
        payload: dict[str, Any] = {
            "iss": self._expected_issuer,
            "aud": self._expected_audience,
            "sub": subject,
            "iat": current_ts,
            "nbf": current_ts,
            "exp": current_ts + ttl_seconds,
            "scope": " ".join(scopes),
        }
        if extra_claims:
            payload.update(extra_claims)

        encoded_header = _b64url_encode(json.dumps(header, separators=(",", ":")).encode("utf-8"))
        encoded_payload = _b64url_encode(json.dumps(payload, separators=(",", ":")).encode("utf-8"))
        signing_input = f"{encoded_header}.{encoded_payload}".encode("ascii")

        signature = hmac.new(self._keyring[self._active_kid], signing_input, hashlib.sha256).digest()
        return f"{encoded_header}.{encoded_payload}.{_b64url_encode(signature)}"

    def verify_token(self, token: str, now: float | None = None) -> dict[str, Any]:
        parts = token.split(".")
        if len(parts) != 3:
            raise SecurityValidationError("Невалидна JWT структура (очакват се 3 сегмента).")

        encoded_header, encoded_payload, encoded_sig = parts
        try:
            header = json.loads(_b64url_decode(encoded_header))
            payload = json.loads(_b64url_decode(encoded_payload))
            provided_sig = _b64url_decode(encoded_sig)
        except Exception as exc:
            raise SecurityValidationError("Неуспешно декодиране на JWT сегментите.") from exc

        alg = header.get("alg")
        if alg not in self.ALLOWED_ALGORITHMS:
            raise SecurityValidationError(f"Забранен или неподдържан алгоритъм: {alg!r}.")

        kid = header.get("kid")
        if not isinstance(kid, str) or kid not in self._keyring:
            raise SecurityValidationError(f"Непознат или липсващ Key ID (kid): {kid!r}.")

        signing_input = f"{encoded_header}.{encoded_payload}".encode("ascii")
        expected_sig = hmac.new(self._keyring[kid], signing_input, hashlib.sha256).digest()

        # Constant-time сравнение на подписа срещу Timing Side-Channel атаки
        if not hmac.compare_digest(expected_sig, provided_sig):
            raise SecurityValidationError("Невалиден криптографски подпис на JWT токена.")

        if payload.get("iss") != self._expected_issuer:
            raise SecurityValidationError("Невалиден Issuer (iss).")

        aud = payload.get("aud")
        valid_aud = (aud == self._expected_audience) or (
            isinstance(aud, list) and self._expected_audience in aud
        )
        if not valid_aud:
            raise SecurityValidationError("Невалиден Audience (aud).")

        current_ts = int(time.time() if now is None else now)
        exp = payload.get("exp")
        nbf = payload.get("nbf", 0)
        if not isinstance(exp, int) or current_ts >= (exp + self._clock_skew):
            raise SecurityValidationError("JWT токенът е изтекъл (exp).")
        if not isinstance(nbf, int) or current_ts < (nbf - self._clock_skew):
            raise SecurityValidationError("JWT токенът все още не е активен (nbf).")

        return payload
```

---

## 2. ABAC Policy Engine (Fail-Closed & BOLA / IDOR Protection)

Оценява атрибути на субекта (`Subject`), ресурса (`Resource`), действието (`Action`) и средата (`Environment`). По подразбиране прилага **Fail-Closed (Deny-by-Default)** политика:

```python
@dataclass(frozen=True)
class AccessRequest:
    subject: dict[str, Any]
    resource: dict[str, Any]
    action: str
    environment: dict[str, Any] = field(default_factory=dict)

@dataclass(frozen=True)
class PolicyRule:
    name: str
    effect: str  # "ALLOW" или "DENY"
    condition: Callable[[AccessRequest], bool]

class AbacPolicyEngine:
    """Attribute-Based Access Control (ABAC) с изрични DENY приоритети и Fail-Closed поведение."""

    def __init__(self) -> None:
        self._rules: list[PolicyRule] = []

    def add_rule(self, rule: PolicyRule) -> None:
        if rule.effect not in {"ALLOW", "DENY"}:
            raise ValueError("Effect трябва да бъде 'ALLOW' или 'DENY'.")
        self._rules.append(rule)

    def evaluate(self, request: AccessRequest) -> tuple[bool, str]:
        matched_allow: str | None = None

        for rule in self._rules:
            if rule.condition(request):
                if rule.effect == "DENY":
                    return False, f"DENIED by rule '{rule.name}'"
                if matched_allow is None:
                    matched_allow = rule.name

        if matched_allow is not None:
            return True, f"ALLOWED by rule '{matched_allow}'"

        return False, "DENIED by default (Fail-Closed)"
```

---

## 3. HMAC-SHA256 Webhook Signer & Verifier (Anti-Replay Protection)

Подписва и верифицира входящи Webhook събития чрез обвързване на `timestamp` и суровото тяло (`raw_body`), предотвратявайки Replay атаки и подмяна на съдържанието:

```python
class WebhookSignatureVerifier:
    def __init__(self, shared_secret: bytes, max_age_seconds: int = 300) -> None:
        if not shared_secret:
            raise ValueError("Webhook тайният ключ не може да е празен.")
        self._secret = shared_secret
        self._max_age = max_age_seconds

    def sign(self, raw_body: bytes, timestamp: int) -> str:
        signed_payload = f"{timestamp}.".encode("ascii") + raw_body
        digest = hmac.new(self._secret, signed_payload, hashlib.sha256).hexdigest()
        return f"t={timestamp},v1={digest}"

    def verify(self, raw_body: bytes, signature_header: str, now: int | None = None) -> bool:
        if not signature_header:
            raise SecurityValidationError("Липсва X-Webhook-Signature хедър.")

        parts: dict[str, str] = {}
        for item in signature_header.split(","):
            if "=" in item:
                k, v = item.strip().split("=", 1)
                parts[k] = v

        if "t" not in parts or "v1" not in parts:
            raise SecurityValidationError("Невалиден формат на X-Webhook-Signature.")

        try:
            timestamp = int(parts["t"])
        except ValueError as exc:
            raise SecurityValidationError("Невалиден timestamp в подписа.") from exc

        current_ts = int(time.time() if now is None else now)
        if abs(current_ts - timestamp) > self._max_age:
            raise SecurityValidationError("Webhook заявката е извън допустимия времеви прозорец (Replay защита).")

        signed_payload = f"{timestamp}.".encode("ascii") + raw_body
        expected_digest = hmac.new(self._secret, signed_payload, hashlib.sha256).hexdigest()

        if not hmac.compare_digest(expected_digest, parts["v1"]):
            raise SecurityValidationError("Невалиден HMAC-SHA256 подпис на Webhook заявката.")

        return True
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`PyJWT` + `cryptography` (`PyJWKClient`):** Продукционен стандарт за асиметрична валидация (`RS256`, `ES256`, `EdDSA`) с автоматично извличане и кеширане на публичните ключове от `/.well-known/jwks.json` на Identity Provider-а (Auth0, Keycloak, Cognito, Entra ID).
* **`Authlib`:** Пълнофункционална библиотека за OAuth 2.1 / OIDC клиенти и сървъри с вградена поддръжка за PKCE, DPoP (Demonstrating Proof-of-Possession) и автоматична ротация на Refresh Tokens.
* **Open Policy Agent (OPA) / `oso` / `pycasbin`:** Външни и вградени Policy Engines за изнасяне на сложни ABAC/ReBAC правила извън кода на приложението.
* **FastAPI Security (`HTTPBearer` + `Depends`):** Декларативно извличане на Bearer токена, валидация на `scopes` (`SecurityScopes`) и инжектиране на верифициран `Principal` в endpoint-ите.

---

## 5. Unit Тестове (`pytest`)

```python
import json
import pytest


def test_jwt_validation_enforces_algorithm_pinning_and_key_rotation() -> None:
    keys = {
        "key-2026-01": b"super-secret-signing-key-v1-32bytes!",
        "key-2026-02": b"rotated-signing-key-v2-32bytes-new!",
    }
    jwt_svc = StrictJwtService(
        keyring=keys,
        active_kid="key-2026-02",
        expected_issuer="devlibrary.io",
        expected_audience="billing-api",
    )

    token = jwt_svc.issue_token(
        subject="user-77",
        scopes=["invoices:read"],
        ttl_seconds=600,
        now=1_700_000_000,
    )
    claims = jwt_svc.verify_token(token, now=1_700_000_100)
    assert claims["sub"] == "user-77"
    assert claims["scope"] == "invoices:read"

    # Атака с подмяна на алгоритъма на "none" трябва да бъде отхвърлена
    _, payload_seg, _ = token.split(".")
    none_header = _b64url_encode(json.dumps({"alg": "none", "typ": "JWT"}).encode("utf-8"))
    forged_none = f"{none_header}.{payload_seg}."
    with pytest.raises(SecurityValidationError, match="Забранен или неподдържан алгоритъм"):
        jwt_svc.verify_token(forged_none, now=1_700_000_100)

    # Изтекъл токен трябва да бъде отхвърлен
    with pytest.raises(SecurityValidationError, match="изтекъл"):
        jwt_svc.verify_token(token, now=1_700_000_700)


def test_abac_engine_prevents_bola_and_enforces_explicit_deny() -> None:
    engine = AbacPolicyEngine()

    # Изрична забрана при достъп от несигурна мрежа за чувствителни ресурси
    engine.add_rule(
        PolicyRule(
            name="deny-untrusted-ip-for-confidential",
            effect="DENY",
            condition=lambda r: r.resource.get("classification") == "confidential"
            and not r.environment.get("is_corporate_vpn", False),
        )
    )

    # Разрешение само за собственика на ресурса в същия тенант (защита срещу BOLA/IDOR)
    engine.add_rule(
        PolicyRule(
            name="allow-owner-same-tenant",
            effect="ALLOW",
            condition=lambda r: r.action == "read"
            and r.subject.get("tenant_id") == r.resource.get("tenant_id")
            and r.subject.get("user_id") == r.resource.get("owner_id"),
        )
    )

    # 1. Собственикът чете своя ресурс през VPN -> ALLOW
    ok_req = AccessRequest(
        subject={"user_id": "u-1", "tenant_id": "t-acme"},
        resource={
            "id": "doc-9",
            "owner_id": "u-1",
            "tenant_id": "t-acme",
            "classification": "confidential",
        },
        action="read",
        environment={"is_corporate_vpn": True},
    )
    allowed, _ = engine.evaluate(ok_req)
    assert allowed is True

    # 2. Същият собственик без VPN -> DENY (Explicit DENY печели пред ALLOW)
    no_vpn_req = AccessRequest(
        subject=ok_req.subject,
        resource=ok_req.resource,
        action="read",
        environment={"is_corporate_vpn": False},
    )
    allowed_no_vpn, reason = engine.evaluate(no_vpn_req)
    assert allowed_no_vpn is False
    assert "DENIED by rule" in reason

    # 3. Друг потребител в същия тенант (BOLA/IDOR опит) -> DENY (Fail-Closed)
    bola_req = AccessRequest(
        subject={"user_id": "u-attacker", "tenant_id": "t-acme"},
        resource=ok_req.resource,
        action="read",
        environment={"is_corporate_vpn": True},
    )
    allowed_bola, _ = engine.evaluate(bola_req)
    assert allowed_bola is False


def test_webhook_verifier_detects_tampering_and_replay_attacks() -> None:
    verifier = WebhookSignatureVerifier(shared_secret=b"whsec_live_9876543210", max_age_seconds=300)
    raw_body = b'{"event":"payment.succeeded","amount":4990}'
    ts = 1_700_000_000

    sig_header = verifier.sign(raw_body, timestamp=ts)
    assert verifier.verify(raw_body, sig_header, now=ts + 120) is True

    # Подправено тяло на заявката
    tampered_body = b'{"event":"payment.succeeded","amount":999999}'
    with pytest.raises(SecurityValidationError, match="Невалиден HMAC-SHA256"):
        verifier.verify(tampered_body, sig_header, now=ts + 120)

    # Replay атака след изтичане на 300-секундния прозорец
    with pytest.raises(SecurityValidationError, match="Replay защита"):
        verifier.verify(raw_body, sig_header, now=ts + 305)
```

---

[⬅️ Предишна](16-00-Zero-Trust-Security-And-API-Security-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-02-Zero-Trust-Security-And-API-Security-Patterns-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns


