[⬅️ Предишна](01-04-RESTful-API-Design-And-Production-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-00-GraphQL-Schema-DataLoader-And-Protection.md)

---

# 🐘 01-05. RESTful API Design, Validation, RFC 9457 & Rate Limiting — PHP / Laravel

**Резюме:** Продукционна имплементация на ключовите RESTful API механизми в **PHP 8.3+ / Laravel 11+**. Покрива стандартизирани грешки по **RFC 9457 (`ProblemDetails`)**, защита от дублирани `POST` заявки чрез **`IdempotencyStore`** с каноничен SHA-256 fingerprint, **Cursor (Keyset) пагинация**, **`TokenBucketRateLimiter`**, интеграция с **Laravel 11+ (`FormRequest`, `JsonResource`, `bootstrap/app.php` exception handling)** и изолирани **`PHPUnit`** тестове.

---

## 1. Стандартизирани Грешки по RFC 9457 (`ProblemDetails`)

Използваме `final readonly class`, имплементиращ `JsonSerializable`, за стриктно типизиран `application/problem+json` изход:

```php
<?php

declare(strict_types=1);

namespace DevLibrary\RestApi;

use JsonSerializable;
use RuntimeException;

final readonly class ProblemDetails implements JsonSerializable
{
    /**
     * @param array<string, list<string>>|null $errors
     */
    public function __construct(
        public string $type,
        public string $title,
        public int $status,
        public string $detail,
        public string $instance,
        public ?string $traceId = null,
        public ?array $errors = null,
    ) {}

    /**
     * @return array<string, mixed>
     */
    public function jsonSerialize(): array
    {
        $payload = [
            'type' => $this->type,
            'title' => $this->title,
            'status' => $this->status,
            'detail' => $this->detail,
            'instance' => $this->instance,
        ];

        if ($this->traceId !== null) {
            $payload['traceId'] = $this->traceId;
        }
        if ($this->errors !== null) {
            $payload['errors'] = $this->errors;
        }

        return $payload;
    }
}

final class ApiProblemException extends RuntimeException
{
    public function __construct(public readonly ProblemDetails $problem)
    {
        parent::__construct($problem->detail, $problem->status);
    }
}
```

---

## 2. Идемпотентност на `POST` Заявки (`IdempotencyStore`)

Изчислява каноничен SHA-256 отпечатък на тялото, връща кеширания отговор при повторен опит и блокира конкурентни (`409 Conflict`) или подменени (`422 Unprocessable Entity`) заявки:

```php
<?php

declare(strict_types=1);

namespace DevLibrary\RestApi;

enum IdempotencyStatus: string
{
    case InProgress = 'in_progress';
    case Completed = 'completed';
}

final readonly class StoredHttpResponse
{
    /**
     * @param array<string, mixed> $body
     * @param array<string, string> $headers
     */
    public function __construct(
        public int $statusCode,
        public array $body,
        public array $headers = [],
    ) {}
}

final class IdempotencyStore
{
    /**
     * @var array<string, array{
     *     payloadHash: string,
     *     status: IdempotencyStatus,
     *     expiresAt: float,
     *     response: StoredHttpResponse|null
     * }>
     */
    private array $records = [];

    public function __construct(private readonly float $ttlSeconds = 86400.0) {}

    /**
     * @param array<string, mixed> $payload
     */
    public static function computePayloadHash(array $payload): string
    {
        $normalized = self::sortRecursive($payload);
        $json = json_encode($normalized, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
        return hash('sha256', $json);
    }

    /**
     * @param array<string, mixed> $payload
     */
    public function beginOrReplay(
        ?string $key,
        array $payload,
        string $instance,
        ?float $now = null,
    ): ?StoredHttpResponse {
        if ($key === null || trim($key) === '') {
            throw new ApiProblemException(new ProblemDetails(
                type: 'https://example.com',
                title: 'Missing Idempotency-Key Header',
                status: 400,
                detail: "Хедърът 'Idempotency-Key' е задължителен за тази операция.",
                instance: $instance,
            ));
        }

        $currentTime = $now ?? microtime(true);
        $payloadHash = self::computePayloadHash($payload);

        if (isset($this->records[$key]) && $this->records[$key]['expiresAt'] <= $currentTime) {
            unset($this->records[$key]);
        }

        if (!isset($this->records[$key])) {
            $this->records[$key] = [
                'payloadHash' => $payloadHash,
                'status' => IdempotencyStatus::InProgress,
                'expiresAt' => $currentTime + $this->ttlSeconds,
                'response' => null,
            ];
            return null;
        }

        $existing = $this->records[$key];

        if (!hash_equals($existing['payloadHash'], $payloadHash)) {
            throw new ApiProblemException(new ProblemDetails(
                type: 'https://example.com',
                title: 'Idempotency Key Payload Mismatch',
                status: 422,
                detail: 'Същият Idempotency-Key е използван с различно тяло на заявката.',
                instance: $instance,
            ));
        }

        if ($existing['status'] === IdempotencyStatus::InProgress) {
            throw new ApiProblemException(new ProblemDetails(
                type: 'https://example.com',
                title: 'Concurrent Request In Progress',
                status: 409,
                detail: 'Заявка с този Idempotency-Key все още се обработва.',
                instance: $instance,
            ));
        }

        return $existing['response'];
    }

    public function complete(string $key, StoredHttpResponse $response, ?float $now = null): void
    {
        if (!isset($this->records[$key])) {
            return;
        }
        $currentTime = $now ?? microtime(true);
        $this->records[$key]['status'] = IdempotencyStatus::Completed;
        $this->records[$key]['response'] = $response;
        $this->records[$key]['expiresAt'] = $currentTime + $this->ttlSeconds;
    }

    public function abort(string $key): void
    {
        unset($this->records[$key]);
    }

    /**
     * @param mixed $value
     * @return mixed
     */
    private static function sortRecursive(mixed $value): mixed
    {
        if (!is_array($value)) {
            return $value;
        }
        if (!array_is_list($value)) {
            ksort($value);
        }
        foreach ($value as $k => $v) {
            $value[$k] = self::sortRecursive($v);
        }
        return $value;
    }
}
```

