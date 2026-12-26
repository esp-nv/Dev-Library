[⬅️ Предишна](04-01-00-PSR-7-Requests-Responses-And-Middleware.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-00-JSON-Parsing-And-Strict-Input-Validation.md)

---

# 🐘 04-01-01. PSR-7 Requests, Responses & PSR-15 Middleware — Syntax & Cheat Sheet

**Резюме:** Продукционни **PSR-15** компоненти в **PHP 8.3+** без обвързване с конкретен framework: `RequestIdMiddleware`, `JsonErrorHandlerMiddleware` (с **PSR-17** фабрики и `JSON_THROW_ON_ERROR`), лек `MiddlewareDispatcher` и **PHPUnit** тестове с `nyholm/psr7`.

---

## 1. `RequestIdMiddleware`, `JsonErrorHandlerMiddleware` и `MiddlewareDispatcher`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp;

use Psr\Http\Message\ResponseFactoryInterface;
use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;
use Psr\Http\Message\StreamFactoryInterface;
use Psr\Http\Server\MiddlewareInterface;
use Psr\Http\Server\RequestHandlerInterface;
use Throwable;

final readonly class RequestIdMiddleware implements MiddlewareInterface
{
    public const string HEADER_NAME = 'X-Request-Id';
    public const string ATTRIBUTE_NAME = 'request_id';

    public function process(
        ServerRequestInterface \$request,
        RequestHandlerInterface \$handler,
    ): ResponseInterface {
        \$incoming = trim(\(request->getHeaderLine(self::HEADER_NAME));\)requestId = preg_match('/^[A-Za-z0-9._-]{8,64}/', incoming) === 1
            ? \$incoming
            : bin2hex(random_bytes(16));

        request = request->withAttribute(self::ATTRIBUTE_NAME, \(requestId);\)response = handler->handle(request);

        return \(response->withHeader(self::HEADER_NAME,\)requestId);
    }
}

final readonly class JsonErrorHandlerMiddleware implements MiddlewareInterface
{
    public function __construct(
        private ResponseFactoryInterface \$responseFactory,
        private StreamFactoryInterface \$streamFactory,
    ) {}

    public function process(
        ServerRequestInterface \$request,
        RequestHandlerInterface \$handler,
    ): ResponseInterface {
        try {
            return handler->handle(request);
        } catch (Throwable) {
            \$requestId = \(request->getAttribute(RequestIdMiddleware::ATTRIBUTE_NAME);\)payload = [
                'type' => 'https://example.com',
                'title' => 'Вътрешна грешка на сървъра',
                'status' => 500,
                'request_id' => is_string(requestId) ? requestId : null,
            ];

            \(body = json_encode(\)payload, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);

            return \$this->responseFactory
                ->createResponse(500)
                ->withHeader('Content-Type', 'application/problem+json; charset=utf-8')
                ->withBody(this->streamFactory->createStream(body));
        }
    }
}

final readonly class MiddlewareDispatcher implements RequestHandlerInterface
{
    /**
     * @param list<MiddlewareInterface> \$middlewares Подредени от най-външния към най-вътрешния
     */
    public function __construct(
        private array \$middlewares,
        private RequestHandlerInterface \$fallbackHandler,
    ) {}

    public function handle(ServerRequestInterface \$request): ResponseInterface
    {
        if (\$this->middlewares === []) {
            return this->fallbackHandler->handle(request);
        }

        current = this->middlewares[0];
        \(rest = array_slice(\)this->middlewares, 1);

        return \(current->process(\)request,
            new self(rest, this->fallbackHandler),
        );
    }
}
```

---

## 2. Unit тестове (`PHPUnit` + `nyholm/psr7`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp\Tests;

use DevLibrary\PhpHttp\JsonErrorHandlerMiddleware;
use DevLibrary\PhpHttp\MiddlewareDispatcher;
use DevLibrary\PhpHttp\RequestIdMiddleware;
use Nyholm\Psr7\Factory\Psr17Factory;
use Nyholm\Psr7\ServerRequest;
use PHPUnit\Framework\TestCase;
use Psr\Http\Message\ResponseInterface;
use Psr\Http\Message\ServerRequestInterface;
use Psr\Http\Server\RequestHandlerInterface;
use RuntimeException;

final class Psr7AndMiddlewareTest extends TestCase
{
    public function testPropagatesValidRequestIdAndReplacesInvalidHeader(): void
    {
        \$factory = new Psr17Factory();
        terminal = new readonly class (factory) implements RequestHandlerInterface {
            public function __construct(private Psr17Factory \$factory) {}

            public function handle(ServerRequestInterface \$request): ResponseInterface
            {
                id = (string) request->getAttribute(RequestIdMiddleware::ATTRIBUTE_NAME);

                return \$this->factory
                    ->createResponse(200)
                    ->withBody(this->factory->createStream(id));
            }
        };

        \(dispatcher = new MiddlewareDispatcher([new RequestIdMiddleware()],\)terminal);

        valid = dispatcher->handle(
            (new ServerRequest('GET', '/health'))->withHeader('X-Request-Id', 'req_12345678'),
        );
        self::assertSame('req_12345678', \$valid->getHeaderLine('X-Request-Id'));
        self::assertSame('req_12345678', (string) \$valid->getBody());

        sanitized = dispatcher->handle(
            (new ServerRequest('GET', '/health'))->withHeader('X-Request-Id', "bad\(\r\nid\)"),
        );
        self::assertMatchesRegularExpression('/^[a-f0-9]{32}/', sanitized->getHeaderLine('X-Request-Id'));
    }

    public function testConvertsUnhandledExceptionToProblemJsonWithRequestId(): void
    {
        \(factory = new Psr17Factory();\)failing = new class implements RequestHandlerInterface {
            public function handle(ServerRequestInterface \$request): ResponseInterface
            {
                throw new RuntimeException('Чувствителен SQL детайл');
            }
        };

        \$dispatcher = new MiddlewareDispatcher(
            [
                new RequestIdMiddleware(),
                new JsonErrorHandlerMiddleware(factory, factory),
            ],
            \$failing,
        );

        response = dispatcher->handle(
            (new ServerRequest('POST', '/orders'))->withHeader('X-Request-Id', 'req_abcdef12'),
        );

        self::assertSame(500, \$response->getStatusCode());
        self::assertSame('req_abcdef12', \$response->getHeaderLine('X-Request-Id'));
        self::assertStringContainsString('application/problem+json', \$response->getHeaderLine('Content-Type'));

        /** @var array{status: int, request_id: string} \$decoded */
        \(decoded = json_decode((string)\)response->getBody(), true, 16, JSON_THROW_ON_ERROR);
        self::assertSame(500, \$decoded['status']);
        self::assertSame('req_abcdef12', \$decoded['request_id']);
        self::assertStringNotContainsString('SQL', (string) \$response->getBody());
    }
}
```

---

[⬅️ Предишна](04-00-Intro-To-HTTP-APIs-And-Validation.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-00-JSON-Parsing-And-Strict-Input-Validation.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
