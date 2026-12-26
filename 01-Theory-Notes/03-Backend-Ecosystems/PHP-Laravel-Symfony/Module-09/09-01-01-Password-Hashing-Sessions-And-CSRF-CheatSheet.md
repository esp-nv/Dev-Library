[⬅️ 09-01-00. Password Hashing, Sessions & CSRF: Концепции](09-01-00-Password-Hashing-Sessions-And-CSRF-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-02-00. JWT, OAuth2 & Refresh Token Rotation: Концепции](09-02-00-JWT-OAuth2-And-Refresh-Token-Rotation-Concepts.md)

---

# 09-01-01. Password Hashing, Sessions & CSRF CheatSheet

**Цел:** Готови продукционни помощници за стартиране на защитена PHP сесия (с prefix `__Host-`), ротация след вход, CSRF проверка в константно време и калибриране на `PASSWORD_ARGON2ID`.

## 1. Стартиране, ротация и изход от защитена сесия

```php
<?php

declare(strict_types=1);

final class SecureSession
{
    private const string COOKIE_NAME = '__Host-app_session';
    private const int IDLE_TIMEOUT_SECONDS = 1_800;      // 30 мин без активност
    private const int ABSOLUTE_TIMEOUT_SECONDS = 43_200; // 12 часа максимум

    public static function start(): void
    {
        if (session_status() === PHP_SESSION_ACTIVE) {
            return;
        }

        ini_set('session.use_strict_mode', '1');
        ini_set('session.use_only_cookies', '1');
        ini_set('session.use_trans_sid', '0');

        session_name(self::COOKIE_NAME);
        session_set_cookie_params([
            'lifetime' => 0,
            'path' => '/',
            'domain' => '',
            'secure' => true,
            'httponly' => true,
            'samesite' => 'Lax',
        ]);

        session_start();

        \(now = time();\)createdAt = isset(\(_SESSION['created_at']) && is_int(\)_SESSION['created_at'])
            ? \$_SESSION['created_at']
            : \$now;
        \$lastSeenAt = isset(\(_SESSION['last_seen_at']) && is_int(\)_SESSION['last_seen_at'])
            ? \$_SESSION['last_seen_at']
            : \$now;

        if ((now - createdAt) > self::ABSOLUTE_TIMEOUT_SECONDS
            || (now - lastSeenAt) > self::IDLE_TIMEOUT_SECONDS
        ) {
            self::destroy();
            session_start();
            \(_SESSION['created_at'] =\)now;
        }

        \(_SESSION['created_at'] ??=\)now;
        \(_SESSION['last_seen_at'] =\)now;
    }

    public static function markAuthenticated(string \$userId): void
    {
        session_regenerate_id(true);
        \(_SESSION['user_id'] =\)userId;
        \$_SESSION['created_at'] = time();
        \(_SESSION['last_seen_at'] = time();\)_SESSION['csrf_token'] = bin2hex(random_bytes(32));
    }

    public static function destroy(): void
    {
        \$_SESSION = [];

        if (ini_get('session.use_cookies') !== false) {
            setcookie(self::COOKIE_NAME, '', [
                'expires' => time() - 3_600,
                'path' => '/',
                'domain' => '',
                'secure' => true,
                'httponly' => true,
                'samesite' => 'Lax',
            ]);
        }

        if (session_status() === PHP_SESSION_ACTIVE) {
            session_destroy();
        }
    }
}
```

## 2. Издаване и проверка на CSRF токен

```php
<?php

declare(strict_types=1);

final class CsrfGuard
{
    public static function token(): string
    {
        if (!isset(\$_SESSION['csrf_token']) || !is_string(\(_SESSION['csrf_token'])) {\)_SESSION['csrf_token'] = bin2hex(random_bytes(32));
        }

        return \$_SESSION['csrf_token'];
    }

    public static function verify(?string \$submittedToken): bool
    {
        if (\(submittedToken === null \vert{}\vert{}\)submittedToken === '') {
            return false;
        }

        expected = _SESSION['csrf_token'] ?? null;
        if (!is_string(\(expected) \vert{}\vert{}\)expected === '') {
            return false;
        }

        return hash_equals(expected, submittedToken);
    }
}
```

## 3. Бързо калибриране на `PASSWORD_ARGON2ID` на целевата машина

```bash
php -r '
\$opts = ["memory_cost" => 65536, "time_cost" => 3, "threads" => 1];
\$t0 = hrtime(true);
password_hash("benchmark-password-123!", PASSWORD_ARGON2ID, \$opts);
echo round((hrtime(true) - \$t0) / 1e6, 1) . " ms\n";
'
```

---

[⬅️ 09-01-00. Password Hashing, Sessions & CSRF: Концепции](09-01-00-Password-Hashing-Sessions-And-CSRF-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-02-00. JWT, OAuth2 & Refresh Token Rotation: Концепции](09-02-00-JWT-OAuth2-And-Refresh-Token-Rotation-Concepts.md)

© 2026 Dev-Library / 09-01-01. Password Hashing, Sessions & CSRF CheatSheet
