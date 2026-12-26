[⬅️ 12-01-01. Модулен монолит, DI и архитектурни тестове CheatSheet](12-01-01-Modular-Monolith-DI-And-Arch-Tests-CheatSheet.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-02-01. Вертикален срез POST /api/v1/orders CheatSheet](12-02-01-Vertical-Slice-Create-Order-CheatSheet.md)

---

# 12-02-00. Пълен вертикален срез (`POST /api/v1/orders`): идемпотентност, транзакция, Outbox и trace

**Цел:** Цялостна продукционна реализация на една критична write операция от HTTP входа до PostgreSQL: валидиране на `Idempotency-Key` и каноничния хеш, задаване на `app.tenant_id` само за транзакцията, запис на `orders` и `order_lines`, атомарен запис в `outbox_events` и пренос на OpenTelemetry `traceparent`.

## 🧭 Съдържание на темата
* [1. Последователност на изпълнението (блок-схема)](#1-последователност-на-изпълнението-блок-схема)
* [2. `TenantTransactionRunner` с локален RLS контекст](#2-tenanttransactionrunner-с-локален-rls-контекст)
* [3. Команда `PlaceOrderCommand` и `PlaceOrderHandler`](#3-команда-placeordercommand-и-placeorderhandler)
* [4. Тънък HTTP контролер `PlaceOrderController`](#4-тънък-http-контролер-placeordercontroller)

---

## 1. ПОСЛЕДОВАТЕЛНОСТ НА ИЗПЪЛНЕНИЕТО (БЛОК-СХЕМА)

```text
POST /api/v1/orders
  Headers: Authorization: Bearer <jwt>, Idempotency-Key: <key>, traceparent: 00-<trace>-<span>-01
        │
        ▼
[PlaceOrderController]
  1. Вади tenant_id от верифицирания JWT (никога от JSON тялото)
  2. Изчислява SHA-256 върху каноничното JSON тяло
  3. Сглобява PlaceOrderCommand и вика PlaceOrderHandler
        │
        ▼
[TenantTransactionRunner::run($tenantId, ...)]
  BEGIN
    SELECT set_config('app.tenant_id', $tenantId, true)
    ├──► INSERT INTO idempotency_keys ... ON CONFLICT DO NOTHING
    │      ├── rowCount = 0 ──► SELECT ... FOR UPDATE ──► hash mismatch (422) или кеширан отговор
    │      └── rowCount = 1 ──► продължава
    ├──► INSERT INTO orders (...)
    ├──► INSERT INTO order_lines (...)  (за всеки ред)
    ├──► INSERT INTO outbox_events (..., payload с traceparent)
    └──► UPDATE idempotency_keys SET status_code = 201, response_body = ...
  COMMIT
```

---

## 2. `TENANTTRANSACTIONRUNNER` С ЛОКАЛЕН RLS КОНТЕКСТ

```php
<?php

declare(strict_types=1);

namespace OrderFlow\SharedKernel\Persistence;

final readonly class TenantTransactionRunner
{
    public function __construct(
        private \PDO $pdo,
    ) {}

    /**
     * @template T
     * @param callable(\PDO): T $operation
     * @return T
     */
    public function run(string $tenantId, callable $operation): mixed
    {
        $this->pdo->beginTransaction();

        try {
            $stmt = $this->pdo->prepare("SELECT set_config('app.tenant_id', :tenant_id, true)");
            $stmt->execute([':tenant_id' => $tenantId]);

            $result = $operation($this->pdo);
            $this->pdo->commit();

            return $result;
        } catch (\Throwable $exception) {
            if ($this->pdo->inTransaction()) {
                $this->pdo->rollBack();
            }

            throw $exception;
        }
    }
}
```

---

## 3. КОМАНДА `PLACEORDERCOMMAND` И `PLACEORDERHANDLER`

```php
<?php

declare(strict_types=1);

namespace OrderFlow\Ordering\Application;

final readonly class PlaceOrderCommand
{
    /**
     * @param non-empty-list<array{sku: string, quantity: positive-int, unit_minor: positive-int}> \$lines
     */
    public function __construct(
        public string \$tenantId,
        public string \$customerId,
        public string \$idempotencyKey,
        public string \$requestHash,
        public string \$currency,
        public array \$lines,
        public string \$correlationId,
        public ?string \$traceparent,
    ) {}
}
```

```php
<?php

declare(strict_types=1);

namespace OrderFlow\Ordering\Application;

use OrderFlow\SharedKernel\Persistence\TenantTransactionRunner;
use Psr\Clock\ClockInterface;

final readonly class PlaceOrderHandler
{
    public function __construct(
        private TenantTransactionRunner \$txRunner,
        private ClockInterface \$clock,
    ) {}

    /**
     * @return array{status: int, body: array<string, mixed>, replayed: bool}
     */
    public function handle(PlaceOrderCommand \$cmd): array
    {
        return this->txRunner->run(cmd->tenantId, function (\PDO pdo) use (cmd): array {
            claim = pdo->prepare(
                "INSERT INTO idempotency_keys (tenant_id, idempotency_key, request_hash, expires_at)
                 VALUES (:tenant_id, :key, :hash, NOW() + INTERVAL '24 hours')
                 ON CONFLICT (tenant_id, idempotency_key) DO NOTHING"
            );
            \$claim->execute([
                ':tenant_id' => \$cmd->tenantId,
                ':key' => \$cmd->idempotencyKey,
                ':hash' => \$cmd->requestHash,
            ]);

            if (\(claim->rowCount() === 0) {\)existingStmt = \(pdo->prepare( 'SELECT request_hash, status_code, response_body FROM idempotency_keys WHERE tenant_id = :tenant_id AND idempotency_key = :key FOR UPDATE' );\)existingStmt->execute([
                    ':tenant_id' => \$cmd->tenantId,
                    ':key' => \$cmd->idempotencyKey,
                ]);

                /** @var array{request_hash: string, status_code: ?int, response_body: ?string} \$existing */
                existing = existingStmt->fetch(\PDO::FETCH_ASSOC);

                if (!hash_equals(\(existing['request_hash'],\)cmd->requestHash)) {
                    return [
                        'status' => 422,
                        'body' => ['error' => 'idempotency_key_payload_mismatch'],
                        'replayed' => false,
                    ];
                }

                return [
                    'status' => (int) (\(existing['status_code'] ?? 202), 'body' => json_decode((string)\)existing['response_body'], true, 512, JSON_THROW_ON_ERROR),
                    'replayed' => true,
                ];
            }

            \$totalMinor = 0;
            foreach (\$cmd->lines as \(line) {\)totalMinor += \(line['quantity'] *\)line['unit_minor'];
            }

            \(orderId = self::uuidV4();\)eventId = self::uuidV4();
            currency = strtoupper(cmd->currency);
            occurredAt = this->clock->now()->format(\DATE_ATOM);

            \$pdo->prepare(
                "INSERT INTO orders (id, tenant_id, customer_id, status, total_minor, currency, version)
                 VALUES (:id, :tenant_id, :customer_id, 'placed', :total_minor, :currency, 1)"
            )->execute([
                ':id' => \$orderId,
                ':tenant_id' => \$cmd->tenantId,
                ':customer_id' => \$cmd->customerId,
                ':total_minor' => \$totalMinor,
                ':currency' => \$currency,
            ]);

            insertLine = pdo->prepare(
                'INSERT INTO order_lines (id, tenant_id, order_id, sku, quantity, unit_minor)
                 VALUES (:id, :tenant_id, :order_id, :sku, :quantity, :unit_minor)'
            );

            foreach (\$cmd->lines as \(line) {\)insertLine->execute([
                    ':id' => self::uuidV4(),
                    ':tenant_id' => \$cmd->tenantId,
                    ':order_id' => \$orderId,
                    ':sku' => \$line['sku'],
                    ':quantity' => \$line['quantity'],
                    ':unit_minor' => \$line['unit_minor'],
                ]);
            }

            \$payload = json_encode([
                'order_id' => \$orderId,
                'customer_id' => \$cmd->customerId,
                'total_minor' => \$totalMinor,
                'currency' => \$currency,
                'line_count' => count(\$cmd->lines),
                'traceparent' => \$cmd->traceparent,
                'occurred_at' => \$occurredAt,
            ], JSON_THROW_ON_ERROR);

            \$pdo->prepare(
                "INSERT INTO outbox_events (
                    event_id, tenant_id, aggregate_id, aggregate_version,
                    event_type, schema_version, correlation_id, payload
                 ) VALUES (
                    :event_id, :tenant_id, :aggregate_id, 1,
                    'order.placed', 1, :correlation_id, CAST(:payload AS jsonb)
                 )"
            )->execute([
                ':event_id' => \$eventId,
                ':tenant_id' => \$cmd->tenantId,
                ':aggregate_id' => \$orderId,
                ':correlation_id' => \$cmd->correlationId,
                ':payload' => \$payload,
            ]);

            \$responseBody = [
                'order_id' => \$orderId,
                'status' => 'placed',
                'total_minor' => \$totalMinor,
                'currency' => \$currency,
            ];

            \$pdo->prepare(
                'UPDATE idempotency_keys
                 SET status_code = 201, response_body = CAST(:body AS jsonb)
                 WHERE tenant_id = :tenant_id AND idempotency_key = :key'
            )->execute([
                ':body' => json_encode(\$responseBody, JSON_THROW_ON_ERROR),
                ':tenant_id' => \$cmd->tenantId,
                ':key' => \$cmd->idempotencyKey,
            ]);

            return [
                'status' => 201,
                'body' => \$responseBody,
                'replayed' => false,
            ];
        });
    }

    private static function uuidV4(): string
    {
        \$bytes = random_bytes(16);
        \(bytes[6] = chr((ord(\)bytes[6]) & 0x0f) | 0x40);
        \(bytes[8] = chr((ord(\)bytes[8]) & 0x3f) | 0x80);

        return vsprintf('%s%s-%s-%s-%s-%s%s%s', str_split(bin2hex(\$bytes), 4));
    }
}
```

---

## 4. ТЪНЪК HTTP КОНТРОЛЕР `PLACEORDERCONTROLLER`

```php
<?php

declare(strict_types=1);

namespace OrderFlow\Ordering\Infrastructure\Http;

use OrderFlow\Ordering\Application\PlaceOrderCommand;
use OrderFlow\Ordering\Application\PlaceOrderHandler;
use Psr\Http\Message\ResponseFactoryInterface;
use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;

final readonly class PlaceOrderController
{
    public function __construct(
        private PlaceOrderHandler \$handler,
        private ResponseFactoryInterface \$responses,
    ) {}

    public function __invoke(ServerRequestInterface \$request): ResponseInterface
    {
        idempotencyKey = trim(request->getHeaderLine('Idempotency-Key'));
        if (\(idempotencyKey === '' \vert{}\vert{} strlen(\)idempotencyKey) > 128) {
            return \$this->json(400, ['error' => 'missing_or_invalid_idempotency_key'], false);
        }

        tenantId = (string) request->getAttribute('auth.tenant_id');
        correlationId = (string) request->getAttribute('request.correlation_id');
        traceparent = request->getHeaderLine('traceparent') ?: null;

        /** @var array{customer_id: string, currency: string, lines: non-empty-list<array{sku: string, quantity: positive-int, unit_minor: positive-int}>} \$data */
        data = request->getAttribute('validated.body');
        requestHash = (string) request->getAttribute('request.canonical_hash');

        result = this->handler->handle(new PlaceOrderCommand(
            tenantId: \$tenantId,
            customerId: \$data['customer_id'],
            idempotencyKey: \$idempotencyKey,
            requestHash: \$requestHash,
            currency: \$data['currency'],
            lines: \$data['lines'],
            correlationId: \$correlationId,
            traceparent: \$traceparent,
        ));

        return this->json(result['status'], \(result['body'],\)result['replayed']);
    }

    /**
     * @param array<string, mixed> \$body
     */
    private function json(int \$status, array body, bool replayed): ResponseInterface
    {
        \$response = this->responses->createResponse(status)
            ->withHeader('Content-Type', 'application/json')
            ->withHeader('Idempotent-Replayed', \$replayed ? 'true' : 'false');

        \(response->getBody()->write(json_encode(\)body, JSON_THROW_ON_ERROR));

        return \$response;
    }
}
```

---

[⬅️ 12-01-01. Модулен монолит, DI и архитектурни тестове CheatSheet](12-01-01-Modular-Monolith-DI-And-Arch-Tests-CheatSheet.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-02-01. Вертикален срез POST /api/v1/orders CheatSheet](12-02-01-Vertical-Slice-Create-Order-CheatSheet.md)

© 2026 Dev-Library / 12-02-00. Пълен вертикален срез (`POST /api/v1/orders`): идемпотентност, транзакция, Outbox и trace
