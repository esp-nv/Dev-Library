[⬅️ 09-05-00. Zero-Downtime Migrations & Rollout: Концепции](09-05-00-Zero-Downtime-Migrations-And-Rollout-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-96. PHP Security Hardening, Auth & Deployment Оптимизации](09-96-Performance-And-Optimizations.md)

---

# 09-05-01. Zero-Downtime Migrations & Rollout CheatSheet

**Цел:** Готови SQL шаблони за неблокиращи миграции в **PostgreSQL**, партиден keyset backfill скрипт на PHP и lifecycle настройки за плавно спиране при rollout.

## 1. Неблокиращи SQL стъпки с `lock_timeout`

```sql
-- Стъпка 1 (Expand): добавяне на nullable колона с кратък lock_timeout
SET lock_timeout = '3s';
SET statement_timeout = '30s';

ALTER TABLE orders
    ADD COLUMN customer_email_normalized TEXT NULL;

-- Стъпка 2 (извън транзакция!): индекс без блокиране на INSERT/UPDATE
CREATE INDEX CONCURRENTLY idx_orders_customer_email_normalized
    ON orders (customer_email_normalized);

-- Стъпка 3 (след backfill): валидация без ACCESS EXCLUSIVE сканиране
ALTER TABLE orders
    ADD CONSTRAINT chk_orders_customer_email_not_null
    CHECK (customer_email_normalized IS NOT NULL) NOT VALID;

ALTER TABLE orders
    VALIDATE CONSTRAINT chk_orders_customer_email_not_null;
```

## 2. Идемпотентен партиден Backfill по keyset курсор

```php
<?php

declare(strict_types=1);

function backfillNormalizedEmails(\PDO pdo, int batchSize = 1_000): int
{
    \$lastId = 0;
    \$updatedTotal = 0;

    select = pdo->prepare(
        'SELECT id, customer_email
         FROM orders
         WHERE id > :last_id AND customer_email_normalized IS NULL
         ORDER BY id ASC
         LIMIT :limit'
    );

    update = pdo->prepare(
        'UPDATE orders
         SET customer_email_normalized = :normalized
         WHERE id = :id AND customer_email_normalized IS NULL'
    );

    while (true) {
        \$select->bindValue(':last_id', \(lastId, \PDO::PARAM_INT);\)select->bindValue(':limit', \(batchSize, \PDO::PARAM_INT);\)select->execute();

        /** @var list<array{id: int|string, customer_email: string}> \$rows */
        rows = select->fetchAll(\PDO::FETCH_ASSOC);
        if (\$rows === []) {
            break;
        }

        \$pdo->beginTransaction();
        try {
            foreach (rows as row) {
                id = (int) row['id'];
                \(normalized = mb_strtolower(trim(\)row['customer_email']), 'UTF-8');

                \$update->execute([
                    ':id' => \$id,
                    ':normalized' => \$normalized,
                ]);

                lastId = id;
                \$updatedTotal++;
            }

            \$pdo->commit();
        } catch (\Throwable \$e) {
            if (\(pdo->inTransaction()) {\)pdo->rollBack();
            }

            throw \$e;
        }

        usleep(25_000); // 25 ms пауза за щадене на I/O и репликацията
    }

    return \$updatedTotal;
}
```

## 3. Kubernetes Deployment фрагмент за rollout без `502`

```yaml
spec:
  strategy:
    type: RollingUpdate
    rollingUpdate:
      maxUnavailable: 0
      maxSurge: 1
  template:
    spec:
      terminationGracePeriodSeconds: 45
      containers:
        - name: php-fpm
          image: https://example.com
          lifecycle:
            preStop:
              exec:
                command: ["/bin/sh", "-c", "sleep 5"]
          readinessProbe:
            httpGet:
              path: /health/ready
              port: 8080
            periodSeconds: 5
            timeoutSeconds: 2
          livenessProbe:
            httpGet:
              path: /health/live
              port: 8080
            periodSeconds: 10
            timeoutSeconds: 1
```

---

[⬅️ 09-05-00. Zero-Downtime Migrations & Rollout: Концепции](09-05-00-Zero-Downtime-Migrations-And-Rollout-Concepts.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-96. PHP Security Hardening, Auth & Deployment Оптимизации](09-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / 09-05-01. Zero-Downtime Migrations & Rollout CheatSheet
