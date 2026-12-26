[⬅️ 11-03-00. Еволюция на Event Схеми и Tolerant Reader: Концепции](11-03-00-Event-Schema-Evolution-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-04-00. Multi-Tenancy Изолация и PostgreSQL RLS: Концепции](11-04-00-Multi-Tenancy-Isolation-And-RLS-Concepts.md)

---

# 11-03-01. Еволюция на Event Схеми и Tolerant Reader CheatSheet

**Цел:** Готов **PHP 8.3+** конвейер за **upcasting** на версионирани събития (`OrderPlaced` от `v1` към `v2`) и **Tolerant Reader** десериализация, която игнорира непознати нови полета.

## 1. Интерфейс `EventUpcasterInterface` и верига за `OrderPlaced`

```php
<?php

declare(strict_types=1);

final readonly class EventEnvelope
{
    /** @param array<string, mixed> \$payload */
    public function __construct(
        public string \$eventId,
        public string \$eventType,
        public int \$schemaVersion,
        public string \$tenantId,
        public array \$payload,
    ) {}
}

interface EventUpcasterInterface
{
    public function supports(string eventType, int schemaVersion): bool;

    public function upcast(EventEnvelope \$envelope): EventEnvelope;
}

final readonly class OrderPlacedV1ToV2Upcaster implements EventUpcasterInterface
{
    public function supports(string eventType, int schemaVersion): bool
    {
        return \(eventType === 'order.placed' &&\)schemaVersion === 1;
    }

    public function upcast(EventEnvelope \$envelope): EventEnvelope
    {
        payload = envelope->payload;
        amountMinor = (int) (payload['total_cents'] ?? 0);
        currency = (string) (payload['currency'] ?? 'EUR');
        unset(\(payload['total_cents'],\)payload['currency']);

        \$payload['total'] = [
            'amount_minor' => \$amountMinor,
            'currency' => \$currency,
        ];

        return new EventEnvelope(
            eventId: \$envelope->eventId,
            eventType: \$envelope->eventType,
            schemaVersion: 2,
            tenantId: \$envelope->tenantId,
            payload: \$payload,
        );
    }
}

final readonly class EventUpcasterChain
{
    /** @param list<EventUpcasterInterface> \$upcasters */
    public function __construct(
        private array \$upcasters,
    ) {}

    public function upgrade(EventEnvelope \$envelope): EventEnvelope
    {
        do {
            \$changed = false;

            foreach (this->upcasters as upcaster) {
                if (\$upcaster->supports(envelope->eventType, envelope->schemaVersion)) {
                    envelope = upcaster->upcast(\(envelope);\)changed = true;
                }
            }
        } while (\$changed);

        return \$envelope;
    }
}
```

## 2. Tolerant Reader DTO (чете само нужните полета и търпи нови ключове)

```php
<?php

declare(strict_types=1);

final readonly class OrderPlacedV2
{
    public function __construct(
        public string \$orderId,
        public int \$amountMinor,
        public string \$currency,
        public int \$discountMinor,
    ) {}

    public static function fromEnvelope(EventEnvelope \$envelope): self
    {
        \$total = is_array(\(envelope->payload['total'] ?? null) ? \)envelope->payload['total'] : [];

        return new self(
            orderId: (string) (\$envelope->payload['order_id'] ?? ''),
            amountMinor: (int) (\$total['amount_minor'] ?? 0),
            currency: (string) (\$total['currency'] ?? 'EUR'),
            discountMinor: (int) (\$envelope->payload['discount_minor'] ?? 0),
        );
    }
}
```

---

[⬅️ 11-03-00. Еволюция на Event Схеми и Tolerant Reader: Концепции](11-03-00-Event-Schema-Evolution-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-04-00. Multi-Tenancy Изолация и PostgreSQL RLS: Концепции](11-04-00-Multi-Tenancy-Isolation-And-RLS-Concepts.md)

© 2026 Dev-Library / 11-03-01. Еволюция на Event Схеми и Tolerant Reader CheatSheet
