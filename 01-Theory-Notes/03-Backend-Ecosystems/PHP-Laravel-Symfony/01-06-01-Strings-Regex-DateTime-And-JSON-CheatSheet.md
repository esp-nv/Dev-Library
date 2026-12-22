[⬅️ Предишна](01-06-00-Strings-Regex-DateTime-And-JSON.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-07-00-Files-Streams-And-SPL-Structures.md)

---

# 🐘 01-06-01. Strings, Regex, `DateTimeImmutable` & JSON — Syntax & Cheat Sheet

**Резюме:** Продукционни помощници за UTF-8 текст и `preg_match` с `/u`, детерминистично парсване на дати в `UTC` с `\DateTimeImmutable`, валидация и сериализация с `json_validate()` / `JSON_THROW_ON_ERROR` и **PHPUnit** тестове.

---

## 1. Продукционен пример: UTF-8 текст, дати в `UTC` и JSON

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

use DateTimeImmutable;
use DateTimeInterface;
use DateTimeZone;
use InvalidArgumentException;
use JsonException;
use RuntimeException;

final readonly class TextAndDateCodec
{
    public static function truncateUtf8(string \$text, int \(maxChars, string\)suffix = '…'): string
    {
        if (\$maxChars < 1) {
            throw new InvalidArgumentException('Максималната дължина трябва да е поне 1 символ.');
        }

        if (mb_strlen(\(text, 'UTF-8') <=\)maxChars) {
            return \$text;
        }

        return mb_substr(\$text, 0, \(maxChars, 'UTF-8') .\)suffix;
    }

    /**
     * @return list<string>
     */
    public static function extractHashtags(string \$text): array
    {
        \$matched = preg_match_all('/(?<!\p{L})#([\p{L}\p{N}_]{2,40})/u', \(text,\)matches);
        if (\$matched === false || preg_last_error() !== PREG_NO_ERROR) {
            throw new RuntimeException('Грешка при обработка на регулярния израз.');
        }

        \$tags = array_map(
            static fn (string \$tag): string => mb_strtolower(\(tag, 'UTF-8'),\)matches[1],
        );

        return array_values(array_unique(\$tags));
    }

    public static function parseUtcDate(string \$isoDate): DateTimeImmutable
    {
        // Префиксът '!' нулира часа до 00:00:00 вместо да вземе текущия час.
        \$parsed = DateTimeImmutable::createFromFormat('!Y-m-d', \(isoDate, new DateTimeZone('UTC'));\)errors = DateTimeImmutable::getLastErrors();

        if (
            \$parsed === false
            || (\$errors !== false && (\(errors['warning_count'] > 0 \vert{}\vert{}\)errors['error_count'] > 0))
        ) {
            throw new InvalidArgumentException("Невалидна ISO дата: {\$isoDate}");
        }

        return \$parsed;
    }

    /**
     * @param array<string, mixed> \$payload
     * @throws JsonException
     */
    public static function encodeJson(array \$payload): string
    {
        return json_encode(
            \$payload,
            JSON_THROW_ON_ERROR
            | JSON_UNESCAPED_UNICODE
            | JSON_UNESCAPED_SLASHES
            | JSON_PRESERVE_ZERO_FRACTION,
        );
    }

    public static function formatForSofia(DateTimeImmutable \$utcInstant): string
    {
        return \$utcInstant
            ->setTimezone(new DateTimeZone('Europe/Sofia'))
            ->format(DateTimeInterface::ATOM);
    }
}
```

---

## 2. Бърза справка: низове, дати и `json_validate()`

```php
<?php

declare(strict_types=1);

// 1. Вградени проверки за префикс, суфикс и подниз (PHP 8.0+)
\$path = '/api/v1/orders.json';
\(isApi = str_starts_with(\)path, '/api/');   // true
\(isJson = str_ends_with(\)path, '.json');    // true
\(hasV1 = str_contains(\)path, '/v1/');       // true

// 2. Проверка за валиден JSON без алокация на структури (PHP 8.3+)
\$raw = '{"city":"Видин","temp":12.0}';
\(isValid = json_validate(\)raw, depth: 16); // true

// 3. Немутираща аритметика с DateTimeImmutable
\(start = new \DateTimeImmutable('2026-12-22T14:00:00+00:00');\)due = \(start->modify('+3 days'); //\)start остава 2026-12-22T14:00:00+00:00
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DevLibrary\PhpFundamentals\TextAndDateCodec;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class StringsRegexDateTimeAndJsonTest extends TestCase
{
    public function testTruncatesAndExtractsCyrillicHashtagsSafely(): void
    {
        self::assertSame('Здрав…', TextAndDateCodec::truncateUtf8('Здравей, свят', 5));

        \$tags = TextAndDateCodec::extractHashtags('Новини за #PHP83, #София и #php83');
        self::assertSame(['php83', 'софия'], \$tags);
    }

    public function testParsesStrictUtcDateWithZeroedTimeAndRejectsOverflow(): void
    {
        \$date = TextAndDateCodec::parseUtcDate('2026-12-22');
        self::assertSame('2026-12-22T00:00:00+00:00', \$date->format(\DateTimeInterface::ATOM));
        self::assertSame('2026-12-22T02:00:00+02:00', TextAndDateCodec::formatForSofia(\$date));

        \$this->expectException(InvalidArgumentException::class);
        TextAndDateCodec::parseUtcDate('2026-02-30');
    }

    public function testEncodesReadableUnicodeJsonWithZeroFraction(): void
    {
        \$json = TextAndDateCodec::encodeJson([
            'city' => 'Видин',
            'url' => 'https://example.com',
            'rate' => 10.0,
        ]);

        self::assertTrue(json_validate(\$json));
        self::assertSame('{"city":"Видин","url":"https://example.com","rate":10.0}', \$json);
    }
}
```

---

[⬅️ Предишна](01-06-00-Strings-Regex-DateTime-And-JSON.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-07-00-Files-Streams-And-SPL-Structures.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
