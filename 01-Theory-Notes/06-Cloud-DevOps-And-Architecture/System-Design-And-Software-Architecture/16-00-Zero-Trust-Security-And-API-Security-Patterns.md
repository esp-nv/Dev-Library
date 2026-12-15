[⬅️ Предишна](15-04-Multi-Tenancy-And-SaaS-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-01-Zero-Trust-Security-And-API-Security-Patterns-Python.md)

---

# 🛡️ 16-00. Zero-Trust Security, OAuth2/OIDC & API Security Patterns (Теория и Архитектура)

**Резюме:** Архитектурно ръководство за проектиране на сигурни разпределени системи и API по модела **Zero-Trust Security („Never Trust, Always Verify“)**. Разглежда прехода от периметрова защита към криптографска верификация на всяка заявка, модерните потоци в **OAuth 2.1 / OpenID Connect (Authorization Code + PKCE, Client Credentials)**, вътрешната структура и защита на **JWT (JSON Web Tokens) и JWKS Key Rotation**, **RBAC (Role-Based)** срещу **ABAC / ReBAC (Attribute & Relationship-Based Access Control)**, **mTLS (Mutual TLS)** и **Service-to-Service Identity (SPIFFE/SPIRE)**, криптографско подписване на заявки (**HMAC-SHA256 Webhooks & Anti-Replay Protection**), както и **Defense in Depth** срещу OWASP API Security Top 10 (BOLA/IDOR, SSRF, Mass Assignment).

---

## 1. Основна Идея: Zero-Trust Архитектура

Класическият модел **„Castle-and-Moat“ (Замък и ров)** приема, че всичко извън корпоративната мрежа е враждебно, а всичко вътре е безопасно. В облачни среди, микросървиси и хибридна работа този модел се проваля: компрометирането на един контейнер или откраднат API ключ дава на атакуващия свободен достъп (Lateral Movement) до цялата вътрешна мрежа.

**Zero-Trust Architecture (NIST SP 800-207)** премахва концепцията за „доверена вътрешна мрежа“ и налага три основни принципа:
1. **Verify Explicitly (Изрична верификация):** Всяка заявка — независимо дали идва от публичния интернет или от съседен микросървис в същия Kubernetes клъстер — се автентикира и оторизира на базата на идентичност, контекст и политики.
2. **Use Least Privilege Access (Минимални привилегии):** Потребителите и услугите получават само тясно дефинирани права (`scopes`), валидни за кратък период от време (Short-Lived Tokens / JIT Access).
3. **Assume Breach (Предполагай пробив):** Системата е проектирана така, че компрометирането на един компонент да има минимален радиус на поражение (Blast Radius) чрез микросегментация, криптиране в покой и при пренос (mTLS) и строг одит.

---

## 2. OAuth 2.1, OpenID Connect (OIDC) и JWT Архитектура

### 2.1. Разграничение между Authentication и Authorization
* **OpenID Connect (OIDC) — Authentication (Кой си ти?):** Слой върху OAuth 2.0, който удостоверява самоличността на потребителя и издава **`ID Token`** (JWT с claims като `sub`, `email`, `name`). Предназначен е за клиентското приложение, **не** за достъп до ресурсни API-та.
* **OAuth 2.1 — Authorization (Какво имаш право да правиш?):** Делегира права за достъп до ресурси чрез **`Access Token`** с конкретни `scopes` (напр. `orders:read`, `payments:write`). В OAuth 2.1 опасните потоци (*Implicit Flow* и *Resource Owner Password Credentials*) са премахнати, а **PKCE** е задължителен за всички публични и конфиденциални клиенти.

```text
┌──────────┐   1. /authorize + code_challenge (S256)   ┌──────────────────┐
│  Client  │ ────────────────────────────────────────▶ │  Authorization   │
│ (SPA/App)│ ◀──────────────────────────────────────── │  Server (IdP)    │
└────┬─────┘   2. Authorization Code                   │ (Auth0/Keycloak) │
     │                                                 └────────▲─────────┘
     │         3. /token + code + code_verifier                 │
     ├──────────────────────────────────────────────────────────┘
     │         4. Access Token (JWT) + Refresh Token (Rotating)
     │
     │         5. GET /api/v1/orders (Bearer <Access Token>)
     ▼
┌──────────────────┐   6. Verify Signature via Cached JWKS
│ Resource Server  │ ─────────────────────────────────────────▶ [200 OK / 403]
│  (API Gateway)   │
└──────────────────┘
```

### 2.2. Критични правила при валидация на JWT (JSON Web Tokens)
Приемането на JWT без пълна валидация на хедъра и claims е една от най-честите критични уязвимости:
1. **Strict Algorithm Pinning:** Никога не се доверявайте на `alg` полето от самия токен без бял списък (Allowlist — напр. само `RS256` или `ES256`). Предотвратява атаките `"alg": "none"` и RS256-to-HS256 Key Confusion.
2. **JWKS (JSON Web Key Set) & `kid` Rotation:** Resource Server-ът кешира публичните ключове на IdP по техния Key ID (`kid`), като при непознат `kid` обновява JWKS с rate limit защита срещу DoS.
3. **Задължителни Claims:** Проверка на `iss` (Issuer), `aud` (Audience — че токенът е издаден конкретно за това API, а не за друга услуга), `exp` (Expiration с минимален `clock_skew` от 30–60 сек.) и `nbf` (Not Before).

---

