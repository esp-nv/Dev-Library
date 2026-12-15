[⬅️ Предишна](14-04-Observability-Distributed-Tracing-And-Telemetry-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-01-Multi-Tenancy-And-SaaS-Architecture-Patterns-Python.md)

---

# 🏢 15-00. Multi-Tenancy & SaaS Architecture Patterns (Теория и Архитектура)

**Резюме:** Архитектурно ръководство за проектиране на **Multi-Tenant SaaS (Software-as-a-Service)** платформи. Разглежда моделите за изолация на данни (**Silo**, **Pool** и **Bridge / Hybrid**), нивата на споделяне на compute и storage ресурси, **Tenant Context Resolution & Propagation** (извличане на `tenant_id` от JWT claims, субдомейн или HTTP хедъри), **Row-Level Security (RLS)** и автоматично инжектиране на tenant филтри, **Noisy Neighbor** проблема и стратегии за изолация на производителността (**Tenant-Aware Rate Limiting & Fair Queuing**), **Control Plane vs. Application Plane** архитектура, както и **Tenant Onboarding & Tiered Entitlements (Feature Flags)**.

---

## 1. Основна Идея и Проблемът на Multi-Tenancy

В класическия Single-Tenant софтуер всеки клиент получава собствено копие на приложението и базата данни. В **SaaS (Software-as-a-Service)** архитектурата целта е множество организации (**Tenants**) да използват една обща платформа с минимални оперативни разходи (COGS), без да се допуска изтичане на данни или деградация на услугата между тях.

### Трите фундаментални стълба на SaaS дизайна:
1. **Data Isolation (Изолация на данните):** Гаранция на ниво архитектура и база данни, че Tenant A никога не може да прочете, промени или изтрие данните на Tenant B (дори при софтуерен бъг в бизнес логиката).
2. **Performance Isolation (Изолация на производителността / Noisy Neighbor):** Предотвратяване на ситуация, в която един хиперактивен клиент (напр. пускащ тежък отчет или импорт на 1 милион записа) изчерпва CPU, IOPS или connection pool-а и забавя всички останали клиенти.
3. **Agility & Operational Efficiency (Оперативна ефективност):** Еднократно внедряване на нови версии (Zero-downtime deployment), централизирано наблюдение (Observability по `tenant_id`) и автоматизирано включване на нови клиенти (Self-Service Onboarding).

---

## 2. Модели за Изолация на Данни (Silo, Pool, Bridge)

Изборът на модел за съхранение на данните е най-критичното решение в мулти-тенант архитектурата:

```text
  1. SILO MODEL                  2. BRIDGE MODEL                3. POOL MODEL
┌─────────┐ ┌─────────┐      ┌─────────────────────┐      ┌─────────────────────┐
│App Tier │ │App Tier │      │  Shared App Tier    │      │  Shared App Tier    │
└────┬────┘ └────┬────┘      └──────┬───────┬──────┘      └──────────┬──────────┘
     │           │                  │       │                        │
     ▼           ▼                  ▼       ▼                        ▼
┌─────────┐ ┌─────────┐      ┌──────────┐ ┌──────────┐    ┌─────────────────────┐
│  DB A   │ │  DB B   │      │ Schema A │ │ Schema B │    │   Shared DB & Table │
│(TenantA)│ │(TenantB)│      │(TenantA) │ │(TenantB) │    │ [tenant_id | data ] │
└─────────┘ └─────────┘      └──────────┘ └──────────┘    └─────────────────────┘
```

### Сравнителна матрица на моделите

| Характеристика | Silo (Изолирани ресурси) | Bridge / Hybrid (Отделна схема / БД) | Pool (Споделени таблици + `tenant_id`) |
| :--- | :--- | :--- | :--- |
| **Изолация на данните** | **Най-висока** (физическа/инстанционна) | **Висока** (логическа на ниво схема/БД) | **Логическа** (чрез `tenant_id` колона и RLS) |
| **Noisy Neighbor риск** | **Минимален** | **Умерен** (споделен DB сървър/IOPS) | **Висок** (изисква строг throttling и индекси) |
| **Цена на клиент (COGS)** | **Висока** (фиксиран overhead на тенант) | **Средна** | **Най-ниска** (максимална плътност) |
| **Схематични миграции** | Труднo (хиляди БД за мигриране) | Средно (скриптирано по схеми) | **Най-лесно** (една миграция за всички) |
| **Подходящ за** | Enterprise, банки, здравеопазване (HIPAA) | B2B Mid-Market, балансиран SaaS | B2C, SMB, Freemium с хиляди тенанти |

