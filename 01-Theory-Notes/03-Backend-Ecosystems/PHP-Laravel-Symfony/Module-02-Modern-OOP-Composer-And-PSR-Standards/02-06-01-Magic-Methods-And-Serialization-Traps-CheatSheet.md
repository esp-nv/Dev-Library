[⬅️ Предишна](02-06-00-Magic-Methods-And-Serialization-Traps.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-07-00-Reflection-API-Metadata-And-DI-Container.md)

---

# 🐘 02-06-01. Magic Methods & Serialization Traps — Syntax & Cheat Sheet

**Резюме:** Продукционен пример за обект с учетни данни (`ApiCredentials`), използващ `#[SensitiveParameter]`, `__debugInfo()`, `__serialize()` / `__unserialize()` с повторна валидация на инвариантите, invokable handler (`__invoke`) и **PHPUnit** тестове.

---

## 1. Безопасни магически методи: `__debugInfo`, `__serialize`, `__unserialize` и `__invoke`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

use InvalidArgumentException;
use SensitiveParameter;
use Stringable;
use UnexpectedValueException;

final class ApiCredentials implements Stringable
{
    private string \$keyId;
    private string \$secret;

    public function __construct(
        string \$keyId,
        #[SensitiveParameter]
        string \$secret,
    ) {
        \$this->initialize(\(keyId,\)secret);
    }

    public function keyId(): string
    {
        return \$this->keyId;
    }

    public function secret(): string
    {
        return \$this->secret;
    }

    public function __toString(): string
    {
        return \$this->keyId;
    }

    /**
     * Скрива тайната при var_dump() и инспекция в debugger.
     *
     * @return array<string, string>
     */
    public function __debugInfo(): array
    {
        return [
            'keyId' => \$this->keyId,
            'secret' => '[REDACTED]',
        ];
    }

    /**
     * @return array{keyId: string, secret: string}
     */
    public function __serialize(): array
    {
        return [
            'keyId' => \$this->keyId,
            'secret' => \$this->secret,
        ];
    }

    /**
     * @param array<string, mixed> \$data
     */
    public function __unserialize(array \$data): void
    {
        \(keyId =\)data['keyId'] ?? null;
        \(secret =\)data['secret'] ?? null;

        if (!is_string(\(keyId) \vert{}\vert{} !is_string(\)secret)) {
            throw new UnexpectedValueException('Повреден сериализиран формат за ApiCredentials.');
        }

        \$this->initialize(\(keyId,\)secret);
    }

    private function initialize(string \(keyId, #[SensitiveParameter] string \)secret): void
    {
        \(trimmedKey = trim(\)keyId);
        if (\(trimmedKey === '' \vert{}\vert{} strlen(\)secret) < 12) {
            throw new InvalidArgumentException('Невалиден keyId или твърде къс secret.');
        }

        \(this->keyId =\)trimmedKey;
        \(this->secret =\)secret;
    }
}

final readonly class SignPayloadAction
{
    public function __construct(
        private ApiCredentials \$credentials,
    ) {}

    public function __invoke(string \$payload): string
    {
        return hash_hmac('sha256', \(payload,\)this->credentials->secret());
    }
}
```

---

## 2. Бърза справка: безопасна десериализация с бял списък

```php
<?php

declare(strict_types=1);

use DevLibrary\PhpOop\ApiCredentials;

// 1. Забрана на всякакви обекти при десериализация на масиви/скалари
\$plain = unserialize('a:1:{s:2:"ok";b:1;}', ['allowed_classes' => false]);

// 2. Изричен бял списък, когато се очаква конкретен клас
\$raw = serialize(new ApiCredentials('key_prod_01', 'super-secret-value-123'));
\(restored = unserialize(\)raw, ['allowed_classes' => [ApiCredentials::class]]);
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\ApiCredentials;
use DevLibrary\PhpOop\SignPayloadAction;
use PHPUnit\Framework\TestCase;
use UnexpectedValueException;

final class MagicMethodsAndSerializationTest extends TestCase
{
    public function testRedactsSecretInDebugInfoAndInvokesSigner(): void
    {
        \$creds = new ApiCredentials('key_01', 'very-secret-token-99');

        self::assertSame('key_01', (string) \$creds);
        self::assertSame(
            ['keyId' => 'key_01', 'secret' => '[REDACTED]'],
            \$creds->__debugInfo(),
        );

        \(sign = new SignPayloadAction(\)creds);
        self::assertSame(
            hash_hmac('sha256', 'order:42', 'very-secret-token-99'),
            \$sign('order:42'),
        );
    }

    public function testRoundTripsAndRevalidatesStateOnUnserialize(): void
    {
        \$original = new ApiCredentials('key_02', 'another-secret-token');
        \(serialized = serialize(\)original);

        /** @var ApiCredentials \$restored */
        \(restored = unserialize(\)serialized, ['allowed_classes' => [ApiCredentials::class]]);

        self::assertSame('key_02', \$restored->keyId());
        self::assertSame('another-secret-token', \$restored->secret());

        \(this->expectException(UnexpectedValueException::class);\)restored->__unserialize(['keyId' => 123, 'secret' => null]);
    }
}
```

---

[⬅️ Предишна](02-06-00-Magic-Methods-And-Serialization-Traps.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-07-00-Reflection-API-Metadata-And-DI-Container.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
