[⬅️ 12-05-01. Production Readiness и Runbook CheatSheet](12-05-01-Production-Readiness-And-Runbook-CheatSheet.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-97. Финален сборен справочник на поредицата (Module 01–Module 12)](12-97-Category-Cheat-Sheet.md)

---

# 12-96. Цялостен бюджет на латентността по слоеве (`Edge -> PHP -> Redis -> PostgreSQL`)

**Цел:** Разпределение на целевия `p99` бюджет (`<= 250 ms` за `POST /api/v1/orders`) по слоеве, идентифициране на най-скъпите операции по пътя на заявката и конкретни настройки за ниска и предсказуема латентност в продукция.

## 🧭 Съдържание на темата
* [1. Разпределение на бюджета на латентността по слоеве](#1-разпределение-на-бюджета-на-латентността-по-слоеве)
* [2. Edge и PHP 8.3+ runtime оптимизации](#2-edge-и-php-83-runtime-оптимизации)
* [3. Redis: минимален брой round-trip-ове](#3-redis-минимален-брой-round-trip-ове)
* [4. PostgreSQL: RLS `InitPlan`, индекси и партидно вмъкване](#4-postgresql-rls-initplan-индекси-и-партидно-вмъкване)
* [5. Outbox relay: пропускателна способност без натоварване на таблицата](#5-outbox-relay-пропускателна-способност-без-натоварване-на-таблицата)

---

## 1. РАЗПРЕДЕЛЕНИЕ НА БЮДЖЕТА НА ЛАТЕНТНОСТТА ПО СЛОЕВЕ

```text
Общ SLO бюджет (p99): 250 ms
 ├── Edge / Nginx (TLS reuse, лимит на тялото, FastCGI) ......   8 ms
 ├── PHP 8.3+ (JWT проверка, валидация, JSON, DI) ............  17 ms
 ├── Redis (rate limit с 1 атомарна операция) ................   5 ms
 ├── PostgreSQL (BEGIN, set_config, idempotency, insert, COMMIT) 140 ms
 └── Мрежов шум и резерв за опашка на PHP-FPM ................  80 ms
```

| Слой | Целево `p50` | Целево `p99` | Основен източник на скокове |
| :--- | :--- | :--- | :--- |
| **Reverse Proxy (`nginx`)** | `1–2 ms` | `8 ms` | Ново TLS ръкостискане без keepalive |
| **PHP 8.3+ runtime** | `3–6 ms` | `17 ms` | Изключен OPcache или `validate_timestamps=1` |
| **Redis** | `< 1 ms` | `5 ms` | Няколко последователни команди вместо една |
| **PostgreSQL write транзакция** | `12–25 ms` | `140 ms` | Липсващ водещ `tenant_id` в индекс или изчакване на ключалка |
| **Резерв за опашка** | `2–5 ms` | `80 ms` | Недостатъчен брой PHP-FPM процеси при внезапен пик |

*   **Практическо правило:** Всяко добавено синхронно външно HTTP извикване вътре в `POST /api/v1/orders` изяжда целия резерв и прави `p99` зависим от чужда услуга. Всички вторични ефекти (фактуриране, имейли, проекции) минават през `outbox_events`.

---

## 2. EDGE И PHP 8.3+ RUNTIME ОПТИМИЗАЦИИ

При неизменяем Docker образ файловете в `/app` не се променят по време на работа, затова проверката на времената на файловете по диска се изключва напълно (`deploy/php/opcache.ini`):

```ini
opcache.enable=1
opcache.enable_cli=1
opcache.memory_consumption=256
opcache.interned_strings_buffer=32
opcache.max_accelerated_files=20000
opcache.validate_timestamps=0
opcache.save_comments=1
```

*   **Авторитетен classmap:** Изграждането на образа с `composer install --classmap-authoritative` елиминира `stat` системните извиквания за несъществуващи файлове при autoloading.
*   **Локална проверка на JWT:** Подписът на токена се проверява локално с кеширан публичен ключ (JWKS с TTL), без мрежова заявка към auth сървъра на всяко извикване.

---

## 3. REDIS: МИНИМАЛЕН БРОЙ ROUND-TRIP-ОВЕ

*   **Една операция вместо верига от `GET` + `INCR` + `EXPIRE`:** Броячът за rate limiting по `(tenant_id, route)` се изпълнява с кратък Lua скрипт, за да струва един мрежов round-trip и да няма race condition между увеличаването и задаването на TTL.
*   **Постоянна връзка (`pconnect`):** В PHP-FPM работниците повторното използване на TCP връзката към Redis спестява ново ръкостискане на всяка заявка.

---

## 4. POSTGRESQL: RLS `INITPLAN`, ИНДЕКСИ И ПАРТИДНО ВМЪКВАНЕ

*   **Ограждане на `current_setting` в подзаявка `(SELECT ...)`:** При директно извикване в RLS политиката планировчикът може да оценява функцията за всеки проверен ред. Подзаявката позволява еднократно изчисление (`InitPlan`) на заявка:

```sql
CREATE POLICY orders_tenant_policy ON orders
    USING (tenant_id = (SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid))
    WITH CHECK (tenant_id = (SELECT NULLIF(current_setting('app.tenant_id', true), '')::uuid));
```

*   **Водещ `tenant_id` във всеки работен индекс:** Заявките винаги са филтрирани по наемател чрез RLS, затова съставните индекси започват с `tenant_id` (например `(tenant_id, created_at DESC, id DESC)`).
*   **Един `INSERT` за всички редове на поръчката:** При поръчка с 20–50 позиции многоредовият `INSERT` (или `UNNEST`) намалява броя мрежови обръщения в транзакцията от десетки до едно и скъсява времето, през което се държи транзакцията отворена.
*   **Проверка на реалния план:**

```sql
EXPLAIN (ANALYZE, BUFFERS)
SELECT id, status, total_minor, created_at
FROM orders
WHERE tenant_id = '22222222-2222-4222-8222-222222222222'
ORDER BY created_at DESC, id DESC
LIMIT 25;
```

---

## 5. OUTBOX RELAY: ПРОПУСКАТЕЛНА СПОСОБНОСТ БЕЗ НАТОВАРВАНЕ НА ТАБЛИЦАТА

*   **Частичен индекс само върху непубликуваните редове:** След като `published_at` се попълни, редът изпада от индекса и размерът му остава малък независимо колко милиона исторически събития има в таблицата:

```sql
CREATE INDEX idx_outbox_unpublished
    ON outbox_events (occurred_at, event_id)
    WHERE published_at IS NULL;
```

*   **Партидно взимане и маркиране:** Relay worker-ът чете до `200` реда с `FOR UPDATE SKIP LOCKED`, публикува ги и обновява `published_at` с един `UPDATE ... WHERE event_id = ANY(:ids)` вместо 200 отделни заявки.
*   **Редовно почистване на стари данни:** Завършените редове в `idempotency_keys` (след `expires_at`) и старите публикувани записи в `outbox_events` се трият или архивират на малки партиди извън пиковите часове, за да се ограничи bloat-ът.

---

[⬅️ 12-05-01. Production Readiness и Runbook CheatSheet](12-05-01-Production-Readiness-And-Runbook-CheatSheet.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 12 — Capstone Production Reference Architecture](README.md) | [➡️ 12-97. Финален сборен справочник на поредицата (Module 01–Module 12)](12-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 12-96. Цялостен бюджет на латентността по слоеве (`Edge -> PHP -> Redis -> PostgreSQL`)
