[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 03-01. Docker Volumes & Networks — Syntax](03-01-Syntax-Volumes-And-Networks.md) | [➡️ Следваща: 04-01. Docker Compose — Syntax](04-01-Syntax-Docker-Compose.md)

---

# 🐳 04-00. Docker Compose — Мулти-Контейнерни Приложения (Теория)

> **Резюме:** Когато приложението ви се състои от няколко части (например **ASP.NET Core API**, **PostgreSQL** база данни и **Redis** кеш), писането на дълги `docker run` команди на ръка става трудно и податливо на грешки. **Docker Compose** ви позволява да опишете цялата архитектура в един четим файл — **`docker-compose.yml`** — и да я стартирате или спрете с една-единствена команда (`docker compose up -d`).

---

## 1. Какво Прави Docker Compose Автоматично? (Схема)

Когато изпълните **`docker compose up -d`** в папка с файл `docker-compose.yml`, Docker прави 4 неща вместо вас:

```text
                        [ docker-compose.yml ]
                                  │
        ┌─────────────────────────┼─────────────────────────┐
        ▼                         ▼                         ▼
1. Създава изолирана       2. Създава посочените     3. Компилира и стартира
   мрежа (Network)            томове (Volumes)          всички услуги (Services)
   "shop_default"             "pg_data"                 в правилния ред:
                                                           [db] ──► [redis] ──► [api]
```

* **Вграден DNS по име на услугата:** Всяка услуга (`service`) в `docker-compose.yml` автоматично получава име в мрежата. Ако услугата на базата се казва `db`, вашето API се свързва към нея с `Host=db`.
* **Без нужда от `version:` ред:** В модерния Docker Compose (v2+) вече **не** се пише `version: '3.8'` най-отгоре в файла — започва се директно със секцията `services:`.

---

## 2. Четирите Основни Секции на `docker-compose.yml`

| Секция | Какво описва? | Примери |
| :--- | :--- | :--- |
| **`services:`** | Списъкът с всички контейнери (услуги), които съставляват системата | `api`, `db`, `redis`, `rabbitmq` |
| **`volumes:`** | Декларира постоянните томове на диска, които оцеляват при рестарт | `pg_data:` |
| **`networks:`** | *(По избор)* Дефинира собствени изолирани мрежи (напр. `frontend-net` и `backend-net`) | `shop-network:` |
| **`.env` файл** | Скрит файл до `docker-compose.yml`, в който държите пароли, без да ги качвате в Git | `POSTGRES_PASSWORD=Secret123` |

---

## 3. Скритият Капан на `depends_on` и Как го Решава `healthcheck`

Много начинаещи пишат `depends_on: - db`, мислейки, че API-то ще изчака PostgreSQL да е напълно готов да приема заявки.

```text
❌ БЕЗ Healthcheck:
   [db] стартира процеса (0.1 сек) ──► [api] тръгва веднага ──► ГРЕШКА! Postgres още инициализира таблиците!

✅ С Healthcheck (condition: service_healthy):
   [db] стартира ──► тества се с "pg_isready" на всеки 5 сек ──► [Healthy ✅] ──► Едва сега [api] стартира!
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 03-01. Docker Volumes & Networks — Syntax](03-01-Syntax-Volumes-And-Networks.md) | [➡️ Следваща: 04-01. Docker Compose — Syntax](04-01-Syntax-Docker-Compose.md)

© 2026 Dev-Library / 🐳 Docker и Контейнеризация
