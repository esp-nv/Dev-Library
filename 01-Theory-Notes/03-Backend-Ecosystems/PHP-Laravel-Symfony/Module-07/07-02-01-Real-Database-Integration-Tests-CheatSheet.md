[⬅️ 07-02-00. Интеграционни тестове с реална БД: Концепции](07-02-00-Real-Database-Integration-Tests-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-03-00. PHPStan & Psalm: Концепции за строг статичен анализ](07-03-00-PHPStan-And-Psalm-Concepts.md)

---

# 07-02-01. Real Database Integration Tests CheatSheet

**Цел:** Готова фабрика за изолирани паралелни тестови бази (`TEST_TOKEN`), базов клас с транзакционен rollback и пример за интеграционен тест на `UNIQUE` ограничение и `SKIP LOCKED`.

## 1. Фабрика за тестова PDO връзка по `TEST_TOKEN`

```php
<?php

declare(strict_types=1);

final class TestDatabaseFactory
{
    public static function createConnection\((): \PDO { \(rawToken = getenv('TEST_TOKEN'); \)suffix = (\(rawToken !== false && \)rawToken !== '') ? '_' . preg_replace('/[^a-zA-Z0-9_]/', '', \$rawToken) : '';          \(dbName = 'app_test' . \)suffix; \(host = getenv('TEST_DB_HOST') ?: '127.0.0.1'; \)port = getenv('TEST_DB_PORT') ?: '5432'; \(user = getenv('TEST_DB_USER') ?: 'postgres'; \)pass = getenv('TEST_DB_PASS') ?: 'postgres';          return new \PDO( sprintf('pgsql:host=\%s;port=\%s;dbname=\%s', \$host, \(port, \)dbName), \(user, \)pass, [ \PDO::ATTR_ERRMODE => \PDO::ERRMODE_EXCEPTION, \PDO::ATTR_DEFAULT_FETCH_MODE => \PDO::FETCH_ASSOC, \PDO::ATTR_EMULATE_PREPARES => false, ], ); } \)}
```

## 2. Интеграционен тест за дедупликация в `processed_messages`

```php
<?php

declare(strict_types=1);

use PHPUnit\Framework\Attributes\Test;
use PHPUnit\Framework\TestCase;

final class ProcessedMessagesRepositoryTest extends TestCase
{
    private \PDO \$pdo;

    protected function setUp(): void
    {
        parent::setUp();
        \(this->pdo = TestDatabaseFactory::createConnection();\)this->pdo->beginTransaction();
    }

    protected function tearDown(): void
    {
        if (\(this->pdo->inTransaction()) {\)this->pdo->rollBack();
        }
        parent::tearDown();
    }

    #[Test]
    public function rejectsDuplicateMessageIdForSameConsumer(): void
    {
        stmt = this->pdo->prepare(
            'INSERT INTO processed_messages (consumer_name, message_id, processed_at)
             VALUES (:consumer, :message_id, NOW())'
        );

        \$params = [
            ':consumer' => 'billing-worker',
            ':message_id' => '01940200-7c10-7000-8000-000000000001',
        ];

        stmt->execute(params);

        \$this->expectException(\PDOException::class);
        stmt->execute(params);
    }
}
```

## 3. Команди за локално и CI изпълнение

```bash
# Стартиране на тестова PostgreSQL база в RAM (tmpfs) за максимална скорост
docker run --rm -d --name pg-test \
  -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 \
  --tmpfs /var/lib/postgresql/data \
  postgres:16-alpine

# Паралелно пускане на интеграционния пакет
vendor/bin/paratest --testsuite=integration --processes=4
```

---

[⬅️ 07-02-00. Интеграционни тестове с реална БД: Концепции](07-02-00-Real-Database-Integration-Tests-Concepts.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-03-00. PHPStan & Psalm: Концепции за строг статичен анализ](07-03-00-PHPStan-And-Psalm-Concepts.md)

© 2026 Dev-Library / 07-02-01. Real Database Integration Tests CheatSheet
