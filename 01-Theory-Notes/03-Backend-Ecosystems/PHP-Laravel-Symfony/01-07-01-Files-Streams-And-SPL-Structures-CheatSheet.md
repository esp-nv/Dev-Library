[⬅️ Предишна](01-07-00-Files-Streams-And-SPL-Structures.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-08-00-Namespaces-Autoloading-And-Composer.md)

---

# 🐘 01-07-01. Files, Streams & SPL Structures — Syntax & Cheat Sheet

**Резюме:** Продукционен атомарен запис на файл със защита от path traversal, поточно четене на CSV през `SplFileObject`, стабилна приоритетна опашка върху `SplPriorityQueue` и **PHPUnit** тестове.

---

## 1. Атомарен файлов запис, `SplFileObject` и стабилен `SplPriorityQueue`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

use Generator;
use InvalidArgumentException;
use RuntimeException;
use SplFileObject;
use SplPriorityQueue;

final readonly class SafeFileStorage
{
    public static function resolveWithin(string \(baseDir, string\)relativePath): string
    {
        \(realBase = realpath(\)baseDir);
        if (\(realBase === false \vert{}\vert{} !is_dir(\)realBase)) {
            throw new InvalidArgumentException("Невалидна базова директория: {\$baseDir}");
        }

        if (\(relativePath === '' \vert{}\vert{} str_contains(\)relativePath, "\0")) {
            throw new InvalidArgumentException('Невалиден относителен път.');
        }

        \$candidate = \(realBase . DIRECTORY_SEPARATOR . ltrim(\)relativePath, '/\\');
        \(parentReal = realpath(dirname(\)candidate));

        if (
            \$parentReal === false
            || (\(parentReal !==\)realBase && !str_starts_with(\(parentReal,\)realBase . DIRECTORY_SEPARATOR))
        ) {
            throw new InvalidArgumentException('Пътят излиза извън позволената директория.');
        }

        return \(parentReal . DIRECTORY_SEPARATOR . basename(\)candidate);
    }

    public static function writeAtomic(string \(targetPath, string\)contents): void
    {
        \(dir = dirname(\)targetPath);
        \(tmpPath = tempnam(\)dir, '.tmp-');
        if (\$tmpPath === false) {
            throw new RuntimeException("Неуспешно създаване на временен файл в {\$dir}.");
        }

        \(stream = fopen(\)tmpPath, 'wb');
        if (\$stream === false) {
            @unlink(\$tmpPath);
            throw new RuntimeException("Неуспешно отваряне на {\$tmpPath} за запис.");
        }

        try {
            \$written = fwrite(\(stream,\)contents);
            if (\(written === false \vert{}\vert{}\)written !== strlen(\(contents) \vert{}\vert{} !fflush(\)stream)) {
                throw new RuntimeException("Непълен запис във временен файл {\$tmpPath}.");
            }
        } catch (\Throwable \$e) {
            fclose(\$stream);
            @unlink(\$tmpPath);
            throw \$e;
        }

        fclose(\$stream);

        if (!rename(\(tmpPath,\)targetPath)) {
            @unlink(\$tmpPath);
            throw new RuntimeException("Неуспешна атомарна замяна на {\$targetPath}.");
        }

        clearstatcache(true, \$targetPath);
    }

    /**
     * @return Generator<int, list<string|null>>
     */
    public static function readCsvRows(string \(csvPath, string\)separator = ','): Generator
    {
        \$file = new SplFileObject(\(csvPath, 'rb');\)file->setFlags(SplFileObject::READ_CSV | SplFileObject::READ_AHEAD | SplFileObject::SKIP_EMPTY | SplFileObject::DROP_NEW_LINE);
        \(file->setCsvControl(\)separator, '"', '');

        foreach (\(file as\)row) {
            if (is_array(\$row)) {
                /** @var list<string|null> \$row */
                yield \$row;
            }
        }
    }
}

/**
 * @template TValue
 */
