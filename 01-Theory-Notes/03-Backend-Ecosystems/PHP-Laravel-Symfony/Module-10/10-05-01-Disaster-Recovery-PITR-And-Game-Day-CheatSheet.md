[⬅️ 10-05-00. Disaster Recovery, PITR & Game-Day Testing: Концепции](10-05-00-Disaster-Recovery-PITR-And-Game-Day-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-96. High-Concurrency Runtimes & Resilience Оптимизации](10-96-Performance-And-Optimizations.md)

---

# 10-05-01. Disaster Recovery, PITR & Game-Day Testing CheatSheet

**Цел:** Готова конфигурация на **PostgreSQL** за непрекъснато WAL архивиране, команди за **PITR** възстановяване до точна секунда с **pgBackRest** и кратък CLI скрипт за проверка на консистентността след restore.

## 1. Минимални настройки в `postgresql.conf` за WAL архивиране

```ini
wal_level = replica
archive_mode = on
archive_command = 'pgbackrest --stanza=orders archive-push %p'
archive_timeout = 60s
```

## 2. PITR възстановяване до конкретен UTC момент с `pgBackRest`

```bash
# Проверка на наличните бекъпи и WAL обхвата
pgbackrest --stanza=orders info

# Възстановяване в изолирана директория до 13:59:30 UTC (преди инцидента)
pgbackrest --stanza=orders \
  --type=time \
  --target="2026-12-26 13:59:30+00" \
  --target-action=promote \
  --pg1-path=/var/lib/postgresql/restore-drill \
  restore
```

## 3. Автоматична пост-restore проверка на таблици и свежест на данните

```php
<?php

declare(strict_types=1);

/** @return array{orders_count: int, latest_order_at: string|null} */
function verifyRestoredDatabase(\PDO \$pdo): array
{
    row = pdo->query(
        'SELECT COUNT(*) AS orders_count, MAX(created_at)::text AS latest_order_at FROM orders'
    )->fetch(\PDO::FETCH_ASSOC);

    if (!is_array(\$row)) {
        throw new \RuntimeException('Неуспешно четене на контролната заявка след restore.');
    }

    count = (int) row['orders_count'];
    if (\$count <= 0) {
        throw new \RuntimeException('Възстановената таблица orders е празна.');
    }

    return [
        'orders_count' => \$count,
        'latest_order_at' => is_string(\(row['latest_order_at']) ?\)row['latest_order_at'] : null,
    ];
}
```

---

[⬅️ 10-05-00. Disaster Recovery, PITR & Game-Day Testing: Концепции](10-05-00-Disaster-Recovery-PITR-And-Game-Day-Concepts.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-96. High-Concurrency Runtimes & Resilience Оптимизации](10-96-Performance-And-Optimizations.md)

© 2026 Dev-Library / 10-05-01. Disaster Recovery, PITR & Game-Day Testing CheatSheet