---

## 3. Cursor (Keyset) Пагинация & Token Bucket Rate Limiter

Стабилна пагинация без `OFFSET` деградация с Base64URL курсори и прецизен Token Bucket лимитер:

```php
<?php

declare(strict_types=1);

namespace DevLibrary\RestApi;

use InvalidArgumentException;
use Throwable;

/**
 * @template T
 */
final readonly class CursorPage
{
    /**
     * @param list<T> $items
     */
    public function __construct(
        public array $items,
        public ?string $nextCursor,
        public bool $hasMore,
    ) {}
}

final class KeysetPaginator
{
    public static function encodeCursor(int $lastId): string
    {
        $json = json_encode(['id' => $lastId], JSON_THROW_ON_ERROR);
        return rtrim(strtr(base64_encode($json), '+/', '-_'), '=');
    }

    public static function decodeCursor(?string $cursor, string $instance): int
    {
        if ($cursor === null || trim($cursor) === '') {
            return 0;
        }

        try {
            $padded = strtr($cursor, '-_', '+/');
            $remainder = strlen($padded) % 4;
            if ($remainder > 0) {
                $padded .= str_repeat('=', 4 - $remainder);
            }

            $decoded = base64_decode($padded, true);
            if ($decoded === false) {
                throw new InvalidArgumentException('Base64 decode failed.');
            }

            $data = json_decode($decoded, true, 512, JSON_THROW_ON_ERROR);
            if (!is_array($data) || !isset($data['id']) || !is_int($data['id']) || $data['id'] < 0) {
                throw new InvalidArgumentException('Invalid cursor id.');
            }

            return $data['id'];
        } catch (Throwable) {
            throw new ApiProblemException(new ProblemDetails(
                type: 'https://example.com',
                title: 'Invalid Pagination Cursor',
                status: 400,
                detail: 'Подаденият курсор за пагинация е невалиден или повреден.',
                instance: $instance,
            ));
        }
    }

    /**
     * @template T
     * @param list<T> $records
     * @param callable(T): int $idSelector
     * @return CursorPage<T>
     */
    public static function paginate(
        array $records,
        callable $idSelector,
        ?string $cursor,
        int $limit,
        string $instance,
    ): CursorPage {
        if ($limit < 1 || $limit > 100) {
            throw new ApiProblemException(new ProblemDetails(
                type: 'https://example.com',
                title: 'Invalid Page Limit',
                status: 400,
                detail: "Параметърът 'limit' трябва да бъде между 1 и 100.",
                instance: $instance,
            ));
        }

        $afterId = self::decodeCursor($cursor, $instance);

        usort($records, static fn (mixed $a, mixed $b): int => $idSelector($a) <=> $idSelector($b));
        $filtered = array_values(array_filter(
            $records,
            static fn (mixed $item): bool => $idSelector($item) > $afterId
        ));

        $pageItems = array_slice($filtered, 0, $limit);
        $hasMore = count($filtered) > $limit;
        $nextCursor = ($hasMore && $pageItems !== [])
            ? self::encodeCursor($idSelector($pageItems[array_key_last($pageItems)]))
            : null;

        return new CursorPage($pageItems, $nextCursor, $hasMore);
    }
}

final readonly class RateLimitDecision
{
    public function __construct(
        public bool $allowed,
        public int $limit,
        public int $remaining,
        public int $retryAfterSeconds,
    ) {}
}

final class TokenBucketRateLimiter
{
    /**
     * @var array<string, array{available: float, lastUpdated: float}>
     */
    private array $buckets = [];

    public function __construct(
        private readonly int $capacity,
        private readonly float $refillRatePerSec,
    ) {
        if ($capacity <= 0 || $refillRatePerSec <= 0.0) {
            throw new InvalidArgumentException('Капацитетът и скоростта трябва да са положителни.');
        }
    }

    public function consume(string $clientKey, float $tokens = 1.0, ?float $now = null): RateLimitDecision
    {
        $currentTime = $now ?? microtime(true);
        $state = $this->buckets[$clientKey] ?? [
            'available' => (float) $this->capacity,
            'lastUpdated' => $currentTime,
        ];

        $elapsed = max(0.0, $currentTime - $state['lastUpdated']);
        $available = min((float) $this->capacity, $state['available'] + $elapsed * $this->refillRatePerSec);

        if ($available >= $tokens) {
            $available -= $tokens;
            $this->buckets[$clientKey] = [
                'available' => $available,
                'lastUpdated' => $currentTime,
            ];

            return new RateLimitDecision(
                allowed: true,
                limit: $this->capacity,
                remaining: (int) floor($available),
                retryAfterSeconds: 0,
            );
        }

        $missing = $tokens - $available;
        $retryAfter = max(1, (int) ceil($missing / $this->refillRatePerSec));
        $this->buckets[$clientKey] = [
            'available' => $available,
            'lastUpdated' => $currentTime,
        ];

        return new RateLimitDecision(
            allowed: false,
            limit: $this->capacity,
            remaining: 0,
            retryAfterSeconds: $retryAfter,
        );
    }
}
```

