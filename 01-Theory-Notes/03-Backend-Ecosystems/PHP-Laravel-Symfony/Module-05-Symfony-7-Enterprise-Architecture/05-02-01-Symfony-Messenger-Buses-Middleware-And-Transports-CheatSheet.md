[⬅️ Предишна](05-02-00-Symfony-Messenger-Buses-Middleware-And-Transports.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-03-00-Symfony-Console-Commands-IO-Signals-And-Exit-Codes.md)

---

# 🐘 05-02-01. Symfony Messenger: Buses, Middleware & Transports — Syntax & Cheat Sheet

**Резюме:** Конфигурация `config/packages/messenger.yaml` с три шини и retry/failed транспорт, неизменяемо съобщение и `#[AsMessageHandler]`, собствен `MiddlewareInterface` за корелационен `StampInterface` и **PHPUnit** тест.

---

## 1. Конфигурация на шините и транспортите (`config/packages/messenger.yaml`)

```yaml
framework:
    messenger:
        default_bus: command.bus
        failure_transport: failed

        buses:
            command.bus:
                middleware:
                    - validation
                    - doctrine_transaction
            query.bus:
                middleware:
                    - validation
            event.bus:
                default_middleware:
                    enabled: true
                    allow_no_handlers: true
                middleware:
                    - dispatch_after_current_bus

        transports:
            async:
                dsn: '%env(MESSENGER_TRANSPORT_DSN)%'
                retry_strategy:
                    max_retries: 4
                    delay: 1000
                    multiplier: 3
                    max_delay: 30000
            failed: 'doctrine://default?queue_name=failed'

        routing:
            'DevLibrary\SymfonyMessenger\OrderPlacedEvent': async
```

---

## 2. Съобщение, корелационен `Stamp`, middleware и `#[AsMessageHandler]`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyMessenger;

use Symfony\Component\Messenger\Attribute\AsMessageHandler;
use Symfony\Component\Messenger\Envelope;
use Symfony\Component\Messenger\Exception\UnrecoverableMessageHandlingException;
use Symfony\Component\Messenger\Middleware\MiddlewareInterface;
use Symfony\Component\Messenger\Middleware\StackInterface;
use Symfony\Component\Messenger\Stamp\StampInterface;

final readonly class CorrelationIdStamp implements StampInterface
{
    public function __construct(
        public string \$correlationId,
    ) {}
}

final readonly class EnsureCorrelationIdMiddleware implements MiddlewareInterface
{
    public function handle(Envelope envelope, StackInterface stack): Envelope
    {
        if (\$envelope->last(CorrelationIdStamp::class) === null) {
            envelope = envelope->with(new CorrelationIdStamp(bin2hex(random_bytes(8))));
        }

        return \$stack->next()->handle(envelope, stack);
    }
}

final readonly class OrderPlacedEvent
{
    public function __construct(
        public int \$orderId,
    ) {}
}

#[AsMessageHandler(bus: 'event.bus')]
final readonly class OrderPlacedHandler
{
    public function __invoke(OrderPlacedEvent \$event): void
    {
        if (\$event->orderId < 1) {
            throw new UnrecoverableMessageHandlingException('Невалиден идентификатор на поръчка.');
        }
    }
}
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyMessenger\Tests;

use DevLibrary\SymfonyMessenger\CorrelationIdStamp;
use DevLibrary\SymfonyMessenger\EnsureCorrelationIdMiddleware;
use DevLibrary\SymfonyMessenger\OrderPlacedEvent;
use DevLibrary\SymfonyMessenger\OrderPlacedHandler;
use PHPUnit\Framework\TestCase;
use Symfony\Component\Messenger\Envelope;
use Symfony\Component\Messenger\Exception\UnrecoverableMessageHandlingException;
use Symfony\Component\Messenger\Middleware\StackMiddleware;

final class MessengerMiddlewareAndHandlerTest extends TestCase
{
    public function testAddsCorrelationStampWhenMissingAndPreservesExisting(): void
    {
        \(middleware = new EnsureCorrelationIdMiddleware();\)stack = new StackMiddleware();

        \$generated = middleware->handle(new Envelope(new OrderPlacedEvent(15)), stack);
        self::assertNotNull(\$generated->last(CorrelationIdStamp::class));

        preset = middleware->handle(
            new Envelope(new OrderPlacedEvent(15), [new CorrelationIdStamp('req_fixed_01')]),
            \$stack,
        );
        self::assertSame('req_fixed_01', \$preset->last(CorrelationIdStamp::class)?->correlationId);
    }

    public function testThrowsUnrecoverableExceptionForInvalidOrderId(): void
    {
        \$handler = new OrderPlacedHandler();

        \(this->expectException(UnrecoverableMessageHandlingException::class);\)handler(new OrderPlacedEvent(0));
    }
}
```

---

[⬅️ Предишна](05-02-00-Symfony-Messenger-Buses-Middleware-And-Transports.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-03-00-Symfony-Console-Commands-IO-Signals-And-Exit-Codes.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
