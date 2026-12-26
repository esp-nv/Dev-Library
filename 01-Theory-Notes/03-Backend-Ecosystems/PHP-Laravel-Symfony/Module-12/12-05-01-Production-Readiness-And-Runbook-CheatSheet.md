[⬅️ 12-05-00. Production Readiness, SLI/SLO и оперативни runbook-и: измерване на надеждността и реакция при инцидент](12-05-00-Production-Readiness-SLO-And-Runbook.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-96. Цялостен бюджет на латентността по слоеве](12-96-Performance-And-Optimizations.md)

---

# 12-05-01. Production Readiness и Runbook CheatSheet (Синтаксис)

## 1. Prometheus alerting правила (`deploy/prometheus/orderflow-alerts.yml`)

```yaml
groups:
  - name: orderflow-slo
    interval: 30s
    rules:
      - alert: OrderFlowHigh5xxRate
        expr: |
          (
            sum(rate(http_requests_total{service="orderflow",route="/api/v1/orders",status=~"5.."}[5m]))
            /
            clamp_min(sum(rate(http_requests_total{service="orderflow",route="/api/v1/orders"}[5m])), 1)
          ) > 0.01
        for: 5m
        labels:
          severity: page
          service: orderflow
        annotations:
          summary: "5xx rate над 1% за POST /api/v1/orders"
          runbook: "12-05-00-Production-Readiness-SLO-And-Runbook.md"

      - alert: OrderFlowHighWriteLatencyP99
        expr: |
          histogram_quantile(
            0.99,
            sum by (le) (rate(http_request_duration_seconds_bucket{service="orderflow",route="/api/v1/orders"}[5m]))
          ) > 0.500
        for: 5m
        labels:
          severity: page
          service: orderflow
        annotations:
          summary: "p99 латентност над 500 ms за POST /api/v1/orders"
          runbook: "12-05-00-Production-Readiness-SLO-And-Runbook.md"

      - alert: OrderFlowOutboxLagHigh
        expr: orderflow_outbox_oldest_unpublished_age_seconds > 30
        for: 3m
        labels:
          severity: page
          service: orderflow
        annotations:
          summary: "Най-старото непубликувано събитие в outbox_events е над 30 s"
          runbook: "12-05-00-Production-Readiness-SLO-And-Runbook.md"
```

## 2. Диагностични SQL заявки при инцидент

```sql
-- 1. Обем и възраст на непубликуваните събития в outbox_events
SELECT COUNT(*) AS pending_count,
       MIN(occurred_at) AS oldest_event_at,
       NOW() - MIN(occurred_at) AS max_lag
FROM outbox_events
WHERE published_at IS NULL;

-- 2. Активни и блокирани сесии над 1 секунда
SELECT pid,
       usename,
       state,
       wait_event_type,
       wait_event,
       NOW() - query_start AS query_duration,
       NOW() - xact_start AS xact_duration,
       LEFT(query, 120) AS query
FROM pg_stat_activity
WHERE state <> 'idle'
  AND NOW() - query_start > INTERVAL '1 second'
ORDER BY query_duration DESC
LIMIT 15;

-- 3. Кой кого блокира по ключалки
SELECT blocked.pid AS blocked_pid,
       blocker.pid AS blocker_pid,
       LEFT(blocked.query, 80) AS blocked_query,
       LEFT(blocker.query, 80) AS blocker_query
FROM pg_stat_activity blocked
JOIN LATERAL unnest(pg_blocking_pids(blocked.pid)) AS blocker_id ON true
JOIN pg_stat_activity blocker ON blocker.pid = blocker_id;
```

## 3. Шаблон на структуриран JSON лог запис

```json
{
  "timestamp": "2026-12-26T12:45:00.124Z",
  "level": "info",
  "service": "orderflow-app",
  "event": "order.placed",
  "tenant_id": "22222222-2222-4222-8222-222222222222",
  "order_id": "33333333-3333-4333-8333-333333333333",
  "correlation_id": "44444444-4444-4444-8444-444444444444",
  "trace_id": "4bf92f3577b34da6a3ce929d0e0e4736",
  "idempotent_replayed": false,
  "duration_ms": 18.4
}
```

## 4. CLI команди за стабилизация, мащабиране и проверка на архив

```bash
# Преглед на последните логове на приложението и relay worker-а
docker compose -f compose.prod.yaml logs --tail=100 app outbox-relay

# Бърз rollback към предишен неизменяем образ (при съвместима схема)
APP_TAG=2026.12.26-1 docker compose -f compose.prod.yaml up -d --no-deps app outbox-relay

# Временно увеличение на outbox-relay инстанциите след срив на брокера
APP_TAG=2026.12.26-1 docker compose -f compose.prod.yaml up -d --no-deps --scale outbox-relay=3 outbox-relay

# Проверка на целостта на PostgreSQL архив (custom format)
pg_restore --list /var/backups/orderflow/latest.dump > /dev/null
```

---

[⬅️ 12-05-00. Production Readiness, SLI/SLO и оперативни runbook-и: измерване на надеждността и реакция при инцидент](12-05-00-Production-Readiness-SLO-And-Runbook.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-96. Цялостен бюджет на латентността по слоеве](12-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / 12-05-01. Production Readiness и Runbook CheatSheet