---

## 4. Продукционна Интеграция с Laravel 11+ (`FormRequest`, `JsonResource` & RFC 9457)

В Laravel 11+ регистрираме глобален handler в `bootstrap/app.php` и използваме `FormRequest` за валидация и `JsonResource` за сериализация:

```php
<?php

declare(strict_types=1);

namespace App\Http\Requests;

use Illuminate\Foundation\Http\FormRequest;

final class StoreOrderRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    /**
     * @return array<string, mixed>
     */
    public function rules(): array
    {
        return [
            'customer_id' => ['required', 'string', 'min:3', 'max:64'],
            'amount' => ['required', 'numeric', 'gt:0'],
            'currency' => ['required', 'string', 'regex:/^[A-Z]{3}$/'],
        ];
    }
}
```

```php
<?php

// В bootstrap/app.php (Laravel 11+):
use DevLibrary\RestApi\ApiProblemException;
use DevLibrary\RestApi\ProblemDetails;
use Illuminate\Http\Request;
use Illuminate\Validation\ValidationException;

/*
->withExceptions(function (Exceptions $exceptions): void {
    $exceptions->render(function (ApiProblemException $e, Request $request) {
        return response()
            ->json($e->problem->jsonSerialize(), $e->problem->status)
            ->header('Content-Type', 'application/problem+json');
    });

    $exceptions->render(function (ValidationException $e, Request $request) {
        $problem = new ProblemDetails(
            type: 'https://example.com',
            title: 'Input Validation Failed',
            status: 422,
            detail: 'Входните данни не отговарят на правилата за валидация.',
            instance: '/' . ltrim($request->path(), '/'),
            errors: $e->errors(),
        );

        return response()
            ->json($problem->jsonSerialize(), 422)
            ->header('Content-Type', 'application/problem+json');
    });
})
*/
```

---

## 5. Unit Тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace Tests\Unit;

