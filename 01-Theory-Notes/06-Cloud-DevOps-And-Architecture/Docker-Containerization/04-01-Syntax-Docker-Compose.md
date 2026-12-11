[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 04-00. Docker Compose Архитектура](04-00-Docker-Compose-Architecture.md) | [➡️ Следваща: 94. Етапи на разработка и чеклист](94-Development-Stages-And-Checklist.md)

---

# 🐳 04-01. Docker Compose — Syntax (`docker-compose.yml`)

> **Резюме:** Пълен, готов за директно копиране **`docker-compose.yml`** файл за **ASP.NET Core Web API + PostgreSQL + Redis**, придружен от **`.env`** файл за пароли и ежедневните `docker compose` команди.

---

## 1. Файл `.env` (Пароли и Настройки Извън Кода)

Създайте файл с име **`.env`** в същата папка до `docker-compose.yml` *(и задължително го добавете в `.gitignore`!)*:

```env
# Файл: .env
POSTGRES_USER=admin
POSTGRES_PASSWORD=SuperSecretPassword123!
POSTGRES_DB=ShopDb
API_PORT=5000
```

---

## 2. Пълен Шаблон `docker-compose.yml` с Коментари

```yaml
# Файл: docker-compose.yml
# Всички услуги по-долу автоматично влизат в една обща изолирана Docker мрежа!

services:
  # ============================================================================
  # 1. БАЗА ДАННИ (PostgreSQL)
  # ============================================================================
  db:
    image: postgres:17-alpine
    container_name: shop-postgres
    restart: unless-stopped  # Рестартира контейнера автоматично при срив или рестарт на компютъра
    environment:
      # Взима стойностите директно от файла .env
      POSTGRES_USER: \${POSTGRES_USER}
      POSTGRES_PASSWORD: \${POSTGRES_PASSWORD}
      POSTGRES_DB: \${POSTGRES_DB}
    ports:
      # Отваряме порт 5432 към вашия компютър, за да се свързвате с DBeaver / pgAdmin
      - "5432:5432"
    volumes:
      # Свързваме постоянния том 'pg_data' с папката на базата вътре в контейнера
      - pg_data:/var/lib/postgresql/data
    healthcheck:
      # Команда, с която Docker проверява дали базата реално приема заявки
      test: ["CMD-SHELL", "pg_isready -U \({POSTGRES_USER} -d\){POSTGRES_DB}"]
      interval: 5s
      timeout: 5s
      retries: 5

  # ============================================================================
  # 2. КЕШ СЪРВЪР (Redis)
  # ============================================================================
  redis:
    image: redis:7-alpine
    container_name: shop-redis
    restart: unless-stopped
    ports:
      - "6379:6379"
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 5s
      timeout: 3s
      retries: 5

  # ============================================================================
  # 3. НАШЕТО ПРИЛОЖЕНИЕ (ASP.NET Core Web API)
  # ============================================================================
  api:
    build:
      context: .               # Търси кода в текущата папка
      dockerfile: Dockerfile   # Използва нашия Multi-stage Dockerfile
    container_name: shop-api
    restart: unless-stopped
    ports:
      # Външен порт от .env (5000) -> Вътрешен порт на .NET 8/9 контейнера (8080)
      - "\${API_PORT}:8080"
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      # ВАЖНО: За Host пишем 'db' и 'redis' — точните имена на услугите по-горе!
      ConnectionStrings__DefaultConnection: "Host=db;Port=5432;Database=\${POSTGRES_DB};Username=\({POSTGRES_USER};Password=\){POSTGRES_PASSWORD}"
      ConnectionStrings__Redis: "redis:6379"
    depends_on:
      # API-то ще изчака базата и Redis да преминат healthcheck-а успешно!
      db:
        condition: service_healthy
      redis:
        condition: service_healthy

# ==============================================================================
# ПОСТОЯННИ ТОМОВЕ (Съхраняват данните на диска извън контейнерите)
# ==============================================================================
volumes:
  pg_data:
```

---

## 3. Ежедневни Команди за Docker Compose

```bash
# 1. Компилира образите (ако има промени в кода) и стартира ВСИЧКИ услуги във фонов режим
docker compose up -d --build

# 2. Проверка на статуса и healthcheck състоянието на всички услуги в проекта
docker compose ps

# 3. Следене на логовете само на конкретна услуга (напр. 'api') в реално време
docker compose logs -f api

# 4. Спиране и премахване на контейнерите и мрежата (ЗАПАЗВА данните в pg_data!)
docker compose down

# 5. Пълно изтриване — спира контейнерите И изтрива томовете с данни (-v)
# (Използвайте само когато искате да започнете с напълно чиста база данни!)
docker compose down -v
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 04-00. Docker Compose Архитектура](04-00-Docker-Compose-Architecture.md) | [➡️ Следваща: 94. Етапи на разработка и чеклист](94-Development-Stages-And-Checklist.md)

© 2026 Dev-Library / 🐳 Docker и Контейнеризация
