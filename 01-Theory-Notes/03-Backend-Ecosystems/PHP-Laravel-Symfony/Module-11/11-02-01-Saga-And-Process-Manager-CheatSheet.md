[⬅️ 11-02-00. Saga и Process Manager с Компенсации: Концепции](11-02-00-Saga-And-Process-Manager-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-03-00. Еволюция на Event Схеми и Tolerant Reader: Концепции](11-03-00-Event-Schema-Evolution-Concepts.md)

---

# 11-02-01. Saga и Process Manager CheatSheet

**Цел:** Компактен **PHP 8.3+** Saga runner с детерминирани ключове за идемпотентност на всяка стъпка и автоматично изпълнение на компенсациите в обратен ред при отказ.

## 1. Договор за Saga стъпка и оркестратор с обратна компенсация

```php
<?php

declare(strict_types=1);

interface SagaStepInterface
{
    public function name(): string;

    /** @param array<string, mixed> \$context */
    public function execute(string \(idempotencyKey, array &\)context): void;

    /** @param array<string, mixed> \$context */
    public function compensate(string idempotencyKey, array context): void;
}

final readonly class SagaExecutionResult
{
    /** @param list<string> \$compensatedSteps */
    public function __construct(
        public bool \$succeeded,
        public ?string \$failedStep = null,
        public array \$compensatedSteps = [],
    ) {}
}

final class CheckoutSagaRunner
{
    /** @param list<SagaStepInterface> \$steps */
    public function __construct(
        private readonly array \$steps,
    ) {}

    /** @param array<string, mixed> \$context */
    public function run(string \(sagaId, array &\)context): SagaExecutionResult
    {
        /** @var list<SagaStepInterface> \(completed */\)completed = [];

        foreach (\$this->steps as \(step) {\)execKey = sprintf('saga:%s:exec:%s', sagaId, step->name());

            try {
                \$step->execute(execKey, context);
                \(completed[] =\)step;
            } catch (\Throwable) {
                \$compensated = [];

                foreach (array_reverse(completed) as doneStep) {
                    \(compKey = sprintf('saga:\%s:comp:\%s',\)sagaId, \(doneStep->name());\)doneStep->compensate(compKey, context);
                    \(compensated[] =\)doneStep->name();
                }

                return new SagaExecutionResult(
                    succeeded: false,
                    failedStep: \$step->name(),
                    compensatedSteps: \$compensated,
                );
            }
        }

        return new SagaExecutionResult(succeeded: true);
    }
}
```

## 2. Таблица за персистентно състояние на дългоживеещ Process Manager

```sql
CREATE TABLE checkout_sagas (
    saga_id UUID PRIMARY KEY,
    tenant_id UUID NOT NULL,
    order_id UUID NOT NULL UNIQUE,
    state VARCHAR(32) NOT NULL CHECK (
        state IN ('started', 'stock_reserved', 'payment_captured', 'completed', 'compensating', 'compensated')
    ),
    payload JSONB NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

---

[⬅️ 11-02-00. Saga и Process Manager с Компенсации: Концепции](11-02-00-Saga-And-Process-Manager-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-03-00. Еволюция на Event Схеми и Tolerant Reader: Концепции](11-03-00-Event-Schema-Evolution-Concepts.md)

© 2026 Dev-Library / 11-02-01. Saga и Process Manager CheatSheet
