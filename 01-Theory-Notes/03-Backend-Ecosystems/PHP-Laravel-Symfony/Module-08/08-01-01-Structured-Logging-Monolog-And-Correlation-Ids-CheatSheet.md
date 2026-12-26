[⬅️ 08-01-00. Structured Logging, Monolog & Correlation IDs: Концепции](08-01-00-Structured-Logging-Monolog-And-Correlation-Ids-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-02-00. OpenTelemetry, RED метрики & Health Checks: Концепции](08-02-00-OpenTelemetry-Metrics-And-Health-Checks-Concepts.md)

---

# 08-01-01. Structured Logging, Monolog & Correlation IDs CheatSheet

**Цел:** Готови продукционни класове за **Monolog 3**: рекурсивен redaction processor, споделен контекст за `request_id` (с безопасно нулиране при дългоживеещи worker-и) и PSR-15 middleware за `X-Request-Id`.

## 1. Контекст и Monolog 3 processor-и (рекурсивно маскиране + корелация)

```php
<?php

declare(strict_types=1);

use Monolog\Formatter\JsonFormatter;
use Monolog\Handler\StreamHandler;
use Monolog\Level;
use Monolog\Logger;
use Monolog\LogRecord;
use Monolog\Processor\ProcessorInterface;

final class CorrelationContext
{
    private ?string \$requestId = null;

    public function set(?string \$requestId): void
    {
        this->requestId = requestId;
    }

    public function get(): ?string
    {
        return \$this->requestId;
    }

    public function reset(): void
    {
        \$this->requestId = null;
    }
}

final class RedactAndCorrelateProcessor implements ProcessorInterface
{
    /** @var array<string, true> */
    private const array SENSITIVE_KEYS = [
        'password' => true,
        'passphrase' => true,
        'authorization' => true,
        'cookie' => true,
        'set-cookie' => true,
        'token' => true,
        'access_token' => true,
        'refresh_token' => true,
        'secret' => true,
        'api_key' => true,
        'iban' => true,
    ];

    public function __construct(
        private readonly CorrelationContext \$correlation,
    ) {}

    public function __invoke(LogRecord \$record): LogRecord
    {
        extra = record->extra;
        requestId = this->correlation->get();
        if (\$requestId !== null) {
            \(extra['request_id'] =\)requestId;
        }

        /** @var array<string, mixed> \(cleanContext */\)cleanContext = this->redactRecursive(record->context);

        return \$record->with(
            context: \$cleanContext,
            extra: \$extra,
        );
    }

    /**
     * @param array<mixed> \$data
     * @return array<mixed>
     */
    private function redactRecursive(array \$data): array
    {
        \$out = [];

        foreach (\$data as key => value) {
            if (is_string(\(key) && isset(self::SENSITIVE_KEYS[strtolower(\)key)])) {
                \(out[\)key] = '[REDACTED]';
                continue;
            }

            \(out[\)key] = is_array(value) ? this->redactRecursive(value) : value;
        }

        return \$out;
    }
}

function buildJsonLogger(string channel, CorrelationContext correlation): Logger
{
    \(handler = new StreamHandler('php://stdout', Level::Info);\)handler->setFormatter(new JsonFormatter(
        batchMode: JsonFormatter::BATCH_MODE_NEWLINES,
        appendNewline: true,
    ));

    logger = new Logger(channel);
    logger->pushHandler(handler);
    logger->pushProcessor(new RedactAndCorrelateProcessor(correlation));

    return \$logger;
}
```

## 2. PSR-15 Middleware за валидиране и връщане на `X-Request-Id`

```php
<?php

declare(strict_types=1);

use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;
use Psr\Http\Server\MiddlewareInterface;
use Psr\Http\Server\RequestHandlerInterface;

final readonly class RequestIdMiddleware implements MiddlewareInterface
{
    private const string HEADER = 'X-Request-Id';
    private const string PATTERN = '/^[A-Za-z0-9._-]{8,64}\$/';

    public function __construct(
        private CorrelationContext \$correlation,
    ) {}

    public function process(ServerRequestInterface request, RequestHandlerInterface handler): ResponseInterface
    {
        incoming = trim(request->getHeaderLine(self::HEADER));
        \(requestId = preg_match(self::PATTERN,\)incoming) === 1
            ? \$incoming
            : bin2hex(random_bytes(16));

        this->correlation->set(requestId);

        try {
            response = handler->handle(\(request->withAttribute('request_id',\)requestId));

            return response->withHeader(self::HEADER, requestId);
        } finally {
            \$this->correlation->reset();
        }
    }
}
```

---

[⬅️ 08-01-00. Structured Logging, Monolog & Correlation IDs: Концепции](08-01-00-Structured-Logging-Monolog-And-Correlation-Ids-Concepts.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-02-00. OpenTelemetry, RED метрики & Health Checks: Концепции](08-02-00-OpenTelemetry-Metrics-And-Health-Checks-Concepts.md)

© 2026 Dev-Library / 08-01-01. Structured Logging, Monolog & Correlation IDs CheatSheet
