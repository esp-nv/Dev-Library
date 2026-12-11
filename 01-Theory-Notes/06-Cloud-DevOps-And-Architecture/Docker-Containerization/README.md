[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Docker и Контейнеризация](00-Intro-Docker-And-Containers.md)

---

# 🐳 Docker и Контейнеризация (`Docker-Containerization/`)

> **Резюме на модула:** Пълно ръководство за пакетиране, изолиране и стартиране на софтуерни приложения с **Docker**. Разглежда разликата между виртуални машини и контейнери, изграждането на леки и сигурни **Multi-stage `Dockerfile`** за **ASP.NET Core** и **Node.js**, постоянни данни чрез **Volumes**, вътрешни мрежи (**Networks**) и оркестрация на локална среда с **Docker Compose**.

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Какво е Docker? Контейнери срещу Виртуални Машини](00-Intro-Docker-And-Containers.md)** — Край на проблема *„На моя компютър работи!“*, как работят Image, Container и споделеното Linux ядро.

### Лекции (Теория + Подробно Коментиран Синтаксис)
1. **Docker Архитектура, Images, Layers & Основни Команди**
   * [01-00. Теория: Registry, Images, Layers & Container Lifecycle](01-00-Docker-Images-And-Layers.md)
   * [01-01. Синтаксис: Ежедневни Docker CLI Команди с Обяснения](01-01-Syntax-Docker-CLI-Commands.md)
2. **Писане на Професионален `Dockerfile` & Multi-Stage Builds**
   * [02-00. Теория: Как се Строи Image, Кеширане на Слоеве & `.dockerignore`](02-00-Dockerfile-And-Multi-Stage-Builds.md)
   * [02-01. Синтаксис: Multi-Stage `Dockerfile` за ASP.NET Core & Next.js/Angular](02-01-Syntax-Dockerfile-Examples.md)
3. **Docker Volumes (Постоянни Данни) & Docker Networks (Мрежи)**
   * [03-00. Теория: Защо Контейнерите са Временни & Как Пазим Базите Данни](03-00-Docker-Volumes-And-Networks.md)
   * [03-01. Синтаксис: Named Volumes, Bind Mounts & Bridge Networks](03-01-Syntax-Volumes-And-Networks.md)
4. **Docker Compose — Мулти-Контейнерни Приложения**
   * [04-00. Теория: Свързване на Web API + PostgreSQL + Redis + RabbitMQ](04-00-Docker-Compose-Architecture.md)
   * [04-01. Синтаксис: Пълен `docker-compose.yml` Шаблон с Healthchecks](04-01-Syntax-Docker-Compose.md)

### Инженерни Справочници (96–99)
* **[96. Сигурност & Оптимизация на Docker Images (Non-Root, Distroless & Slim)](96-Docker-Security-And-Image-Optimization.md)** — Намаляване на размера от 1 GB на 80 MB и защита на контейнера.
* **[97. Docker & Docker Compose Cheat Sheet](97-Category-Cheat-Sheet.md)** — Бърз справочник за CLI команди, почистване на диск и дебъгване.
* **[98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)** — `port is already allocated`, `localhost` капанът вътре в контейнер и изгубени данни.
* **[99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)** — Въпроси за DevOps и Backend интервюта.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Docker и Контейнеризация](00-Intro-Docker-And-Containers.md)

© 2026 Dev-Library / 🐳 Docker и Контейнеризация
