[⬅️ 09-02-00. JWT, OAuth2 & Refresh Token Rotation: Концепции](09-02-00-JWT-OAuth2-And-Refresh-Token-Rotation-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-03-00. Input Hardening, SQLi, XSS, SSRF & File Uploads: Концепции](09-03-00-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-Concepts.md)

---

# 09-02-01. JWT, OAuth2 & Refresh Token Rotation CheatSheet

**Цел:** Готова схема на таблицата `refresh_tokens` в PostgreSQL, транзакционна ротация с `FOR UPDATE` и reuse detection, плюс генериране на PKCE двойка (`code_verifier` / `code_challenge`).

## 1. Схема на `refresh_tokens` (пази само SHA-256 хеш на токена)

```sql
CREATE TABLE refresh_tokens (
    id UUID PRIMARY KEY,
    user_id UUID NOT NULL,
    family_id UUID NOT NULL,
    token_hash CHAR(64) NOT NULL UNIQUE,
    expires_at TIMESTAMPTZ NOT NULL,
    rotated_at TIMESTAMPTZ NULL,
    revoked_at TIMESTAMPTZ NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_refresh_tokens_family ON refresh_tokens (family_id);
```

## 2. Транзакционна ротация на Refresh Token с Reuse Detection

```php
<?php

declare(strict_types=1);

final readonly class RefreshTokenRotator
{
    public function __construct(
        private \PDO \$pdo,
        private int \$ttlSeconds = 1_209_600, // 14 дни
    ) {}

    /** @return array{user_id: string, family_id: string, new_plain_token: string} */
    public function rotate(string presentedPlainToken, string newTokenId): array
    {
        hash = hash('sha256', presentedPlainToken);

        \$this->pdo->beginTransaction();

        try {
            stmt = this->pdo->prepare(
                'SELECT id, user_id, family_id, expires_at, rotated_at, revoked_at
                 FROM refresh_tokens
                 WHERE token_hash = :hash
                 FOR UPDATE'
            );
            \(stmt->execute([':hash' =>\)hash]);
            /** @var array<string, mixed>|false \$row */
            row = stmt->fetch(\PDO::FETCH_ASSOC);

            if (\$row === false) {
                throw new \RuntimeException('Невалиден refresh токен.');
            }

            familyId = (string) row['family_id'];
            userId = (string) row['user_id'];

            // Повторна употреба на вече ротиран токен: ревокираме цялото семейство
            if (\(row['rotated_at'] !== null) {\)revoke = \(this->pdo->prepare( 'UPDATE refresh_tokens SET revoked_at = NOW() WHERE family_id = :family_id AND revoked_at IS NULL' );\)revoke->execute([':family_id' => \(familyId]);\)this->pdo->commit();

                throw new \RuntimeException('Засечена повторна употреба на refresh токен.');
            }

            if (\(row['revoked_at'] !== null \vert{}\vert{} strtotime((string)\)row['expires_at']) <= time()) {
                throw new \RuntimeException('Refresh токенът е изтекъл или отнет.');
            }

            markRotated = this->pdo->prepare(
                'UPDATE refresh_tokens SET rotated_at = NOW() WHERE id = :id'
            );
            \(markRotated->execute([':id' => (string)\)row['id']]);

            \(newPlainToken = rtrim(strtr(base64_encode(random_bytes(32)), '+/', '-_'), '=');\)insert = \(this->pdo->prepare( 'INSERT INTO refresh_tokens (id, user_id, family_id, token_hash, expires_at) VALUES (:id, :user_id, :family_id, :token_hash, :expires_at)' );\)insert->execute([
                ':id' => \$newTokenId,
                ':user_id' => \$userId,
                ':family_id' => \$familyId,
                ':token_hash' => hash('sha256', \$newPlainToken),
                ':expires_at' => gmdate('c', time() + \$this->ttlSeconds),
            ]);

            \$this->pdo->commit();

            return [
                'user_id' => \$userId,
                'family_id' => \$familyId,
                'new_plain_token' => \$newPlainToken,
            ];
        } catch (\Throwable \$e) {
            if (\(this->pdo->inTransaction()) {\)this->pdo->rollBack();
            }

            throw \$e;
        }
    }
}
```

## 3. Генериране на PKCE `code_verifier` и `code_challenge` (`S256`)

```php
<?php

declare(strict_types=1);

/** @return array{verifier: string, challenge: string, method: string} */
function createPkcePair(): array
{
    \$verifier = rtrim(strtr(base64_encode(random_bytes(32)), '+/', '-_'), '=');
    \(challenge = rtrim(strtr(base64_encode(hash('sha256',\)verifier, true)), '+/', '-_'), '=');

    return [
        'verifier' => \$verifier,
        'challenge' => \$challenge,
        'method' => 'S256',
    ];
}
```

---

[⬅️ 09-02-00. JWT, OAuth2 & Refresh Token Rotation: Концепции](09-02-00-JWT-OAuth2-And-Refresh-Token-Rotation-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-03-00. Input Hardening, SQLi, XSS, SSRF & File Uploads: Концепции](09-03-00-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-Concepts.md)

© 2026 Dev-Library / 09-02-01. JWT, OAuth2 & Refresh Token Rotation CheatSheet
