[⬅️ Предишна](03-00-Intro-To-Databases-And-PDO.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-01-01-PDO-Connections-DSN-And-Options-CheatSheet.md)

---

# 🐘 03-01-00. PDO Connections, DSN, Attributes & Timeouts — Теория & Капани

**Резюме:** Как да конфигурирате сигурни и предвидими връзки в **PHP 8.3+** чрез **DSN (Data Source Name)** за **PostgreSQL**, **MySQL / MariaDB** и **SQLite**, кои PDO атрибути са задължителни в продукция, как работят таймаутите и защо постоянните връзки (`PDO::ATTR_PERSISTENT`) изискват повишено внимание.

---

## 1. Структура на DSN по драйвери

Всяка СУБД използва собствен формат на DSN низа след префикса `<driver>:`:

| Драйвер | Примерен DSN | Ключов параметър за коректност |
| :--- | :--- | :--- |
| **PostgreSQL (`pdo_pgsql`)** | `pgsql:host=db;port=5432;dbname=app;sslmode=require;connect_timeout=5` | `sslmode=require` (или `verify-full`) и `connect_timeout` в секунди |
| **MySQL / MariaDB (`pdo_mysql`)** | `mysql:host=db;port=3306;dbname=app;charset=utf8mb4` | Задължително `utf8mb4` (не `utf8`, който в MySQL е 3-байтов и реже емоджита и редки символи) |
| **SQLite (`pdo_sqlite`)** | `sqlite:/var/data/app.sqlite` или `sqlite::memory:` | Включване на `PRAGMA foreign_keys = ON;` и `PRAGMA busy_timeout = 5000;` след свързване |

Практически детайл: подавайте потребителското име и паролата като отделни аргументи на `new \PDO($dsn, $user, $password, $options)`, а не вградени в DSN низа, и маркирайте паролата с `#[SensitiveParameter]` (PHP 8.2+), за да не изтече в stack trace при неуспешно свързване.

---

## 2. Продукционни атрибути на `PDO`

1. **`PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION`:** Всяка SQL или мрежова грешка хвърля `\PDOException` с SQLSTATE код (`$e->getCode()` и `$e->errorInfo`).
2. **`PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC`:** Избягва двойното индексиране (`FETCH_BOTH`) и спестява памет при всеки прочетен ред.
3. **`PDO::ATTR_EMULATE_PREPARES => false`:** Принуждава драйвера да ползва сървърни prepared statements и да връща нативни PHP типове (`int`, `float`, `bool`, `null`), когато драйверът го поддържа.
4. **`PDO::ATTR_TIMEOUT => 5`:** Ограничава времето за изчакване при свързване (при PostgreSQL е добре да се зададе и `connect_timeout=5` директно в DSN). За ограничаване на бавни SQL заявки задайте сървърен таймаут на ниво сесия (напр. `SET statement_timeout = '5000ms'` в PostgreSQL).

---

## 3. Чести капани при свързване

* **`PDO::ATTR_PERSISTENT => true` без почистване на състояние:** Постоянните връзки се преизползват между отделни HTTP заявки в един PHP-FPM worker. Ако предишна заявка е оставила отворена транзакция, временна таблица или променен `SET search_path` / `time_zone`, следващата заявка наследява „мръсното“ състояние. В продукция ползвайте външен connection pooler (**PgBouncer** за PostgreSQL, **ProxySQL** за MySQL) вместо `ATTR_PERSISTENT`.
* **Забравени външни ключове в SQLite:** Дори таблицата да има `REFERENCES users(id)`, SQLite **не** проверява `FOREIGN KEY` ограниченията по подразбиране за нова връзка, докато не изпълните `PRAGMA foreign_keys = ON;`.
* **Отваряне на връзка при зареждане на DI контейнера:** Създавайте `\PDO` мързеливо (при първа реална заявка), за да не блокирате healthcheck ендпойнти и кеширани отговори при кратък мрежов срив.

---

[⬅️ Предишна](03-00-Intro-To-Databases-And-PDO.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-01-01-PDO-Connections-DSN-And-Options-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
