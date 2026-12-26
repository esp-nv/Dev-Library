[⬅️ 11-01-00. Idempotency-Key Протокол и Дедупликация на Заявки: Концепции](11-01-00-Idempotency-Key-Protocol-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-02-00. Saga и Process Manager с Компенсации: Концепции](11-02-00-Saga-And-Process-Manager-Concepts.md)

---

# 11-01-01. Idempotency-Key Протокол CheatSheet

**Цел:** Готова таблица `idempotency_keys` в **PostgreSQL** (с `UNIQUE (tenant_id, idempotency_key)` и TTL) и атомарно хранилище на **PHP 8.3+** за резервация, replay и освобождаване при транзиентна грешка.

## 1. Схема на `idempotency_keys` в PostgreSQL

```sql
CREATE TABLE idempotency_keys (
    tenant_id UUID NOT NULL,
    idempotency_key VARCHAR(128) NOT NULL,
    request_hash CHAR(64) NOT NULL,
    status VARCHAR(16) NOT NULL CHECK (status IN ('in_progress', 'completed')),
    response_status SMALLINT NULL,
    response_body TEXT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    PRIMARY KEY (tenant_id, idempotency_key)
);

CREATE INDEX idx_idempotency_keys_expires_at ON idempotency_keys (expires_at);
```

## 2. Атомарна резервация и завършване на `Idempotency-Key`

```php
<?php

declare(strict_types=1);

enum IdempotencyState: string
{
    case Acquired = 'acquired';
    case Replay = 'replay';
    case InProgress = 'in_progress';
    case PayloadMismatch = 'payload_mismatch';
}

final readonly class IdempotencyDecision
{
    public function __construct(
        public IdempotencyState \$state,
        public ?int \$statusCode = null,
        public ?string \$responseBody = null,
    ) {}
}

final readonly class PostgresIdempotencyStore
{
    public function __construct(
        private \PDO \$pdo,
        private int \$ttlSeconds = 86_400, // 24 часа
    ) {}

    public function begin(string \$tenantId, string key, string method, string path, string rawBody): IdempotencyDecision
    {
        requestHash = hash('sha256', strtoupper(method) . "\n" . \(path . "\n" . \)rawBody);

        insert = this->pdo->prepare(
            "INSERT INTO idempotency_keys (tenant_id, idempotency_key, request_hash, status, expires_at)
             VALUES (:tenant_id, :key, :hash, 'in_progress', :expires_at)
             ON CONFLICT (tenant_id, idempotency_key) DO NOTHING"
        );
        \$insert->execute([
            ':tenant_id' => \$tenantId,
            ':key' => \$key,
            ':hash' => \$requestHash,
            ':expires_at' => gmdate('c', time() + \$this->ttlSeconds),
        ]);

        if (\$insert->rowCount() === 1) {
            return new IdempotencyDecision(IdempotencyState::Acquired);
        }

        \$select = \(this->pdo->prepare( 'SELECT request_hash, status, response_status, response_body FROM idempotency_keys WHERE tenant_id = :tenant_id AND idempotency_key = :key' );\)select->execute([
            ':tenant_id' => \$tenantId,
            ':key' => \$key,
        ]);

        /** @var array<string, mixed>|false \$row */
        row = select->fetch(\PDO::FETCH_ASSOC);
        if (\$row === false) {
            return new IdempotencyDecision(IdempotencyState::InProgress);
        }

        if (!hash_equals((string) \(row['request_hash'],\)requestHash)) {
            return new IdempotencyDecision(IdempotencyState::PayloadMismatch);
        }

        if (\$row['status'] === 'completed') {
            return new IdempotencyDecision(
                state: IdempotencyState::Replay,
                statusCode: (int) \$row['response_status'],
                responseBody: (string) \$row['response_body'],
            );
        }

        return new IdempotencyDecision(IdempotencyState::InProgress);
    }

    public function complete(string tenantId, string key, int statusCode, string responseBody): void
    {
        update = this->pdo->prepare(
            "UPDATE idempotency_keys
             SET status = 'completed', response_status = :status_code, response_body = :body
             WHERE tenant_id = :tenant_id AND idempotency_key = :key"
        );
        \$update->execute([
            ':status_code' => \$statusCode,
            ':body' => \$responseBody,
            ':tenant_id' => \$tenantId,
            ':key' => \$key,
        ]);
    }

    public function release(string tenantId, string key): void
    {
        delete = this->pdo->prepare(
            "DELETE FROM idempotency_keys
             WHERE tenant_id = :tenant_id AND idempotency_key = :key AND status = 'in_progress'"
        );
        \$delete->execute([
            ':tenant_id' => \$tenantId,
            ':key' => \$key,
        ]);
    }
}
```

---

[⬅️ 11-01-00. Idempotency-Key Протокол и Дедупликация на Заявки: Концепции](11-01-00-Idempotency-Key-Protocol-Concepts.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-02-00. Saga и Process Manager с Компенсации: Концепции](11-02-00-Saga-And-Process-Manager-Concepts.md)

© 2026 Dev-Library / 11-01-01. Idempotency-Key Протокол CheatSheet