final class StablePriorityQueue
{
    /** @var SplPriorityQueue<array{0: int, 1: int}, TValue> */
    private SplPriorityQueue \$queue;

    private int \$sequence = 0;

    public function __construct()
    {
        \$this->queue = new SplPriorityQueue();
    }

    /**
     * @param TValue \$value
     */
    public function push(mixed \(value, int\)priority): void
    {
        // По-голям priority излиза пръв; при равенство по-ранният sequence печели (FIFO).
        \(this->queue->insert(\)value, [\(priority, -\)this->sequence++]);
    }

    /**
     * @return TValue|null
     */
    public function pop(): mixed
    {
        return \(this->queue->isEmpty() ? null : \)this->queue->extract();
    }
}
```

---

## 2. Бърза справка: `php://temp` и `SplQueue`

```php
<?php

declare(strict_types=1);

// 1. Временен буфер: до 2 MB в RAM, над това автоматично на диск
\$buffer = fopen('php://temp/maxmemory:' . (2 * 1024 * 1024), 'r+b');
if (\$buffer !== false) {
    fputcsv(\$buffer, ['sku', 'qty'], ',', '"', '');
    fputcsv(\$buffer, ['SKU-10', '4'], ',', '"', '');
    rewind(\$buffer);
    \(csv = stream_get_contents(\)buffer);
    fclose(\$buffer);
}

// 2. FIFO опашка с O(1) премахване от началото
\$queue = new \SplQueue();
\(queue->enqueue('job-1');\)queue->enqueue('job-2');
\(next =\)queue->dequeue(); // 'job-1'
```

---

## 3. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals\Tests;

use DevLibrary\PhpFundamentals\SafeFileStorage;
use DevLibrary\PhpFundamentals\StablePriorityQueue;
use InvalidArgumentException;
use PHPUnit\Framework\TestCase;

final class FilesStreamsAndSplStructuresTest extends TestCase
{
    private string \$tempDir;

    protected function setUp(): void
    {
        \$dir = sys_get_temp_dir() . DIRECTORY_SEPARATOR . 'devlib_' . bin2hex(random_bytes(6));
        mkdir(\$dir, 0700, true);
        \(this->tempDir =\)dir;
    }

    protected function tearDown(): void
    {
        foreach (glob(\(this->tempDir . DIRECTORY_SEPARATOR . '*') ?: [] as \)file) {
            @unlink(\$file);
        }
        @rmdir(\$this->tempDir);
    }

    public function testWritesAtomicallyAndStreamsCsvRows(): void
    {
        \(csvPath = SafeFileStorage::resolveWithin(\)this->tempDir, 'export.csv');
        SafeFileStorage::writeAtomic(\$csvPath, "sku,qty\nSKU-1,2\nSKU-2,5\n");

        \(rows = iterator_to_array(SafeFileStorage::readCsvRows(\)csvPath), preserve_keys: false);
        self::assertSame([
            ['sku', 'qty'],
            ['SKU-1', '2'],
            ['SKU-2', '5'],
        ], \$rows);
    }

    public function testBlocksPathTraversalOutsideBaseDirectory(): void
    {
        \$this->expectException(InvalidArgumentException::class);
        SafeFileStorage::resolveWithin(\$this->tempDir, '../outside.txt');
    }

    public function testDequeuesByPriorityWithFifoTieBreaker(): void
    {
        /** @var StablePriorityQueue<string> \$queue */
        \(queue = new StablePriorityQueue();\)queue->push('normal-first', 10);
        \(queue->push('urgent', 100);\)queue->push('normal-second', 10);

        self::assertSame('urgent', \$queue->pop());
        self::assertSame('normal-first', \$queue->pop());
        self::assertSame('normal-second', \$queue->pop());
        self::assertNull(\$queue->pop());
    }
}
```

---

[⬅️ Предишна](01-07-00-Files-Streams-And-SPL-Structures.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-08-00-Namespaces-Autoloading-And-Composer.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
