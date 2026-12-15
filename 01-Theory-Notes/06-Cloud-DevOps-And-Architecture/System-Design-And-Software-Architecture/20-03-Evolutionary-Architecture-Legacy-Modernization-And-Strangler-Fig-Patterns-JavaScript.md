[⬅️ Предишна](20-02-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-04-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Java.md)

---

# 🟨 20-03. Evolutionary Architecture, Legacy Modernization & Strangler Fig Patterns — JavaScript / Node.js 20+

**Резюме:** Продукционна имплементация на шаблоните за **еволюционна архитектура (Evolutionary Architecture) и поетапна модернизация на наследени системи (Legacy Modernization)** в **JavaScript / Node.js 20+ (ESM)**. Покрива **Strangler Fig Router** с детерминистично канари пренасочване (SHA-256 Consistent Bucketing), **Branch by Abstraction**, **Anti-Corruption Layer (ACL)** за изолация на модерния домейн от остарели структури, **Parallel Run / Shadow Experiment Runner** с автоматично улавяне на разминавания (*diff*), **Architectural Fitness Functions** за статична проверка на импорти, продукционни JS/TS инструменти (**`dependency-cruiser`**, **`@openfeature/server-sdk`**, **`zod`**, **`http-proxy-middleware`**) и изолирани **`node:test`** тестове.

---

## 1. Anti-Corruption Layer (ACL) & Branch by Abstraction

Изолира чистия домейн модел (`Invoice`) от наследената система (`LegacyBillingSystem`) и предоставя единен интерфейс (`BillingGateway`), позволяващ плавно превключване по модела **Branch by Abstraction**:

```javascript
// evolutionary-patterns.mjs

export const InvoiceStatus = Object.freeze({
  PENDING: 'PENDING',
  PAID: 'PAID',
  OVERDUE: 'OVERDUE',
});

export class LegacyBillingSystem {
  fetchRawRecord(invNum) {
    return {
      INV_NO: invNum,
      CUST_CD: 'C-00981',
      AMT_STR: '149.90',
      CCY_ID: 978, // ISO-4217 числов код за EUR
      STAT_FLG: 2, // 1=Open, 2=Settled, 9=Delinquent
    };
  }
}

export class LegacyBillingAclAdapter {
  static #CURRENCY_MAP = new Map([
    [978, 'EUR'],
    [840, 'USD'],
    [975, 'BGN'],
  ]);

  static #STATUS_MAP = new Map([
    [1, InvoiceStatus.PENDING],
    [2, InvoiceStatus.PAID],
    [9, InvoiceStatus.OVERDUE],
  ]);

  constructor(legacyClient) {
    this.legacyClient = legacyClient;
  }

  getInvoice(invoiceId) {
    const raw = this.legacyClient.fetchRawRecord(invoiceId);

    const currency = LegacyBillingAclAdapter.#CURRENCY_MAP.get(raw.CCY_ID);
    if (!currency) {
      throw new Error(`Неподдържан Legacy валутен код: ${raw.CCY_ID}`);
    }

    const status = LegacyBillingAclAdapter.#STATUS_MAP.get(raw.STAT_FLG);
    if (!status) {
      throw new Error(`Непознат Legacy статус флаг: ${raw.STAT_FLG}`);
    }

    return Object.freeze({
      invoiceId: String(raw.INV_NO),
      customerId: String(raw.CUST_CD),
      amountCents: Math.round(Number(raw.AMT_STR) * 100),
      currency,
      status,
    });
  }
}

export class ModernBillingService {
  constructor(invoicesMap) {
    this.invoicesMap = invoicesMap;
  }

  getInvoice(invoiceId) {
    const found = this.invoicesMap.get(invoiceId);
    if (!found) {
      throw new Error(`Фактура ${invoiceId} не е намерена.`);
    }
    return found;
  }
}
```

---

## 2. Strangler Fig Router & Parallel Shadow Runner

**StranglerFigRouter** насочва детерминистичен процент от трафика към новата услуга чрез SHA-256 хеширане на `routingKey`, а **ShadowExperimentRunner** изпълнява и двете имплементации в паралелен режим (*Dark Launch*), като връща отговора на контролната (Legacy) система и логва всяко разминаване:

```javascript
import { createHash } from 'node:crypto';

export class StranglerFigRouter {
  #canaryPercentage = 0;

  constructor(legacyHandler, modernHandler, canaryPercentage = 0) {
    this.legacyHandler = legacyHandler;
    this.modernHandler = modernHandler;
    this.canaryPercentage = canaryPercentage;
  }

  get canaryPercentage() {
    return this.#canaryPercentage;
  }

  set canaryPercentage(value) {
    if (!Number.isInteger(value) || value < 0 || value > 100) {
      throw new RangeError('canaryPercentage трябва да е цяло число между 0 и 100.');
    }
    this.#canaryPercentage = value;
  }

  #bucketForKey(routingKey) {
    const digest = createHash('sha256').update(routingKey, 'utf8').digest();
    const uint32 = digest.readUInt32BE(0);
    return uint32 % 100;
  }

  async route(routingKey, request) {
    if (this.#canaryPercentage === 0) {
      return { target: 'legacy', response: await this.legacyHandler(request) };
    }
    if (this.#canaryPercentage === 100) {
      return { target: 'modern', response: await this.modernHandler(request) };
    }

    const bucket = this.#bucketForKey(routingKey);
    if (bucket < this.#canaryPercentage) {
      return { target: 'modern', response: await this.modernHandler(request) };
    }
    return { target: 'legacy', response: await this.legacyHandler(request) };
  }
}

export class ShadowExperimentRunner {
  constructor(controlFn, candidateFn, comparator = (a, b) => Object.is(a, b)) {
    this.controlFn = controlFn;
    this.candidateFn = candidateFn;
    this.comparator = comparator;
    this.mismatches = [];
    this.totalRuns = 0;
  }

  async execute(request) {
    this.totalRuns += 1;
    const controlValue = await this.controlFn(request);

    try {
      const candidateValue = await this.candidateFn(request);
      if (!this.comparator(controlValue, candidateValue)) {
        this.mismatches.push({
          request,
          controlResult: controlValue,
          candidateResult: candidateValue,
          candidateError: null,
        });
      }
    } catch (err) {
      this.mismatches.push({
        request,
        controlResult: controlValue,
        candidateResult: null,
        candidateError: `${err.name}: ${err.message}`,
      });
    }

    return controlValue;
  }
}
```

