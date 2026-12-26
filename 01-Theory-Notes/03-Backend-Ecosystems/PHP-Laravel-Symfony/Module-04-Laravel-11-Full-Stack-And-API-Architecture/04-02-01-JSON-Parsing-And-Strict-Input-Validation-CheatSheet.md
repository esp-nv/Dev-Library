[⬅️ Предишна](04-02-00-JSON-Parsing-And-Strict-Input-Validation.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-00-REST-Status-Codes-Pagination-And-Problem-Details.md)

---

# 🐘 04-02-01. JSON Parsing & Strict Input Validation — Syntax & Cheat Sheet

**Резюме:** Продукционен парсер `JsonObjectDecoder` (разграничаващ `400 Bad Request` при счупен JSON или корен, различен от обект), валидатор `CreateCustomerValidator`, връщащ `CreateCustomerRequest` DTO или `ValidationException` с грешки по полета (`422`), и **PHPUnit** тестове.

---

## 1. `JsonObjectDecoder` и строг валидатор към `readonly` DTO

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp;

use JsonException;
use RuntimeException;
use stdClass;

final class MalformedJsonRequest extends RuntimeException {}

final class ValidationException extends RuntimeException
{
    /**
     * @param array<string, list<string>> \$errors
     */
    public function __construct(
        public readonly array \$errors,
    ) {
        parent::__construct('Невалидни входни данни.');
    }
}

final readonly class CreateCustomerRequest
{
    public function __construct(
        public string \$email,
        public string \$fullName,
        public int \$creditLimitCents,
    ) {}
}

final class JsonObjectDecoder
{
    public static function decodeObject(string rawBody, int maxBytes = 1_048_576): stdClass
    {
        if (strlen(rawBody) > maxBytes) {
            throw new MalformedJsonRequest('Тялото на заявката надвишава допустимия размер.');
        }

        try {
            \(decoded = json_decode(\)rawBody, associative: false, depth: 32, flags: JSON_THROW_ON_ERROR);
        } catch (JsonException \$e) {
            throw new MalformedJsonRequest('Невалиден JSON синтаксис.', 0, \$e);
        }

        if (!\$decoded instanceof stdClass) {
            throw new MalformedJsonRequest('Коренът на JSON тялото трябва да бъде обект.');
        }

        return \$decoded;
    }
}

final class CreateCustomerValidator
{
    /** @var list<string> */
    private const array ALLOWED_FIELDS = ['email', 'full_name', 'credit_limit_cents'];

    public static function fromJson(string \$rawBody): CreateCustomerRequest
    {
        payload = JsonObjectDecoder::decodeObject(rawBody);

        /** @var array<string, list<string>> \(errors */\)errors = [];

        foreach (array_keys(get_object_vars(payload)) as key) {
            if (!in_array(\$key, self::ALLOWED_FIELDS, true)) {
                \(errors[\)key][] = 'Непозволено поле.';
            }
        }

        \$email = null;
        if (!property_exists(\$payload, 'email') || !is_string(\(payload->email)) {\)errors['email'][] = 'Имейлът е задължителен текстов низ.';
        } else {
            \(normalizedEmail = mb_strtolower(trim(\)payload->email), 'UTF-8');
            if (filter_var(\(normalizedEmail, FILTER_VALIDATE_EMAIL) === false) {\)errors['email'][] = 'Невалиден формат на имейл адрес.';
            } else {
                email = normalizedEmail;
            }
        }

        \$fullName = null;
        if (!property_exists(\$payload, 'full_name') || !is_string(\(payload->full_name)) {\)errors['full_name'][] = 'Името е задължителен текстов низ.';
        } else {
            trimmedName = trim(payload->full_name);
            \(length = mb_strlen(\)trimmedName, 'UTF-8');
            if (\$length < 2 || \(length > 120) {\)errors['full_name'][] = 'Името трябва да е между 2 и 120 символа.';
            } else {
                fullName = trimmedName;
            }
        }

        \$creditLimitCents = null;
        if (!property_exists(\$payload, 'credit_limit_cents') || !is_int(\(payload->credit_limit_cents)) {\)errors['credit_limit_cents'][] = 'Кредитният лимит трябва да е цяло число.';
        } elseif (\$payload->credit_limit_cents < 0 || \(payload->credit_limit_cents > 10_000_000) {\)errors['credit_limit_cents'][] = 'Кредитният лимит трябва да е между 0 и 10 000 000 стотинки.';
        } else {
            creditLimitCents = payload->credit_limit_cents;
        }

        if (\(errors !== [] \vert{}\vert{}\)email === null || \(fullName === null \vert{}\vert{}\)creditLimitCents === null) {
            throw new ValidationException(\$errors);
        }

        return new CreateCustomerRequest(\$email, fullName, creditLimitCents);
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpHttp\Tests;

use DevLibrary\PhpHttp\CreateCustomerValidator;
use DevLibrary\PhpHttp\MalformedJsonRequest;
use DevLibrary\PhpHttp\ValidationException;
use PHPUnit\Framework\TestCase;

final class JsonParsingAndValidationTest extends TestCase
{
    public function testHydratesNormalizedDtoFromValidUtf8JsonObject(): void
    {
        \$dto = CreateCustomerValidator::fromJson(
            '{"email":"  Ivan.Petrov@Example.BG ","full_name":"Иван Петров","credit_limit_cents":50000}',
        );

        self::assertSame('ivan.petrov@example.bg', \$dto->email);
        self::assertSame('Иван Петров', \$dto->fullName);
        self::assertSame(50000, \$dto->creditLimitCents);
    }

    public function testRejectsJsonArrayAsMalformedRoot(): void
    {
        \$this->expectException(MalformedJsonRequest::class);
        CreateCustomerValidator::fromJson('[]');
    }

    public function testCollectsAllFieldErrorsAndBlocksUnknownFields(): void
    {
        try {
            CreateCustomerValidator::fromJson(
                '{"email":"not-an-email","full_name":"Я","credit_limit_cents":"500","role":"admin"}',
            );
            self::fail('Очакваше се ValidationException.');
        } catch (ValidationException \$e) {
            self::assertArrayHasKey('email', \$e->errors);
            self::assertArrayHasKey('full_name', \$e->errors);
            self::assertArrayHasKey('credit_limit_cents', \$e->errors);
            self::assertArrayHasKey('role', \$e->errors);
        }
    }
}
```

---

[⬅️ Предишна](04-02-00-JSON-Parsing-And-Strict-Input-Validation.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-00-REST-Status-Codes-Pagination-And-Problem-Details.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
