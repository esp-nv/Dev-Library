[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 96. Сигурност & Оптимизация на Docker Images](96-Docker-Security-And-Image-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 📋 97. Docker & Docker Compose — Cheat Sheet

> **Резюме:** Бърз справочник с най-използваните команди за ежедневна работа, диагностика и почистване на дисково пространство.

---

## 1. Контейнери и Образи (Docker CLI)

| Задача | Команда |
| :--- | :--- |
| Изграждане на образ от текущата папка | `docker build -t myapp:1.0 .` |
| Стартиране във фонов режим с порт | `docker run -d -p 5000:8080 --name api myapp:1.0` |
| Списък на работещите контейнери | `docker ps` |
| Списък на ВСИЧКИ контейнери (и спрените) | `docker ps -a` |
| Преглед на логовете в реално време | `docker logs -f api` |
| Влизане с терминал вътре в контейнера | `docker exec -it api sh` *(или `bash`)* |
| Преглед на натоварването (CPU / RAM) на живо | `docker stats` |
| Спиране / Изтриване на контейнер | `docker stop api` / `docker rm -f api` |

---

## 2. Docker Compose (Мулти-Контейнерни Среди)

| Задача | Команда |
| :--- | :--- |
| Стартиране на всичко на заден план + Build | `docker compose up -d --build` |
| Проверка на състоянието на услугите | `docker compose ps` |
| Логове само на една конкретна услуга | `docker compose logs -f db` |
| Рестартиране само на една услуга | `docker compose restart api` |
| Спиране и премахване (пази Volumes) | `docker compose down` |
| Спиране и изтриване на ВСИЧКО (+ данните) | `docker compose down -v` |

---

## 3. Почистване на Дисково Пространство

```bash
# Показва колко място заемат образите, контейнерите и кешът
docker system df

# Изтрива спрени контейнери, неизползвани мрежи и "висящи" (dangling) образи без таг
docker system prune

# Агресивно почистване на ВСИЧКИ неизползвани образи и build кеш (освобождава гигабайти!)
docker system prune -a
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐳 Docker и Контейнеризация](README.md) | [⬅️ Предишна: 96. Сигурност & Оптимизация на Docker Images](96-Docker-Security-And-Image-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / 🐳 Docker и Контейнеризация
