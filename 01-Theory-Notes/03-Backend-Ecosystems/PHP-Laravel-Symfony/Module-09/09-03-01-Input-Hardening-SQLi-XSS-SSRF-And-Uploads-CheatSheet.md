[⬅️ 09-03-00. Input Hardening, SQLi, XSS, SSRF & File Uploads: Концепции](09-03-00-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-04-00. Multi-Stage Docker, PHP-FPM & Secrets Management: Концепции](09-04-00-Multi-Stage-Docker-PHP-FPM-And-Secrets-Concepts.md)

---

# 09-03-01. Input Hardening, SQLi, XSS, SSRF & File Uploads CheatSheet

**Цел:** Готови продукционни класове за безопасно динамично сортиране в SQL, SSRF-устойчив HTTP POST чрез cURL с фиксиран IP адрес и валидиране/запис на качени файлове извън `public/`.

## 1. Allowlist за динамичен `ORDER BY` (без SQL injection)

```php
<?php

declare(strict_types=1);

final class OrderSortClause
{
    public static function resolve(string sortKey, string direction): string
    {
        column = match (sortKey) {
            'created_at' => 'o.created_at',
            'total_cents' => 'o.total_cents',
            'status' => 'o.status',
            default => throw new \InvalidArgumentException('Невалидно поле за сортиране.'),
        };

        dir = match (strtoupper(direction)) {
            'ASC' => 'ASC',
            'DESC' => 'DESC',
            default => throw new \InvalidArgumentException('Невалидна посока на сортиране.'),
        };

        return column . ' ' . dir;
    }
}
```

## 2. SSRF-устойчив HTTPS клиент с фиксиране на резолвания IP (`CURLOPT_RESOLVE`)

```php
<?php

declare(strict_types=1);

final class SafeWebhookSender
{
    public function sendJson(string \$url, string jsonPayload, int timeoutSeconds = 5): int
    {
        \(parts = parse_url(\)url);
        if (
            !is_array(\$parts)
            || (\$parts['scheme'] ?? '') !== 'https'
            || isset(\$parts['user'])
            || isset(\$parts['pass'])
        ) {
            throw new \InvalidArgumentException('Разрешен е само чист HTTPS URL.');
        }

        host = parts['host'] ?? '';
        port = parts['port'] ?? 443;
        if (\(host === '' \vert{}\vert{}\)port !== 443) {
            throw new \InvalidArgumentException('Невалиден хост или порт.');
        }

        \(records = dns_get_record(\)host, DNS_A | DNS_AAAA);
        if (\(records === false \vert{}\vert{}\)records === []) {
            throw new \RuntimeException('Хостът не може да бъде резолван.');
        }

        \$pinnedIp = null;
        foreach (\$records as \(record) {\)ip = \(record['ip'] ?? \)record['ipv6'] ?? null;
            if (!is_string(\$ip)) {
                continue;
            }

            \(validPublic = filter_var(\)ip,
                FILTER_VALIDATE_IP,
                FILTER_FLAG_NO_PRIV_RANGE | FILTER_FLAG_NO_RES_RANGE,
            );

            if (\$validPublic === false) {
                throw new \RuntimeException('Блокиран достъп до непубличен IP диапазон.');
            }

            pinnedIp ??= validPublic;
        }

        if (\$pinnedIp === null) {
            throw new \RuntimeException('Липсва валиден публичен IP адрес.');
        }

        \(formattedIp = str_contains(\)pinnedIp, ':') ? '[' . \(pinnedIp . ']' :\)pinnedIp;
        \(ch = curl_init(\)url);
        if (\$ch === false) {
            throw new \RuntimeException('Неуспешна инициализация на cURL.');
        }

        try {
            curl_setopt_array(\$ch, [
                CURLOPT_POST => true,
                CURLOPT_POSTFIELDS => \$jsonPayload,
                CURLOPT_HTTPHEADER => ['Content-Type: application/json'],
                CURLOPT_RETURNTRANSFER => true,
                CURLOPT_FOLLOWLOCATION => false,
                CURLOPT_CONNECTTIMEOUT => 3,
                CURLOPT_TIMEOUT => \$timeoutSeconds,
                CURLOPT_PROTOCOLS => CURLPROTO_HTTPS,
                CURLOPT_RESOLVE => [sprintf('%s:%d:%s', \$host, port, formattedIp)],
            ]);

            curl_exec(\$ch);
            \(errno = curl_errno(\)ch);
            if (\$errno !== 0) {
                throw new \RuntimeException('Грешка при изпращане на webhook: ' . curl_error(\$ch));
            }

            return (int) curl_getinfo(\$ch, CURLINFO_RESPONSE_CODE);
        } finally {
            curl_close(\$ch);
        }
    }
}
```

## 3. Безопасно валидиране и запис на качен файл извън web root

```php
<?php

declare(strict_types=1);

final readonly class SafeFileUploader
{
    /** @var array<string, string> */
    private const array ALLOWED_MIME_TO_EXT = [
        'application/pdf' => 'pdf',
        'image/jpeg' => 'jpg',
        'image/png' => 'png',
        'image/webp' => 'webp',
    ];

    public function __construct(
        private string \$privateStorageDir,
        private int \$maxBytes = 5_242_880, // 5 MiB
    ) {}

    /** @param array{error: int, size: int, tmp_name: string} \$uploadedFile */
    public function store(array \$uploadedFile): string
    {
        if (\$uploadedFile['error'] !== UPLOAD_ERR_OK) {
            throw new \RuntimeException('Неуспешно качване на файла.');
        }

        if (\$uploadedFile['size'] <= 0 || \(uploadedFile['size'] >\)this->maxBytes) {
            throw new \InvalidArgumentException('Невалиден размер на файла.');
        }

        if (!is_uploaded_file(\$uploadedFile['tmp_name'])) {
            throw new \RuntimeException('Невалиден временен файл.');
        }

        \(finfo = new \finfo(FILEINFO_MIME_TYPE);\)detectedMime = finfo->file(uploadedFile['tmp_name']);
        \(extension = is_string(\)detectedMime)
            ? (self::ALLOWED_MIME_TO_EXT[\$detectedMime] ?? null)
            : null;

        if (\$extension === null) {
            throw new \InvalidArgumentException('Неразрешен формат на файла.');
        }

        \(storedFilename = bin2hex(random_bytes(16)) . '.' .\)extension;
        \$destination = rtrim(this->privateStorageDir, '/') . '/' . storedFilename;

        if (!move_uploaded_file(\(uploadedFile['tmp_name'],\)destination)) {
            throw new \RuntimeException('Неуспешен запис в частното хранилище.');
        }

        chmod(\$destination, 0640);

        return \$storedFilename;
    }
}
```

---

[⬅️ 09-03-00. Input Hardening, SQLi, XSS, SSRF & File Uploads: Концепции](09-03-00-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-04-00. Multi-Stage Docker, PHP-FPM & Secrets Management: Концепции](09-04-00-Multi-Stage-Docker-PHP-FPM-And-Secrets-Concepts.md)

© 2026 Dev-Library / 09-03-01. Input Hardening, SQLi, XSS, SSRF & File Uploads CheatSheet
