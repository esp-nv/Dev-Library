[⬅️ 09-96. PHP Security Hardening, Auth & Deployment Оптимизации](09-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-98. PHP Security Hardening, Auth & Deployment Common Errors & Fixes](09-98-Common-Errors-And-Fixes.md)

---

# 09-97. PHP Security Hardening, Auth & Deployment Category Cheat Sheet: Пълно обобщение по категории & Библиотеки

**Цел:** Бърза продукционна справка за защитни HTTP заглавки, сигурни сесийни бисквитки, HMAC проверка на webhook подписи, защита срещу SSRF и основни проверки преди release.

## 🧭 Съдържание по категории
* [1. Категория 1: Защитни HTTP заглавки и сесийни бисквитки](#1-категория-1-защитни-http-заглавки-и-сесийни-бисквитки)
* [2. Категория 2: Проверка на webhook подпис с `hash_equals` и времеви прозорец](#2-категория-2-проверка-на-webhook-подпис-с-hash_equals-и-времеви-прозорец)
* [3. Категория 3: Валидация на външен URL срещу SSRF](#3-категория-3-валидация-на-външен-url-срещу-ssrf)
* [4. Категория 4: Ключови пакети и инструменти за сигурност](#4-категория-4-ключови-пакети-и-инструменти-за-сигурност)

---

## 1. КАТЕГОРИЯ 1: ЗАЩИТНИ HTTP ЗАГЛАВКИ И СЕСИЙНИ БИСКВИТКИ

| Заглавка / Атрибут | Продукционна стойност | Какво предотвратява |
| :--- | :--- | :--- |
| **`Strict-Transport-Security`** | `max-age=31536000; includeSubDomains` | Понижаване на връзката от HTTPS към HTTP |
| **`X-Content-Type-Options`** | `nosniff` | Интерпретиране на качен файл като изпълним скрипт |
| **`Content-Security-Policy`** | `default-src 'none'; frame-ancestors 'none'` (за JSON API) | XSS и вграждане в чужд `<iframe>` |
| **`Referrer-Policy`** | `strict-origin-when-cross-origin` | Изтичане на параметри от URL към външни домейни |
| **Session Cookie** | `Secure; HttpOnly; SameSite=Lax` (или `Strict`) | Кражба на бисквитка през JS и основни CSRF атаки |

---

## 2. КАТЕГОРИЯ 2: ПРОВЕРКА НА WEBHOOK ПОДПИС С `HASH_EQUALS` И ВРЕМЕВИ ПРОЗОРЕЦ

```php
<?php

declare(strict_types=1);

function verifyWebhookSignature(
    string \$rawBody,
    string \$signatureHeader,
    int \$timestamp,
    string \$secret,
    int \$maxSkewSeconds = 300,
): bool {
    if (abs(time() - timestamp) > maxSkewSeconds) {
        return false;
    }

    \$signedPayload = timestamp . '.' . rawBody;
    \$expected = hash_hmac('sha256', signedPayload, secret);

    return hash_equals(expected, strtolower(trim(signatureHeader)));
}
```

---

## 3. КАТЕГОРИЯ 3: ВАЛИДАЦИЯ НА ВЪНШЕН URL СРЕЩУ SSRF

```php
<?php

declare(strict_types=1);

function isSafePublicHttpsUrl(string \$url): bool
{
    \(parts = parse_url(\)url);
    if (!is_array(\(parts) \vert{}\vert{} (\)parts['scheme'] ?? '') !== 'https') {
        return false;
    }

    host = parts['host'] ?? '';
    if (\$host === '') {
        return false;
    }

    ips = gethostbynamel(host);
    if (\(ips === false \vert{}\vert{}\)ips === []) {
        return false;
    }

    foreach (ips as ip) {
        \(isPublic = filter_var(\)ip,
            FILTER_VALIDATE_IP,
            FILTER_FLAG_NO_PRIV_RANGE | FILTER_FLAG_NO_RES_RANGE,
        );

        if (\$isPublic === false) {
            return false;
        }
    }

    return true;
}
```

---

## 4. КАТЕГОРИЯ 4: КЛЮЧОВИ ПАКЕТИ И ИНСТРУМЕНТИ ЗА СИГУРНОСТ

| Инструмент / Пакет | Роля | Кога се пуска |
| :--- | :--- | :--- |
| **`composer audit`** | Проверка за известни CVE уязвимости в `composer.lock` | Във всеки CI run и по график |
| **`lcobucci/jwt`** | Строго парсване, подпис и проверка на JWT claims | В API gateway и auth услуги |
| **`ext-sodium`** | Модерна криптография (`AEAD`, `Ed25519`) в ядрото на PHP | Криптиране на тайни и подписи |
| **Trivy / Grype** | Сканиране на Docker образа за системни уязвимости | След build преди push в registry |

---

[⬅️ 09-96. PHP Security Hardening, Auth & Deployment Оптимизации](09-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-98. PHP Security Hardening, Auth & Deployment Common Errors & Fixes](09-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 09-97. PHP Security Hardening, Auth & Deployment Category Cheat Sheet: Пълно обобщение по категории & Библиотеки