> **Best Practice (Tiered Hybrid Model):** Модерните SaaS платформи често комбинират **Pool** модел за Free/Standard клиенти и **Silo** модел за Enterprise клиенти, като приложението абстрахира физическото местоположение чрез **Tenant Storage Router** (Lookup таблица: `tenant_id -> connection_string / schema`).

---

## 3. Control Plane vs. Application Plane

Зрялата SaaS архитектура разделя системата на две ясно обособени равнини:

```text
┌──────────────────────────────────────────────────────────────────────┐
│                           CONTROL PLANE                              │
│  ┌──────────────┐  ┌───────────────┐  ┌──────────────┐  ┌─────────┐  │
│  │  Onboarding  │  │ Identity &    │  │ Billing &    │  │ Tenant  │  │
│  │  Orchestrator│  │ Auth (IdP)    │  │ Metering     │  │ Config  │  │
│  └──────────────┘  └───────────────┘  └──────────────┘  └─────────┘  │
└──────────────────────────────────┬───────────────────────────────────┘
                                   │ Tenant Metadata, Tiers, Quotas
                                   ▼
┌──────────────────────────────────────────────────────────────────────┐
│                         APPLICATION PLANE                            │
│  ┌────────────────────────────────────────────────────────────────┐  │
│  │  API Gateway / Tenant Context Middleware (JWT -> TenantContext)│  │
│  └───────────────────────────────┬────────────────────────────────┘  │
│                                  ▼                                   │
│  ┌────────────────┐  ┌─────────────────────┐  ┌───────────────────┐  │
│  │ Tenant-Aware   │  │ Tenant-Scoped       │  │ Data Access Layer │  │
│  │ Rate Limiter   │  │ Cache (tenant:key)  │  │ (RLS / Sharding)  │  │
│  └────────────────┘  └─────────────────────┘  └───────────────────┘  │
└──────────────────────────────────────────────────────────────────────┘
```

* **Control Plane (Контролна равнина):** Управлява жизнения цикъл на самите тенанти — регистрация (Provisioning), потребители и роли (RBAC), абонаментни планове (Tiers), лимити (Quotas), фактуриране (Billing/Metering) и админ портал за операторите на SaaS-а.
* **Application Plane (Приложна равнина):** Изпълнява същинската бизнес логика на продукта. Тя никога не приема `tenant_id` от тялото на HTTP заявката (Request Body) или query параметър без криптографска верификация!

---

## 4. Жизнен цикъл на заявката и Защита на данните (Defense in Depth)

### 4.1. Извличане на Tenant Context (Tenant Resolution)
Сигурните стратегии за определяне на текущия тенант в низходящ ред по надеждност:
1. **Signed JWT Claim (`tid` / `tenant_id`):** Identity Provider-ът (Auth0, Cognito, Keycloak, Entra ID) вгражда `tenant_id` и `tier` в криптографски подписан токен. Потребителят не може да подмени стойността.
2. **Dedicated Subdomain (`https://example.com`):** Подходящо за SSO (SAML/OIDC) пренасочване преди автентикация, но след вход отново се валидира спрямо JWT токена.
3. **API Key / mTLS Client Certificate:** За machine-to-machine (M2M) интеграции, където всеки ключ е обвързан с конкретен `tenant_id` в Control Plane.

### 4.2. Row-Level Security (RLS) и Индексиране в Pool Модел
* **Композитни индекси:** В Pool таблиците **всеки индекс трябва да започва с `tenant_id`** — напр. `CREATE INDEX idx_orders_tenant_created ON orders (tenant_id, created_at DESC);`. Така БД сканира само сегмента на конкретния клиент.
* **Database Row-Level Security (PostgreSQL / SQL Server):** Дори ако разработчик забрави `WHERE tenant_id = ?` в SQL заявката, самата база данни блокира достъпа чрез сесийна променлива:
  ```sql
  ALTER TABLE orders ENABLE ROW LEVEL SECURITY;
  CREATE POLICY tenant_isolation_policy ON orders
      USING (tenant_id = current_setting('app.current_tenant')::uuid);
  ```
