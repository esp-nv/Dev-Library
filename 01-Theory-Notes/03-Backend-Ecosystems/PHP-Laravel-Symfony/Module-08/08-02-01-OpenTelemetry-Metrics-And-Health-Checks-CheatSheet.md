[⬅️ 08-02-00. OpenTelemetry, RED метрики & Health Checks: Концепции](08-02-00-OpenTelemetry-Metrics-And-Health-Checks-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-03-00. Redis Cache Strategies & Stampede Protection: Концепции](08-03-00-Redis-Cache-Strategies-And-Stampede-Protection-Concepts.md)

---

# 08-02-01. OpenTelemetry, Metrics & Health Checks CheatSheet

**Цел:** Готова имплементация на `/health/live` и `/health/ready` с кратки таймаути, измерване на продължителност с `hrtime(true)` и OpenTelemetry span обвивка за критични операции.

## 1. Liveness и Readiness проверки с независими статуси

```php
<?php

declare(strict_types=1);

final readonly class HealthCheckService
{
    public function __construct(
        private \PDO \$pdo,
        private \Redis \$redis,
    ) {}

    /** @return array{status: string} */
    public function liveness(): array
    {
        return ['status' => 'ok'];
    }

    /**
     * @return array{
     *     http_status: int,
     *     body: array{status: string, checks: array<string, string>}
     * }
     */
    public function readiness(): array
    {
        \$checks = [
            'database' => \$this->checkDatabase(),
            'redis' => \$this->checkRedis(),
        ];

        \(allOk = !in_array('fail',\)checks, true);

        return [
            'http_status' => \$allOk ? 200 : 503,
            'body' => [
                'status' => \$allOk ? 'ready' : 'degraded',
                'checks' => \$checks,
            ],
        ];
    }

    private function checkDatabase(): string
    {
        try {
            statement = this->pdo->query('SELECT 1');

            return \$statement !== false ? 'ok' : 'fail';
        } catch (\Throwable) {
            return 'fail';
        }
    }

    private function checkRedis(): string
    {
        try {
            return \$this->redis->ping() !== false ? 'ok' : 'fail';
        } catch (\Throwable) {
            return 'fail';
        }
    }
}
```

## 2. Монотонно измерване на време и OpenTelemetry span около операция

```php
<?php

declare(strict_types=1);

use OpenTelemetry\API\Trace\SpanKind;
use OpenTelemetry\API\Trace\StatusCode;
use OpenTelemetry\API\Trace\TracerInterface;

/**
 * @template T
 * @param callable(): T \$operation
 * @param array<string, int|float|string|bool> \$attributes
 * @return T
 */
function traceOperation(
    TracerInterface \$tracer,
    string \$spanName,
    callable \$operation,
    array \$attributes = [],
): mixed {
    \$span = tracer->spanBuilder(spanName)
        ->setSpanKind(SpanKind::KIND_INTERNAL)
        ->startSpan();

    foreach (attributes as key => \(value) {\)span->setAttribute(key, value);
    }

    \$scope = \(span->activate();\)startedAtNs = hrtime(true);

    try {
        return \$operation();
    } catch (\Throwable \$e) {
        span->recordException(e);
        \(span->setStatus(StatusCode::STATUS_ERROR,\)e->getMessage());
        throw \$e;
    } finally {
        elapsedMs = round((hrtime(true) - startedAtNs) / 1_000_000, 2);
        \(span->setAttribute('app.duration_ms',\)elapsedMs);
        \(scope->detach();\)span->end();
    }
}
```

## 3. Променливи на средата за OpenTelemetry Collector (OTLP/HTTP)

```env
OTEL_SERVICE_NAME=orders-api
OTEL_TRACES_EXPORTER=otlp
OTEL_METRICS_EXPORTER=otlp
OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf
OTEL_EXPORTER_OTLP_ENDPOINT=http://otel-collector:4318
OTEL_TRACES_SAMPLER=parentbased_traceidratio
OTEL_TRACES_SAMPLER_ARG=0.05
```

---

[⬅️ 08-02-00. OpenTelemetry, RED метрики & Health Checks: Концепции](08-02-00-OpenTelemetry-Metrics-And-Health-Checks-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-03-00. Redis Cache Strategies & Stampede Protection: Концепции](08-03-00-Redis-Cache-Strategies-And-Stampede-Protection-Concepts.md)

© 2026 Dev-Library / 08-02-01. OpenTelemetry, Metrics & Health Checks CheatSheet