use DevLibrary\RestApi\ApiProblemException;
use DevLibrary\RestApi\IdempotencyStore;
use DevLibrary\RestApi\KeysetPaginator;
use DevLibrary\RestApi\StoredHttpResponse;
use DevLibrary\RestApi\TokenBucketRateLimiter;
use PHPUnit\Framework\TestCase;

final class RestApiPrimitivesTest extends TestCase
{
    public function testIdempotencyStoreReplaysCompletedAndBlocksConflictsOrMismatches(): void
    {
        \(store = new IdempotencyStore(ttlSeconds: 60.0);\)payload = ['customer_id' => 'cust-1', 'amount' => 120.0, 'currency' => 'EUR'];

        // 1. Първа заявка -> null
        self::assertNull(store->beginOrReplay('idem-1', payload, '/api/v1/orders', now: 100.0));

        // 2. Конкурентна заявка преди complete -> 409 Conflict
        try {
            store->beginOrReplay('idem-1', payload, '/api/v1/orders', now: 101.0);
            self::fail('Очакваше се 409 Conflict.');
        } catch (ApiProblemException \$e) {
            self::assertSame(409, \$e->problem->status);
        }

        // 3. Завършване
        \$expected = new StoredHttpResponse(201, ['orderId' => 'ord-42']);
        store->complete('idem-1', expected, now: 102.0);

        // 4. Повторен опит с различен ред на ключовете -> 201 Replay
        \$reordered = ['currency' => 'EUR', 'amount' => 120.0, 'customer_id' => 'cust-1'];
        self::assertEquals(\$expected, store->beginOrReplay('idem-1', reordered, '/api/v1/orders', now: 105.0));

        // 5. Същият ключ с променена стойност -> 422 Unprocessable Entity
        try {
            \$store->beginOrReplay(
                'idem-1',
                ['customer_id' => 'cust-1', 'amount' => 999.0, 'currency' => 'EUR'],
                '/api/v1/orders',
                now: 106.0
            );
            self::fail('Очакваше се 422 Unprocessable Entity.');
        } catch (ApiProblemException \$e) {
            self::assertSame(422, \$e->problem->status);
        }
    }

    public function testKeysetPaginatorTraversesCollectionWithoutDrift(): void
    {
        \$orders = [
            ['id' => 10, 'sku' => 'SKU-10'],
            ['id' => 20, 'sku' => 'SKU-20'],
            ['id' => 30, 'sku' => 'SKU-30'],
            ['id' => 40, 'sku' => 'SKU-40'],
            ['id' => 50, 'sku' => 'SKU-50'],
        ];

        p1 = KeysetPaginator::paginate(orders, static fn (array x): int => x['id'], null, 2, '/api/v1/orders');
        self::assertSame([10, 20], array_column(\$p1->items, 'id'));
        self::assertTrue(\$p1->hasMore);
        self::assertNotNull(\$p1->nextCursor);

        \$p2 = KeysetPaginator::paginate(orders, static fn (array x): int => \(x['id'],\)p1->nextCursor, 2, '/api/v1/orders');
        self::assertSame([30, 40], array_column(\$p2->items, 'id'));
        self::assertTrue(\$p2->hasMore);

        \$p3 = KeysetPaginator::paginate(orders, static fn (array x): int => \(x['id'],\)p2->nextCursor, 2, '/api/v1/orders');
        self::assertSame([50], array_column(\$p3->items, 'id'));
        self::assertFalse(\$p3->hasMore);
        self::assertNull(\$p3->nextCursor);
    }

    public function testTokenBucketRateLimiterEnforcesBurstAndRefills(): void
    {
        \$limiter = new TokenBucketRateLimiter(capacity: 2, refillRatePerSec: 0.5);

        d1 = limiter->consume('client-1', now: 0.0);
        d2 = limiter->consume('client-1', now: 0.0);
        d3 = limiter->consume('client-1', now: 0.0);

        self::assertTrue(\$d1->allowed);
        self::assertSame(1, \$d1->remaining);
        self::assertTrue(\$d2->allowed);
        self::assertSame(0, \$d2->remaining);
        self::assertFalse(\$d3->allowed);
        self::assertSame(2, \$d3->retryAfterSeconds);

        d4 = limiter->consume('client-1', now: 2.0);
        self::assertTrue(\$d4->allowed);
        self::assertSame(0, \$d4->remaining);
    }
}
```

---

[⬅️ Предишна](01-04-RESTful-API-Design-And-Production-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-00-GraphQL-Schema-DataLoader-And-Protection.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
