[🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ 12-01-00. Модулен монолит, DI и архитектурни тестове](12-01-00-Modular-Monolith-DI-And-Arch-Tests.md)

---

# 🐘 Module 12 — Capstone Production Reference Architecture (`OrderFlow`)

**Цел:** Цялостна референтна продукционна архитектура на платформата `OrderFlow` (PHP 8.3+, PostgreSQL 16+, Redis 7.4, Nginx, Docker Compose, GitHub Actions), обединяваща принципите и шаблоните от `Module 01` до `Module 11`.

## 🧭 Конвенция на файловете
* **`XX-XX-00`** — теория (принципи, блок-схеми, компромиси и архитектурни решения).
* **`XX-XX-01`** — синтаксис (готови шаблони, код, конфигурации и оперативни команди).
* **`12-96`–`12-99`** — бюджет на латентността, сборен справочник, чести грешки и System Design разбор.

---

## 1. Съдържание на модула

| Файл | Тип | Тема |
| :--- | :--- | :--- |
| [12-01-00. Модулен монолит, DI и архитектурни тестове](12-01-00-Modular-Monolith-DI-And-Arch-Tests.md) | Теория (`00`) | Граници на контекстите (`Ordering`, `Billing`, `Catalog`), собственост върху таблици и Composition Root |
| [12-01-01. Модулен монолит, DI и архитектурни тестове CheatSheet](12-01-01-Modular-Monolith-DI-And-Arch-Tests-CheatSheet.md) | Синтаксис (`01`) | `composer.json` PSR-4, публични контракти (`Contracts/`), `config/container.php` и PHPUnit архитектурен тест |
| [12-02-00. Пълен вертикален срез (`POST /api/v1/orders`)](12-02-00-Vertical-Slice-Create-Order.md) | Теория (`00`) | `PlaceOrderCommand`, `PlaceOrderHandler`, `PlaceOrderController`, идемпотентност, Outbox и `traceparent` |
| [12-02-01. Вертикален срез `POST /api/v1/orders` CheatSheet](12-02-01-Vertical-Slice-Create-Order-CheatSheet.md) | Синтаксис (`01`) | SQL шаблони за RLS, `idempotency_keys` и `outbox_events`, PHP проверка с `hash_equals` и `curl` тест |
| [12-03-00. Продукционна топология и изолация](12-03-00-Production-Topology-And-Compose.md) | Теория (`00`) | Мрежови зони (`edge` / `internal`), разделяне на `app` и `outbox-relay`, бюджет на таймаутите и `SIGTERM` |
| [12-03-01. Продукционна топология CheatSheet](12-03-01-Production-Topology-CheatSheet.md) | Синтаксис (`01`) | `compose.prod.yaml`, Nginx FastCGI конфигурация, PHP-FPM pool и `docker compose` команди |
| [12-04-00. CI/CD pipeline и Expand–Contract](12-04-00-CICD-Pipeline-And-Expand-Contract.md) | Теория (`00`) | Фуния на CI проверките, multi-stage образ и петте фази на миграции без прекъсване |
| [12-05-00. Production Readiness, SLI/SLO и runbook-и](12-05-00-Production-Readiness-SLO-And-Runbook.md) | Теория (`00`) | SLI/SLO, бюджет на грешките, известяване по симптоми и стабилизация при инцидент |
| [12-05-01. Production Readiness и Runbook CheatSheet](12-05-01-Production-Readiness-And-Runbook-CheatSheet.md) | Синтаксис (`01`) | Prometheus alert правила, диагностични SQL заявки, JSON лог шаблон и CLI команди за rollback |
| [12-96. Цялостен бюджет на латентността по слоеве](12-96-Performance-And-Optimizations.md) | Оптимизации | Разпределение `Edge -> PHP -> Redis -> PostgreSQL`, OPcache, Lua rate limit и RLS `InitPlan` |
| [12-97. Финален сборен справочник на поредицата](12-97-Category-Cheat-Sheet.md) | Справочник | Карта на инвариантите за `Module 01`–`Module 12` и златни шаблони за PHP 8.3+ и PostgreSQL 16+ |
| [12-98. Типични грешки при сглобяване и бързи корекции](12-98-Common-Errors-And-Fixes.md) | Диагностика | Изтичане на `app.tenant_id`, грешен обхват на `Idempotency-Key`, singleton състояние и обратни таймаути |
| [12-99. System Design въпроси и инцидентен разбор](12-99-Interview-QA-Traps-And-Debugging.md) | Разбор | Senior/Staff архитектурни въпроси, капани и стъпков анализ на post-release инцидент |

> **Бележка:** Файл `12-04-01` не е включен в текущата версия на модула, затова преходът от `12-04-00` води към `12-05-00`.

---

## 2. Базови експлоатационни параметри на `OrderFlow`

| Параметър | Приета стойност |
| :--- | :--- |
| **Таймаути (отвън навътре)** | Nginx `fastcgi_read_timeout 15s` -> PHP-FPM `request_terminate_timeout = 10s` -> PostgreSQL `statement_timeout = 5000` (`idle_in_transaction_session_timeout = 10000`) |
| **SLO за `POST /api/v1/orders` (30 дни)** | Наличност `>= 99.95%`, `p99 <= 250 ms` (`warning > 350 ms`, `page > 500 ms`) |
| **SLO за `outbox_events`** | Най-старо непубликувано събитие `<= 5 s` (`warning > 15 s`, `page > 30 s`) |
| **Фонов worker `outbox-relay`** | `--batch=200`, `--sleep-ms=250`, `--max-runtime=300`, `stop_grace_period: 30s` |

---

[🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [➡️ 12-01-00. Модулен монолит, DI и архитектурни тестове](12-01-00-Modular-Monolith-DI-And-Arch-Tests.md)

© 2026 Dev-Library / Module 12 — Capstone Production Reference Architecture (`OrderFlow`)
