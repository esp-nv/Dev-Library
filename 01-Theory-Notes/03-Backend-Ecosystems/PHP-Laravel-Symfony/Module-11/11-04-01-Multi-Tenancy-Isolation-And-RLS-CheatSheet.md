[⬅️ 11-04-00. Multi-Tenancy Изолация и PostgreSQL RLS: Концепции](11-04-00-Multi-Tenancy-Isolation-And-RLS-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-05-00. Eventual Consistency, Проекции и Replay: Концепции](11-05-00-Eventual-Consistency-And-Projections-Concepts.md)

---

# 11-04-01. Multi-Tenancy Изолация и PostgreSQL RLS CheatSheet

**Цел:** Готова **PostgreSQL** RLS политика за таблицата `orders` (fail-closed при липсващ `app.tenant_id`) и **PHP 8.3+** транзакционен runner, който безопасно задава `set_config('app.tenant_id', ..., true)`.

## 1. PostgreSQL таблица и fail-closed RLS политика

```sql
CREATE TABLE orders (
    id UUID PRIMARY KEY,
    tenant_id UUID NOT NULL,
    total_minor BIGINT NOT NULL CHECK (total_minor >= 0),
    currency CHAR(3) NOT NULL,
    status VARCHAR(24) NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_orders_tenant_created ON orders (tenant_id, created_at DESC, id DESC);

ALTER TABLE orders ENABLE ROW LEVEL SECURITY;
ALTER TABLE orders FORCE ROW LEVEL SECURITY;

CREATE POLICY orders_tenant_isolation ON orders
    USING (tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::uuid)
    WITH CHECK (tenant_id = NULLIF(current_setting('app.tenant_id', true), '')::uuid);
```

## 2. PHP 8.3 транзакционен обвиващ клас `TenantTransactionRunner`

```php
<?php

declare(strict_types=1);

final readonly class TenantTransactionRunner
{
    private const string UUID_PATTERN = '/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\$/i';

    public function __construct(
        private \PDO \$pdo,
    ) {}

    /**
     * @template T
     * @param callable(\PDO): T \$callback
     * @return T
     */
    public function run(string tenantId, callable callback): mixed
    {
        if (preg_match(self::UUID_PATTERN, \$tenantId) !== 1) {
            throw new \InvalidArgumentException('Невалиден UUID формат за tenant_id.');
        }

        \$this->pdo->beginTransaction();

        try {
            // Третият аргумент true е еквивалент на SET LOCAL (валидно само за текущата транзакция)
            stmt = this->pdo->prepare("SELECT set_config('app.tenant_id', :tenant_id, true)");
            \(stmt->execute([':tenant_id' =>\)tenantId]);

            result = callback(\(this->pdo);\)this->pdo->commit();

            return \$result;
        } catch (\Throwable \$e) {
            if (\(this->pdo->inTransaction()) {\)this->pdo->rollBack();
            }

            throw \$e;
        }
    }
}
```

---

[⬅️ 11-04-00. Multi-Tenancy Изолация и PostgreSQL RLS: Концепции](11-04-00-Multi-Tenancy-Isolation-And-RLS-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-05-00. Eventual Consistency, Проекции и Replay: Концепции](11-05-00-Eventual-Consistency-And-Projections-Concepts.md)

© 2026 Dev-Library / 11-04-01. Multi-Tenancy Изолация и PostgreSQL RLS CheatSheet
