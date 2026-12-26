[⬅️ 11-05-00. Eventual Consistency, Проекции и Replay: Концепции](11-05-00-Eventual-Consistency-And-Projections-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-96. Distributed Systems, EDA & Multi-Tenancy Оптимизации](11-96-Performance-And-Optimizations.md)

---

# 11-05-01. Eventual Consistency, Проекции и Replay CheatSheet

**Цел:** Готова **PostgreSQL** схема с inbox дедупликация (`processed_events`) и монотонно обновяване на read проекция (`WHERE order_read_model.last_version < EXCLUDED.last_version`), плюс чист **PHP 8.3+** projector.

## 1. Схема на `processed_events` и `order_read_model`

```sql
CREATE TABLE processed_events (
    consumer_name VARCHAR(64) NOT NULL,
    event_id UUID NOT NULL,
    processed_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (consumer_name, event_id)
);

CREATE TABLE order_read_model (
    order_id UUID PRIMARY KEY,
    tenant_id UUID NOT NULL,
    status VARCHAR(24) NOT NULL,
    total_minor BIGINT NOT NULL,
    last_version INT NOT NULL,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_order_read_model_tenant ON order_read_model (tenant_id, updated_at DESC);
```

## 2. Идемпотентен Projector с защита от out-of-order събития

```php
<?php

declare(strict_types=1);

final readonly class OrderSummaryProjector
{
    private const string CONSUMER_NAME = 'order_summary_projection';

    public function __construct(
        private \PDO \$pdo,
    ) {}

    public function apply(
        string \$eventId,
        string \$orderId,
        string \$tenantId,
        string \$status,
        int \$totalMinor,
        int \$aggregateVersion,
    ): bool {
        \$this->pdo->beginTransaction();

        try {
            \$dedup = \(this->pdo->prepare( 'INSERT INTO processed_events (consumer_name, event_id) VALUES (:consumer, :event_id) ON CONFLICT (consumer_name, event_id) DO NOTHING' );\)dedup->execute([
                ':consumer' => self::CONSUMER_NAME,
                ':event_id' => \$eventId,
            ]);

            if (\(dedup->rowCount() === 0) {\)this->pdo->commit();
                return false;
            }

            \$upsert = \(this->pdo->prepare( 'INSERT INTO order_read_model (order_id, tenant_id, status, total_minor, last_version, updated_at) VALUES (:order_id, :tenant_id, :status, :total_minor, :version, NOW()) ON CONFLICT (order_id) DO UPDATE SET status = EXCLUDED.status, total_minor = EXCLUDED.total_minor, last_version = EXCLUDED.last_version, updated_at = NOW() WHERE order_read_model.last_version < EXCLUDED.last_version' );\)upsert->execute([
                ':order_id' => \$orderId,
                ':tenant_id' => \$tenantId,
                ':status' => \$status,
                ':total_minor' => \$totalMinor,
                ':version' => \$aggregateVersion,
            ]);

            \$this->pdo->commit();
            return true;
        } catch (\Throwable \$e) {
            if (\(this->pdo->inTransaction()) {\)this->pdo->rollBack();
            }

            throw \$e;
        }
    }
}
```

---

[⬅️ 11-05-00. Eventual Consistency, Проекции и Replay: Концепции](11-05-00-Eventual-Consistency-And-Projections-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-96. Distributed Systems, EDA & Multi-Tenancy Оптимизации](11-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / 11-05-01. Eventual Consistency, Проекции и Replay CheatSheet
