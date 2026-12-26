[⬅️ 10-04-00. API Versioning & Backward Compatibility: Концепции](10-04-00-API-Versioning-And-Backward-Compatibility-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-05-00. Disaster Recovery, PITR & Game-Day Testing: Концепции](10-05-00-Disaster-Recovery-PITR-And-Game-Day-Concepts.md)

---

# 10-04-01. API Versioning & Backward Compatibility CheatSheet

**Цел:** Готов PSR-15 middleware за добавяне на RFC-съвместими **`Deprecation`**, **`Sunset`** и **`Link`** заглавки (включително автоматично връщане на `410 Gone` след изтичане) и тънък response mapper за паралелна поддръжка на `v1` и `v2`.

## 1. PSR-15 Middleware за Sunset / Deprecation политика

```php
<?php

declare(strict_types=1);

use Psr\Http\Message\ResponseFactoryInterface;
use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;
use Psr\Http\Server\MiddlewareInterface;
use Psr\Http\Server\RequestHandlerInterface;

final readonly class ApiDeprecationMiddleware implements MiddlewareInterface
{
    public function __construct(
        private ResponseFactoryInterface \$responseFactory,
        private \DateTimeImmutable \$deprecatedAt,
        private \DateTimeImmutable \$sunsetAt,
        private string \$successorUrl,
    ) {}

    public function process(ServerRequestInterface request, RequestHandlerInterface handler): ResponseInterface
    {
        \$now = new \DateTimeImmutable('now', new \DateTimeZone('UTC'));
        sunsetHttpDate = this->sunsetAt
            ->setTimezone(new \DateTimeZone('GMT'))
            ->format('D, d M Y H:i:s \G\M\T');
        \(linkHeader = sprintf('<\%s>; rel="successor-version"', \)this->successorUrl);

        if (now >= this->sunsetAt) {
            gone = this->responseFactory->createResponse(410)
                ->withHeader('Content-Type', 'application/json')
                ->withHeader('Sunset', \$sunsetHttpDate)
                ->withHeader('Link', \$linkHeader);

            \$gone->getBody()->write(json_encode([
                'error' => 'api_version_retired',
                'successor' => \$this->successorUrl,
            ], JSON_THROW_ON_ERROR));

            return \$gone;
        }

        return handler->handle(request)
            ->withHeader('Deprecation', '@' . \$this->deprecatedAt->getTimestamp())
            ->withHeader('Sunset', \$sunsetHttpDate)
            ->withHeader('Link', \$linkHeader);
    }
}
```

## 2. Споделен домейн модел с отделни сериализатори за `v1` и `v2`

```php
<?php

declare(strict_types=1);

final readonly class OrderSummary
{
    public function __construct(
        public string \$id,
        public int \$totalCents,
        public string \$currency,
        public string \$status,
    ) {}
}

final class OrderResponseMapper
{
    /** @return array<string, mixed> */
    public static function toV1(OrderSummary \$order): array
    {
        return [
            'id' => \$order->id,
            'total_cents' => \$order->totalCents,
            'currency' => \$order->currency,
            'status' => \$order->status,
        ];
    }

    /** @return array<string, mixed> */
    public static function toV2(OrderSummary \$order): array
    {
        return [
            'id' => \$order->id,
            'total' => [
                'amount_minor' => \$order->totalCents,
                'currency' => \$order->currency,
            ],
            'status' => \$order->status,
        ];
    }
}
```

---

[⬅️ 10-04-00. API Versioning & Backward Compatibility: Концепции](10-04-00-API-Versioning-And-Backward-Compatibility-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-05-00. Disaster Recovery, PITR & Game-Day Testing: Концепции](10-05-00-Disaster-Recovery-PITR-And-Game-Day-Concepts.md)

© 2026 Dev-Library / 10-04-01. API Versioning & Backward Compatibility CheatSheet
