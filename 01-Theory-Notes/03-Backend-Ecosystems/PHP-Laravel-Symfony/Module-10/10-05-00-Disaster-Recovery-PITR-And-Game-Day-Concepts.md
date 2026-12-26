[⬅️ 10-04-01. API Versioning & Backward Compatibility CheatSheet](10-04-01-API-Versioning-And-Backward-Compatibility-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-05-01. Disaster Recovery, PITR & Game-Day Testing CheatSheet](10-05-01-Disaster-Recovery-PITR-And-Game-Day-CheatSheet.md)

---

# 10-05-00. Disaster Recovery, PITR & Game-Day Testing: Концепции

**Цел:** Превръщане на бекъпите в доказана способност за възстановяване с измерими **RPO** (*Recovery Point Objective*) и **RTO** (*Recovery Time Objective*) чрез **PostgreSQL PITR** (*Point-in-Time Recovery*) и регулярни *game-day* учения.

## 1. RPO срещу RTO по време на инцидент

```text
Последен архивиран WAL     Момент на авария (14:00)        Възстановена услуга (14:25)
─────────●───────────────────────────✖───────────────────────────────●─────────►
         │◄────── RPO (напр. 1 мин) ─►│◄────── RTO (напр. 25 мин) ──►│
         максимална загуба на данни     време до пълно възстановяване
```

## 2. Защо логическият `pg_dump` не е достатъчен сам

| Механизъм | Какво покрива | Ограничение |
| :--- | :--- | :--- |
| **Физически base backup + непрекъснат WAL архив (pgBackRest / WAL-G)** | Връщане до точна секунда преди грешен `DELETE` или повреда | Изисква отделно криптирано хранилище извън основния регион |
| **Логически `pg_dump`** | Преносим експорт на схема или отделна таблица | Голям RPO (часове) и бавно възстановяване при големи бази |

## 3. Принципът на непроверения бекъп
* Бекъп, който не е възстановяван в изолирана среда, не е гаранция.
* Автоматизираната седмична проверка вдига временен PostgreSQL контейнер, възстановява последния base backup + WAL до зададен timestamp, проверява броя записи в ключовите таблици и записва реално измерените RPO и RTO.

---

[⬅️ 10-04-01. API Versioning & Backward Compatibility CheatSheet](10-04-01-API-Versioning-And-Backward-Compatibility-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-05-01. Disaster Recovery, PITR & Game-Day Testing CheatSheet](10-05-01-Disaster-Recovery-PITR-And-Game-Day-CheatSheet.md)

© 2026 Dev-Library / 10-05-00. Disaster Recovery, PITR & Game-Day Testing: Концепции
