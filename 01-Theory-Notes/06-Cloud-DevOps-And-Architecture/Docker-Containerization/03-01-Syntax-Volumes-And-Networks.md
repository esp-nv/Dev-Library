[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 03-00. Docker Volumes & Networks](03-00-Docker-Volumes-And-Networks.md) | [➡️ Следваща: 04-00. Docker Compose Архитектура](04-00-Docker-Compose-Architecture.md)

---

# 🐳 03-01. Docker Volumes & Networks — Syntax

> **Резюме:** Практически команди за създаване на постоянни томове (**Volumes**) и изолирани мрежи (**Networks**), с които свързваме **ASP.NET Core API** и **PostgreSQL** без загуба на данни.

---

## 1. Работа с Docker Volumes (Запазване на Базата Данни)

```bash
# 1. Създаване на именуван том (Named Volume) на вашия диск
docker volume create pg_shop_data

# 2. Преглед на всички създадени томове
docker volume ls

# 3. Стартиране на PostgreSQL с прикачен Volume (-v ИмеНаТом:ПапкаВКонтейнера)
# Забележка: /var/lib/postgresql/data е стандартната папка, където Postgres пази таблиците си
docker run -d \
  --name dev-postgres \
  -v pg_shop_data:/var/lib/postgresql/data \
  -e POSTGRES_USER=admin \
  -e POSTGRES_PASSWORD=SecretPassword123 \
  -e POSTGRES_DB=ShopDb \
  postgres:17-alpine

# 4. Тест за устойчивост: Изтриваме контейнера на базата данни!
docker rm -f dev-postgres

# 5. Стартираме НОВ контейнер със СЪЩИЯ volume 'pg_shop_data':
# Всички ваши таблици и записи се появяват непокътнати!
docker run -d \
  --name dev-postgres-new \
  -v pg_shop_data:/var/lib/postgresql/data \
  -e POSTGRES_USER=admin \
  -e POSTGRES_PASSWORD=SecretPassword123 \
  postgres:17-alpine
```

### Кога ползваме Bind Mount (`-v /път/на/компютъра:/път/в/контейнера`)?
```bash
# Подаваме локален конфигурационен файл nginx.conf от текущата папка (\$(pwd))
# Флагът ':ro' (Read-Only) забранява на контейнера да променя вашия файл
docker run -d \
  --name custom-nginx \
  -p 8080:80 \
  -v \$(pwd)/nginx.conf:/etc/nginx/nginx.conf:ro \
  nginx:alpine
```

---

## 2. Работа с Docker Networks (Свързване на API и База Данни)

```bash
# 1. Създаване на собствена изолирана мрежа за нашия проект
docker network create shop-network

# 2. Преглед на наличните мрежи
docker network ls

# 3. Стартираме базата данни ВЪТРЕ в мрежата (--network shop-network)
# Забележете: не слагаме '-p 5432:5432', защото базата е достъпна само вътрешно за API-то!
docker run -d \
  --name dev-postgres \
  --network shop-network \
  -v pg_shop_data:/var/lib/postgresql/data \
  -e POSTGRES_USER=admin \
  -e POSTGRES_PASSWORD=SecretPassword123 \
  -e POSTGRES_DB=ShopDb \
  postgres:17-alpine

# 4. Стартираме нашето ASP.NET Core API в СЪЩАТА мрежа 'shop-network'
# В Connection String-а подаваме 'Host=dev-postgres' (точното име на контейнера от стъпка 3!)
docker run -d \
  --name myshop-api \
  --network shop-network \
  -p 5000:8080 \
  -e ConnectionStrings__DefaultConnection="Host=dev-postgres;Port=5432;Database=ShopDb;Username=admin;Password=SecretPassword123" \
  myshop-api:1.0
```

---

## 3. Проверка и Почистване

```bash
# Проверка кои контейнери са включени в мрежата 'shop-network'
docker network inspect shop-network

# Изтриване на неизползвани томове (ВНИМАНИЕ: изтрива данните в тях!)
docker volume prune
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 03-00. Docker Volumes & Networks](03-00-Docker-Volumes-And-Networks.md) | [➡️ Следваща: 04-00. Docker Compose Архитектура](04-00-Docker-Compose-Architecture.md)

© 2026 Dev-Library / 🐳 Docker и Контейнеризация
