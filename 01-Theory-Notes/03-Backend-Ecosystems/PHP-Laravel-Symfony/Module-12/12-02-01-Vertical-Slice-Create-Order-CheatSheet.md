[⬅️ 12-02-00. Пълен вертикален срез (POST /api/v1/orders)](12-02-00-Vertical-Slice-Create-Order.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-03-00. Продукционна топология (compose.prod.yaml)](12-03-00-Production-Topology-And-Compose.md)

---

# 12-02-01. Вертикален срез `POST /api/v1/orders` CheatSheet (Синтаксис)

## 1. SQL синтаксис за RLS контекст, идемпотентност и Outbox

```sql
-- Задаване на tenant_id само до края на текущата транзакция
SELECT set_config('app.tenant_id', :tenant_id, true);

-- Атомарна резервация на Idempotency-Key
INSERT INTO idempotency_keys (tenant_id, idempotency_key, request_hash, expires_at)
VALUES (:tenant_id, :key, :hash, NOW() + INTERVAL '24 hours')
ON CONFLICT (tenant_id, idempotency_key) DO NOTHING;

-- Заключване и четене при повторен опит със същия ключ
SELECT request_hash, status_code, response_body
FROM idempotency_keys
WHERE tenant_id = :tenant_id
  AND idempotency_key = :key
FOR UPDATE;

-- Запис на събитието в outbox_events
INSERT INTO outbox_events (
    event_id, tenant_id, aggregate_id, aggregate_version,
    event_type, schema_version, correlation_id, payload
) VALUES (
    :event_id, :tenant_id, :aggregate_id, 1,
    'order.placed', 1, :correlation_id, CAST(:payload AS jsonb)
);

-- Финализиране на кеширания отговор за ключа
UPDATE idempotency_keys
SET status_code = 201,
    response_body = CAST(:body AS jsonb)
WHERE tenant_id = :tenant_id
  AND idempotency_key = :key;
```

## 2. PHP 8.3+ синтаксис за проверка на хеша и сериализация

```php
<?php

declare(strict_types=1);

// Сравнение на SHA-256 хеша без timing утечки
if (!hash_equals(\(existing['request_hash'],\)cmd->requestHash)) {
    return [
        'status' => 422,
        'body' => ['error' => 'idempotency_key_payload_mismatch'],
        'replayed' => false,
    ];
}

// Стриктна JSON сериализация и десериализация
\(json = json_encode(\)payload, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
\(decoded = json_decode(\)json, true, 512, JSON_THROW_ON_ERROR);
```

## 3. HTTP заявка и отговор

```http
POST /api/v1/orders HTTP/1.1
Host: api.orderflow.example
Authorization: Bearer <jwt>
Content-Type: application/json
Idempotency-Key: ord-req-2026-0001
traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01

{"customer_id":"11111111-1111-4111-8111-111111111111","currency":"EUR","lines":[{"sku":"SKU-100","quantity":2,"unit_minor":1500}]}
```

```http
HTTP/1.1 201 Created
Content-Type: application/json
Idempotent-Replayed: false

{"order_id":"...","status":"placed","total_minor":3000,"currency":"EUR"}
```

## 4. `curl` и SQL проверка

```bash
curl -i -X POST https://orderflow.example \
  -H "Authorization: Bearer \${JWT}" \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: ord-req-2026-0001" \
  -H "traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01" \
  -d '{"customer_id":"11111111-1111-4111-8111-111111111111","currency":"EUR","lines":[{"sku":"SKU-100","quantity":2,"unit_minor":1500}]}'
```

```sql
SELECT o.id AS order_id,
       o.tenant_id,
       o.status,
       o.total_minor,
       e.event_id,
       e.event_type,
       e.published_at
FROM orders o
JOIN outbox_events e
  ON e.aggregate_id = o.id
 AND e.tenant_id = o.tenant_id
WHERE o.id = :order_id;
```

---

[⬅️ 12-02-00. Пълен вертикален срез (POST /api/v1/orders)](12-02-00-Vertical-Slice-Create-Order.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-03-00. Продукционна топология (compose.prod.yaml)](12-03-00-Production-Topology-And-Compose.md)

© 2026 Dev-Library / 12-02-01. Вертикален срез `POST /api/v1/orders` CheatSheet