* **Кеш изолация (Cache Key Prefixing):** В Redis или вграден кеш всеки ключ задължително съдържа префикс с тенанта: `tenant:{tenant_id}:invoices:{invoice_id}`.

---

## 5. Справяне с „Noisy Neighbor“ и Tiered Quotas

Когато стотици клиенти споделят едни и същи сървъри и опашки, един клиент може да деградира системата. Стратегии за защита:

1. **Tenant-Aware Rate Limiting (Token Bucket по `tenant_id` и `tier`):**
   * `FREE` план: 60 заявки/мин, burst до 10.
   * `PRO` план: 600 заявки/мин, burst до 50.
   * `ENTERPRISE` план: 6 000 заявки/мин, burst до 300.
2. **Fair Queuing / Shuffle Sharding за фонови задачи:**
   * Вместо една обща FIFO опашка (където 50 000 задачи на Tenant A блокират 5 задачи на Tenant B), воркерите използват **Weighted Fair Queuing (Round-Robin по тенант)** или **Shuffle Sharding** (всеки тенант се рутира към уникално подмножество от 2 от общо 8 воркера).
3. **Connection Pool & Query Timeouts:** Ограничаване на максималния брой паралелни БД конекции или `statement_timeout` на ниво тенант.

---

## 6. Сравнение на Ключови Архитектурни Компромиси

| Проблем / Сценарий | Наивен подход (Анти-шаблон) | Продукционен SaaS подход |
| :--- | :--- | :--- |
| **Определяне на тенант** | Четене на `X-Tenant-Id` хедър директно от клиента без проверка | Извличане от подписан JWT claim (`tid`) + проверка за членство |
| **Филтриране в БД** | Ръчно добавяне на `WHERE tenant_id = ?` във всяко repository | Автоматичен ORM Interceptor / Query Filter + PostgreSQL RLS |
| **Фонова обработка** | Една обща опашка без тенант приоритети | Fair Queuing / Per-Tenant concurrency caps |
| **Feature Flags & Limits** | `if (tenantId.equals("acme"))` хардкоднато в кода | **Entitlements Engine** базиран на абонаментния план (`Tier`) |
| **Телеметрия и логове** | Общи метрики без разбивка по клиент | Задължително обогатяване на логове/метрики с `tenant_id` и `tier` |

---
## 7. Навигация към Имплементациите по Езици

* 🐍 **Python 3.11+:** [15-01-Multi-Tenancy-And-SaaS-Architecture-Patterns-Python.md](15-01-Multi-Tenancy-And-SaaS-Architecture-Patterns-Python.md) — `TenantContext` (`contextvars`), Pool/Silo Storage Router, Tenant-Aware Token Bucket Rate Limiter, Entitlements Engine & `pytest` тестове.
* 🔷 **C# / .NET 8+:** [15-02-Multi-Tenancy-And-SaaS-Architecture-Patterns-CSharp.md](15-02-Multi-Tenancy-And-SaaS-Architecture-Patterns-CSharp.md) — `AsyncLocal<TenantContext>`, Query Filter Repository, Tiered Rate Limiter & xUnit тестове.
* 🟨 **JavaScript / Node.js 20+:** [15-03-Multi-Tenancy-And-SaaS-Architecture-Patterns-JavaScript.md](15-03-Multi-Tenancy-And-SaaS-Architecture-Patterns-JavaScript.md) — `AsyncLocalStorage` Tenant Resolver, Tenant-Scoped Cache/Repository, Rate Limiter & `node:test` тестове.
* ☕ **Java 21+:** [15-04-Multi-Tenancy-And-SaaS-Architecture-Patterns-Java.md](15-04-Multi-Tenancy-And-SaaS-Architecture-Patterns-Java.md) — `ThreadLocal` Tenant Context, Hybrid Storage Router, Entitlements & JUnit 5 тестове.

---

[⬅️ Предишна](14-04-Observability-Distributed-Tracing-And-Telemetry-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](15-01-Multi-Tenancy-And-SaaS-Architecture-Patterns-Python.md)

© 2026 Dev-Library / Software Architecture & Design Patterns