---

## 3. Architectural Fitness Functions

Автоматизирана проверка на архитектурни правила върху ESM модули, която гарантира, че слоят `domain/` не съдържа забранени импорти към `legacy/` или `infrastructure/`:

```javascript
const IMPORT_REGEX = /(?:import\s+(?:[\s\S]*?\s+from\s+)?|import\s*\()\s*['"]([^'"]+)['"]/g;

export function verifyDomainLayerIsolation(moduleSources, domainPrefix, forbiddenSubstrings) {
  const violations = [];

  for (const [modulePath, sourceCode] of Object.entries(moduleSources)) {
    if (!modulePath.startsWith(domainPrefix)) {
      continue;
    }

    for (const match of sourceCode.matchAll(IMPORT_REGEX)) {
      const specifier = match[1];
      if (forbiddenSubstrings.some((forbidden) => specifier.includes(forbidden))) {
        violations.push({
          sourceModule: modulePath,
          forbiddenImport: specifier,
        });
      }
    }
  }

  return violations;
}
```

---

## 4. Продукционни Инструменти в JavaScript / Node.js Екосистемата

* **`dependency-cruiser`:** Индустриален инструмент за валидиране и визуализиране на зависимости между модули като **Architectural Fitness Functions** в CI/CD.
* **`@openfeature/server-sdk` / `unleash-client`:** Стандартизирани Feature Flags за **Branch by Abstraction** и процентно превключване при **Strangler Fig**.
* **`zod`:** Строга runtime валидация и парсиране на наследени JSON/XML отговори в **Anti-Corruption Layer (ACL)**.
* **`http-proxy-middleware` / Fastify Gateway:** Динамично маршрутизиране и mirroring (Shadow Traffic) на HTTP заявки на ниво API Gateway.

---

## 5. Unit Тестове (`node:test`)

```javascript
import { describe, it } from 'node:test';
import assert from 'node:assert/strict';
import {
  InvoiceStatus,
  LegacyBillingSystem,
  LegacyBillingAclAdapter,
  StranglerFigRouter,
  ShadowExperimentRunner,
  verifyDomainLayerIsolation,
} from './evolutionary-patterns.mjs';

describe('Evolutionary Architecture & Strangler Fig Patterns', () => {
  it('превежда Legacy записа към чист домейн модел чрез Anti-Corruption Layer', () => {
    const legacy = new LegacyBillingSystem();
    const gateway = new LegacyBillingAclAdapter(legacy);

    const invoice = gateway.getInvoice('INV-2026-01');

    assert.deepEqual(invoice, {
      invoiceId: 'INV-2026-01',
      customerId: 'C-00981',
      amountCents: 14990,
      currency: 'EUR',
      status: InvoiceStatus.PAID,
    });
  });

  it('маршрутизира трафика детерминистично чрез StranglerFigRouter', async () => {
    const router = new StranglerFigRouter(
      async (req) => `legacy:${req}`,
      async (req) => `modern:${req}`,
      30,
    );

    const first = await router.route('tenant-alpha', 'payload');
    const second = await router.route('tenant-alpha', 'payload');
    assert.deepEqual(first, second);

    router.canaryPercentage = 100;
    const cutover = await router.route('tenant-any', 'payload');
    assert.deepEqual(cutover, { target: 'modern', response: 'modern:payload' });
  });

  it('улавя разминавания и грешки в Shadow режим без да засяга клиента', async () => {
    const legacyTax = async (cents) => Math.round(cents * 0.2);
    const buggyModernTax = async (cents) => {
      if (cents > 100000) {
        throw new Error('Грешка при големи суми');
      }
      return Math.round(cents * 0.19);
    };

    const runner = new ShadowExperimentRunner(legacyTax, buggyModernTax);

    assert.equal(await runner.execute(10000), 2000);
    assert.equal(await runner.execute(200000), 40000);

    assert.equal(runner.totalRuns, 2);
    assert.equal(runner.mismatches.length, 2);
    assert.equal(runner.mismatches[0].candidateResult, 1900);
    assert.equal(runner.mismatches[1].candidateError, 'Error: Грешка при големи суми');
  });

  it('открива забранени импорти към Legacy в домейновия слой чрез Fitness Function', () => {
    const codebase = {
      'src/domain/invoice.mjs': "import { calc } from './tax.mjs';\n",
      'src/domain/broken.mjs': "import { soap } from '../legacy/soapClient.mjs';\n",
      'src/acl/adapter.mjs': "import { soap } from '../legacy/soapClient.mjs';\n",
    };

    const violations = verifyDomainLayerIsolation(codebase, 'src/domain/', ['/legacy/', '/infrastructure/']);

    assert.deepEqual(violations, [
      {
        sourceModule: 'src/domain/broken.mjs',
        forbiddenImport: '../legacy/soapClient.mjs',
      },
    ]);
  });
});
```

---

[⬅️ Предишна](20-02-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-04-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Java.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
