[⬅️ 10-98. High-Concurrency Runtimes & Resilience Common Errors & Fixes](10-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md)

---

# 10-99. High-Concurrency Runtimes, API Gateways & Resilience Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Подготовка за Senior интервюта по високопроизводителни PHP runtime-и, устойчивост на разпределени извиквания и аварийно възстановяване, плюс бързи команди за проверка.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани](#2-скрити-капани)
* [3. Команди за диагностика и проверка](#3-команди-за-диагностика-и-проверка)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Кога преминаването от PHP-FPM към FrankenPHP или RoadRunner worker mode дава малка полза?“*
   * **Отговор:** Когато заявката прекарва 95% от времето в бавни SQL заявки или външни HTTP извиквания; worker mode пести главно времето за bootstrap и зареждане на DI контейнера, не I/O изчакването.

2. **Въпрос:** *„Защо Token Bucket е по-удобен за реални клиенти от стриктния Fixed Window?“*
   * **Отговор:** Позволява естествен кратък пик (напр. зареждане на страница с 8 паралелни API заявки), като същевременно ограничава средната скорост и не допуска двойно надвишаване на границата между две минути.

3. **Въпрос:** *„Каква е разликата между timeout и circuit breaker?“*
   * **Отговор:** Timeout ограничава колко дълго чака една конкретна заявка, докато circuit breaker следи историята от грешки и при преминат праг спира изобщо да изпраща нови заявки за определен cooldown период.

4. **Въпрос:** *„Защо в `HALF_OPEN` състоянието допускаш само една или малък брой пробни заявки?“*
   * **Отговор:** Ако пуснеш целия натрупан трафик едновременно в момента на изтичане на cooldown-а, току-що стартиралата услуга ще падне отново, преди да загрее кешовете и пуловете си.

5. **Въпрос:** *„Как безопасно премахваш поле от публичен REST API отговор?“*
   * **Отговор:** Не го триеш в същата версия: въвеждаш `v2` без полето, маркираш `v1` с `Deprecation` и `Sunset` заглавки, измерваш кои клиенти още викат `v1` и изключваш `v1` чак след миграцията им и изтичане на срока.

6. **Въпрос:** *„Какво определя реалния RPO при PostgreSQL PITR?“*
   * **Отговор:** Най-дългият интервал между успешното изпращане на два последователни WAL сегмента към външното хранилище (ограничен от `archive_timeout` плюс евентуално забавяне при качването).

---

## 2. СКРИТИ КАПАНИ

1. **Използване на `exit` или `die()` в контролер под worker mode:** Убива целия worker процес вместо просто да върне HTTP отговор.
2. **Липса на `max_requests` при C разширения с бавно нарастваща памет:** Дори чист PHP код без цикли може постепенно да увеличи RSS на процеса с времето.
3. **Доверяване на `X-Forwarded-For` без списък от доверени проксита:** Всеки клиент може да подправя заглавката и да заобикаля IP rate limiter-а.

---

## 3. КОМАНДИ ЗА ДИАГНОСТИКА И ПРОВЕРКА

```bash
# Проверка на активните ключове на rate limiter и circuit breaker в Redis (без KEYS *)
redis-cli --scan --pattern 'cb:*' | head -n 20

# Проверка на Deprecation / Sunset заглавките на стара API версия
curl -sI https://example.com | grep -iE "deprecation|sunset|link|ratelimit|retry-after"

# Проверка на състоянието на WAL архивирането в PostgreSQL
psql "\$DATABASE_URL" -c "SELECT archived_count, failed_count, last_archived_time, last_failed_time FROM pg_stat_archiver;"
```

---

[⬅️ 10-98. High-Concurrency Runtimes & Resilience Common Errors & Fixes](10-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md)

© 2026 Dev-Library / 10-99. High-Concurrency Runtimes & Resilience Interview Q&A, Скрити Капани & Debugging Techniques
