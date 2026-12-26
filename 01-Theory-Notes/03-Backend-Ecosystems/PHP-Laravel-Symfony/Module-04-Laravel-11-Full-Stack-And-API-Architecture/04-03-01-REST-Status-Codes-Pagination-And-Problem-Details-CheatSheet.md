[⬅️ Предишна](04-03-00-REST-Status-Codes-Pagination-And-Problem-Details.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-00-Authentication-HMAC-And-Rate-Limiting.md)

---

# 🐘 04-03-01. REST Status Codes, Cursor Pagination & RFC 9457 Problem Details — Syntax & Cheat Sheet

**Резюме:** Продукционни класове в **PHP 8.3+**: `ProblemDetails` (RFC 9457 `application/problem+json` с разширение `errors` за `422`), `OpaqueCursor` (Base64URL кодиране/декодиране без padding), `CursorPage` с логиката `limit + 1` и **PHPUnit** тестове.

---

## 1. RFC 9457 `ProblemDetails` и keyset `CursorPage`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp;

use InvalidArgumentException;
use JsonException;
use stdClass;

final readonly class ProblemDetails
{
    /**
     * @param array<string, mixed> \$extensions
     */
    public function __construct(
        public string \$type,
        public string \$title,
        public int \$status,
        public ?string \$detail = null,
        public ?string \$instance = null,
        public array \$extensions = [],
    ) {}

    /**
     * @param array<string, list<string>> \$fieldErrors
     */
    public static function validationFailed(array fieldErrors, ?string instance = null): self
    {
        return new self(
            type: 'https://example.com',
            title: 'Невалидни входни данни',
            status: 422,
            detail: 'Едно или повече полета не отговарят на правилата за валидация.',
            instance: \$instance,
            extensions: ['errors' => \$fieldErrors],
        );
    }

    public function toJson(): string
    {
        \$document = [
            'type' => \$this->type,
            'title' => \$this->title,
            'status' => \$this->status,
        ];

        if (\$this->detail !== null) {
            \(document['detail'] =\)this->detail;
        }

        if (\$this->instance !== null) {
            \(document['instance'] =\)this->instance;
        }

        foreach (\$this->extensions as key => value) {
            if (!array_key_exists(\$key, \(document)) {\)document[\(key] =\)value;
            }
        }

        return json_encode(\$document, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
    }
}

final class OpaqueCursor
{
    public static function encodeId(int \$lastId): string
    {
        \(json = json_encode(['id' =>\)lastId], JSON_THROW_ON_ERROR);

        return rtrim(strtr(base64_encode(\$json), '+/', '-_'), '=');
    }

    public static function decodeId(string \$cursor): int
    {
        padded = strtr(cursor, '-_', '+/');
        remainder = strlen(padded) % 4;
        if (\$remainder !== 0) {
            \(padded .= str_repeat('=', 4 -\)remainder);
        }

        \(raw = base64_decode(\)padded, strict: true);
        if (\$raw === false) {
            throw new InvalidArgumentException('Невалиден курсор за пагинация.');
        }

        try {
            \(decoded = json_decode(\)raw, associative: false, depth: 4, flags: JSON_THROW_ON_ERROR);
        } catch (JsonException \$e) {
            throw new InvalidArgumentException('Повреден курсор за пагинация.', 0, \$e);
        }

        if (!\(decoded instanceof stdClass \vert{}\vert{} !property_exists(\)decoded, 'id') || !is_int(\(decoded->id) \vert{}\vert{}\)decoded->id < 1) {
            throw new InvalidArgumentException('Курсорът не съдържа валиден идентификатор.');
        }

        return \$decoded->id;
    }
}

/**
 * @template T
 */
final readonly class CursorPage
{
    /**
     * @param list<T> \$items
     */
    public function __construct(
        public array \$items,
        public ?string \$nextCursor,
    ) {}

    /**
     * Изгражда страница от заявка, върнала до (\$limit + 1) реда.
     *
     * @template TItem
     * @param list<TItem> \$fetchedRows
     * @param callable(TItem): int \$idExtractor
     * @return self<TItem>
     */
    public static function fromPlusOne(array \$fetchedRows, int limit, callable idExtractor): self
    {
        \$hasMore = count(fetchedRows) > limit;
        \$pageItems = \(hasMore ? array_slice(\)fetchedRows, 0, limit) : fetchedRows;

        \$nextCursor = null;
        if (\(hasMore &&\)pageItems !== []) {
            lastItem = pageItems[count(\(pageItems) - 1];\)nextCursor = OpaqueCursor::encodeId(idExtractor(lastItem));
        }

        return new self(pageItems, nextCursor);
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp\Tests;

use DevLibrary\PhpHttp\CursorPage;
use DevLibrary\PhpHttp\OpaqueCursor;
use DevLibrary\PhpHttp\ProblemDetails;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class ProblemDetailsAndCursorPaginationTest extends TestCase
{
    public function testSerializesRfc9457ValidationProblemDocument(): void
    {
        \$problem = ProblemDetails::validationFailed(
            fieldErrors: ['email' => ['Невалиден формат.']],
            instance: '/customers',
        );

        /** @var array<string, mixed> \$decoded */
        \(decoded = json_decode(\)problem->toJson(), true, 16, JSON_THROW_ON_ERROR);

        self::assertSame('https://example.com', \$decoded['type']);
        self::assertSame(422, \$decoded['status']);
        self::assertSame('/customers', \$decoded['instance']);
        self::assertSame(['email' => ['Невалиден формат.']], \$decoded['errors']);
    }

    public function testBuildsCursorPageFromLimitPlusOneRowsAndRoundTripsCursor(): void
    {
        \$rows = [
            ['id' => 10, 'email' => 'a@example.bg'],
            ['id' => 11, 'email' => 'b@example.bg'],
            ['id' => 12, 'email' => 'c@example.bg'],
        ];

        \$page = CursorPage::fromPlusOne(
            fetchedRows: \$rows,
            limit: 2,
            idExtractor: static fn (array row): int => row['id'],
        );

        self::assertCount(2, \$page->items);
        self::assertNotNull(\$page->nextCursor);
        self::assertSame(11, OpaqueCursor::decodeId(\$page->nextCursor));

        \$lastPage = CursorPage::fromPlusOne(
            fetchedRows: [['id' => 12, 'email' => 'c@example.bg']],
            limit: 2,
            idExtractor: static fn (array row): int => row['id'],
        );
        self::assertNull(\$lastPage->nextCursor);
    }

    public function testRejectsCorruptedCursor(): void
    {
        \$this->expectException(InvalidArgumentException::class);
        OpaqueCursor::decodeId('not-valid-base64!!!');
    }
}
```

---

[⬅️ Предишна](04-03-00-REST-Status-Codes-Pagination-And-Problem-Details.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-04-00-Authentication-HMAC-And-Rate-Limiting.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
