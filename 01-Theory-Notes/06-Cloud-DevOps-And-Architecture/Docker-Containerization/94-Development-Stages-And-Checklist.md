[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 04-01. Docker Compose — Syntax](04-01-Syntax-Docker-Compose.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

---

# ✅ 94. Етапи на Разработка и Чеклист за Докеризация (Step-by-Step)

> **Резюме:** Практически наръчник стъпка по стъпка: в какъв точен ред да контейнеризирате нов или съществуващ проект от първия ред код до качването му в облака, придружен от финален одит чеклист.

---

## 1. Шестте Етапа на Докеризация на Приложение

### Етап 1: Подготовка на Кода за Контейнери (12-Factor App)
1. **Премахнете твърдо зададени настройки (Hardcoded URLs / Passwords):** Всички Connection Strings, API ключове и портове трябва да могат да се презаписват чрез **Environment Variables** (в ASP.NET Core `ConnectionStrings__DefaultConnection` автоматично презаписва `appsettings.json`).
2. **Добавете Health Check Endpoint:** Създайте лек ендпойнт (напр. `GET /health`), който връща `200 OK`, за да могат Docker и Kubernetes да проверяват дали приложението е живо.

### Етап 2: Изолация на Ненужните Файлове (`.dockerignore`)
1. Създайте файл `.dockerignore` в корена на проекта.
2. Задължително изключете: `bin/`, `obj/`, `node_modules/`, `.git/`, `.vs/`, `.env` и локалните бази данни (`*.db`, `*.sqlite`).

### Етап 3: Писане на Оптимизиран `Dockerfile`
1. Използвайте **Multi-Stage Build** (`build` етап със SDK $\rightarrow$ `final` етап само с Runtime).
2. Подредете инструкциите от най-рядко променяните към най-често променяните (`COPY *.csproj` + `RUN dotnet restore` **преди** `COPY . .`).
3. Стартирайте процеса като **non-root потребител** (`USER app`).

### Етап 4: Локален Тест на Единичния Образ
1. Компилирайте образа: `docker build -t myapp:dev .`
2. Проверете размера му с `docker images` (целете се под **150 MB** за .NET API и под **40 MB** за статичен фронтенд).
3. Тествайте го самостоятелно с `docker run --rm -p 5000:8080 myapp:dev`.

### Етап 5: Свързване на Цялата Среда с `docker-compose.yml`
1. Опишете приложението заедно с неговите зависимости (`db`, `redis`, `rabbitmq`).
2. Добавете **Named Volume** за базата данни (`pg_data:/var/lib/postgresql/data`).
3. Добавете **`healthcheck`** на базата данни и **`condition: service_healthy`** в `depends_on` на API-то.
4. Извадете всички пароли в `.env` файл (добавен в `.gitignore`).

### Етап 6: Публикуване в Container Registry (CI/CD)
1. Тагнете образа с версия и Git commit hash: `docker tag myapp:dev ghcr.io/user/myapp:1.0.0`.
2. Качете го в регистъра (`docker push`), откъдето сървърът или Kubernetes ще го изтеглят.

---

## 2. Финален Чеклист Преди Push

- [ ] Има ли файл `.dockerignore` и изключва ли `.env`, `.git`, `bin/`, `obj/`, `node_modules/`?
- [ ] Използва ли `Dockerfile` **Multi-Stage Build** (без SDK в крайния образ)?
- [ ] Фиксирани ли са версиите на базовите образи (напр. `postgres:17-alpine`, а не `:latest`)?
- [ ] Работи ли контейнерът с потребител без администраторски права (`USER app` / `USER node`)?
- [ ] Използва ли базата данни **Named Volume**, за да не изчезнат данните при `docker compose down`?
- [ ] Връзките между контейнерите ползват ли **името на услугата** (напр. `Host=db`), вместо `localhost`?

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 04-01. Docker Compose — Syntax](04-01-Syntax-Docker-Compose.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

© 2026 Dev-Library / 🐳 Docker и Контейнеризация
