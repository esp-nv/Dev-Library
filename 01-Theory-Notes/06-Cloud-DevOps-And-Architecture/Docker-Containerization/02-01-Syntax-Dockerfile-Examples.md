[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 02-00. Писане на Dockerfile & Multi-Stage Builds](02-00-Dockerfile-And-Multi-Stage-Builds.md) | [➡️ Следваща: 03-00. Docker Volumes & Networks](03-00-Docker-Volumes-And-Networks.md)

---

# 🐳 02-01. Multi-Stage `Dockerfile` за ASP.NET Core & Node.js — Syntax

> **Резюме:** Готови за използване, подробно коментирани `Dockerfile` шаблони за **ASP.NET Core Web API** и **Frontend (Next.js / Angular / React)**, заедно с командите за компилиране (`docker build`) и стартиране.

---

## 1. Multi-Stage `Dockerfile` за ASP.NET Core Web API

Поставете този файл директно в основната папка на вашия проект (до `MyShop.WebApi.csproj`):

```dockerfile
# ==============================================================================
# ЕТАП 1: BUILD (Стая за компилиране — съдържа пълния .NET SDK)
# ==============================================================================
FROM https://microsoft.com AS build

# Създаваме и влизаме в работна папка /src вътре в контейнера
WORKDIR /src

# Копираме САМО .csproj файла първо (за да използваме кеша за NuGet пакетите!)
COPY ["MyShop.WebApi.csproj", "./"]

# Изтегляме всички NuGet пакети
RUN dotnet restore "MyShop.WebApi.csproj"

# Сега копираме всички останали файлове с програмен код (.cs, appsettings.json и др.)
COPY . .

# Компилираме и публикуваме приложението в папка /app/publish в Release режим
RUN dotnet publish "MyShop.WebApi.csproj" -c Release -o /app/publish /p:UseAppHost=false


# ==============================================================================
# ЕТАП 2: RUNTIME (Краен олекотен контейнер — съдържа САМО .NET Runtime)
# ==============================================================================
FROM https://microsoft.com AS final

# Задаваме работна папка /app в крайния контейнер
WORKDIR /app

# От .NET 8/9 насам стандартният порт вътре в контейнера е 8080 (не 80!)
EXPOSE 8080

# Копираме ЕДИНСТВЕНО готовите компилирани файлове от Етап 1 (build)
COPY --from=build /app/publish .

# Повишаваме сигурността: стартираме приложението с вградения потребител 'app' (без root права)
USER app

# Командата, която стартира нашето API при пускане на контейнера
ENTRYPOINT ["dotnet", "MyShop.WebApi.dll"]
```

### Как да го компилирате и пуснете в терминала?
```bash
# 1. Компилиране на образа (флагът -t задава име и таг, а точката '.' накрая казва: търси Dockerfile тук)
docker build -t myshop-api:1.0 .

# 2. Стартиране на контейнер от нашия нов образ (свързваме външен порт 5000 с вътрешен 8080)
docker run -d -p 5000:8080 --name api-container myshop-api:1.0

# Вече можете да отворите http://localhost:5000/swagger в браузъра!
```

---

## 2. Multi-Stage `Dockerfile` за Frontend (Angular / React / Vue + Nginx)

При фронтенд проектите **Node.js** ви трябва само за да компилира TypeScript/SCSS в статични HTML, CSS и JS файлове. След това не ни трябва тежък Node сървър — сервираме файловете светкавично с **Nginx** (само ~25 MB образ!):

```dockerfile
# ==============================================================================
# ЕТАП 1: BUILD (Компилиране на фронтенда с Node.js)
# ==============================================================================
FROM node:22-alpine AS build

WORKDIR /app

# Копираме първо package.json и package-lock.json за кеширане на node_modules
COPY package*.json ./

# Инсталираме зависимостите (npm ci е по-бързо и строго от npm install за Docker)
RUN npm ci

# Копираме останалия фронтенд код и компилираме за продукция
COPY . .
RUN npm run build


# ==============================================================================
# ЕТАП 2: SERVE (Сервиране на статичните файлове през лек Nginx сървър)
# ==============================================================================
FROM nginx:alpine AS final

# Копираме готовия компилиран сайт от папка dist/ (за Angular/Vite) в папката на Nginx
COPY --from=build /app/dist /usr/share/nginx/html

# Nginx слуша на порт 80 по подразбиране
EXPOSE 80

# Стартираме Nginx на преден план, за да не затвори Docker контейнера
CMD ["nginx", "-g", "daemon off;"]
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 02-00. Писане на Dockerfile & Multi-Stage Builds](02-00-Dockerfile-And-Multi-Stage-Builds.md) | [➡️ Следваща: 03-00. Docker Volumes & Networks](03-00-Docker-Volumes-And-Networks.md)

© 2026 Dev-Library / 🐳 Docker и Контейнеризация