## 3. Модели за Контрол на Достъпа (RBAC, ABAC, ReBAC)

| Модел | Механизъм на решение | Предимства | Недостатъци / Ограничения |
| :--- | :--- | :--- | :--- |
| **RBAC** *(Role-Based)* | Правата са обвързани с роли (`Admin`, `Editor`, `Viewer`). | Лесен за разбиране, имплементация и одит. | **Role Explosion** при сложни бизнес правила („може да редактира само фактури под 5000 лв. в своя отдел“). |
| **ABAC** *(Attribute-Based)* | Динамични политики (OPA / Rego, Cedar) върху атрибути на потребителя, ресурса и средата. | Изключителна гъвкавост (време, IP, департамент, сума, класификация). | По-труден за отстраняване на грешки и проследяване „кой до какво има достъп“. |
| **ReBAC** *(Relationship-Based)* | Граф на релациите между субекти и обекти (Google Zanzibar, OpenFGA, SpiceDB). | Идеален за йерархични ресурси (папки, документи, екипи, споделяне). | Изисква поддръжка на граф на релациите и синхронизация на събития. |

> **Защита срещу BOLA / IDOR (Broken Object Level Authorization):** При всяко извличане на ресурс по ID (`GET /invoices/9812`), API-то трябва да провери дали текущият `sub` (и `tenant_id`) притежава или има изрично право върху обект `9812`, а не само дали притежава роля `user`.

---

## 4. Service-to-Service Security, mTLS & Webhook Signing

### 4.1. Mutual TLS (mTLS) и SPIFFE
При стандартен TLS само клиентът проверява сертификата на сървъра. При **mTLS** и двете страни представят криптографски X.509 сертификати (управлявани автоматично от Service Mesh като **Istio** или **Linkerd** с кратка валидност от 24 часа), като идентичността на услугата е кодирана в URI SAN полето (напр. `spiffe://prod.cluster/ns/payments/sa/billing-api`).

### 4.2. Криптографско подписване на Webhooks (HMAC-SHA256 + Anti-Replay)
Когато външни системи (Stripe, GitHub, партньори) изпращат събития към наш Webhook endpoint:
1. Изпращачът изчислява `HMAC-SHA256(secret, "{timestamp}.{raw_body}")` и го подава в хедър `X-Signature`.
2. Получателят проверява дали `|now - timestamp| <= 300s` (защита срещу **Replay Attack**).
3. Сравнява подписите чрез **Constant-Time Comparison** (`hmac.compare_digest` / `CryptographicOperations.FixedTimeEquals` / `crypto.timingSafeEqual` / `MessageDigest.isEqual`), за да предотврати **Timing Side-Channel Attack**.

---

## 5. Сравнителна Матрица: Защита на API Слоевете (Defense in Depth)

| Слой на защита | Заплаха (OWASP API Top 10) | Архитектурна контрамярка |
| :--- | :--- | :--- |
| **Transport & Edge** | MITM, DDoS, Credential Stuffing | TLS 1.3, mTLS вътрешно, WAF, Adaptive Rate Limiting |
| **Authentication** | Token Forgery, Replay, Session Hijacking | OAuth 2.1 + PKCE, Short-lived JWT (5–15 мин.), Sender-Constrained Tokens (DPoP) |
| **Authorization** | BOLA (IDOR), BFLA (Function Level) | Policy Engine (ABAC/ReBAC), Object-level ownership checks, Fail-Closed default |
| **Input & Payload** | Mass Assignment, Injection, SSRF | Строга схема (JSON Schema / DTO), Allowlist на полета, Egress Proxy за outbound HTTP |
| **Secrets & Keys** | Изтичане на ключове в Git / ENV | Vault / KMS / Cloud Secret Manager, автоматична ротация на ключове |

---

## 6. Навигация към Имплементациите по Езици

* 🐍 **Python 3.11+:** [16-01-Zero-Trust-Security-And-API-Security-Patterns-Python.md](16-01-Zero-Trust-Security-And-API-Security-Patterns-Python.md) — HMAC-SHA256 JWT Validator (Algorithm Pinning & Claims), ABAC Policy Engine, HMAC Webhook Signer/Verifier (Anti-Replay + Constant-Time) & `pytest` тестове.
* 🔷 **C# / .NET 8+:** [16-02-Zero-Trust-Security-And-API-Security-Patterns-CSharp.md](16-02-Zero-Trust-Security-And-API-Security-Patterns-CSharp.md) — Strict JWT Validator, Attribute-Based Policy Evaluator, Constant-Time Webhook Verifier & xUnit тестове.
* 🟨 **JavaScript / Node.js 20+:** [16-03-Zero-Trust-Security-And-API-Security-Patterns-JavaScript.md](16-03-Zero-Trust-Security-And-API-Security-Patterns-JavaScript.md) — `node:crypto` JWT & Webhook Verifiers, ABAC Engine & `node:test` тестове.
* ☕ **Java 21+:** [16-04-Zero-Trust-Security-And-API-Security-Patterns-Java.md](16-04-Zero-Trust-Security-And-API-Security-Patterns-Java.md) — `javax.crypto.Mac` JWT & Webhook Verifiers, ABAC Policy Evaluator & JUnit 5 тестове.

---

[⬅️ Предишна](15-04-Multi-Tenancy-And-SaaS-Architecture-Patterns-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](16-01-Zero-Trust-Security-And-API-Security-Patterns-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
