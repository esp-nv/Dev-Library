[⬅️ Module 08: Observability, Caching & Performance Profiling](../Module-08/README.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-01-00. Password Hashing, Sessions & CSRF: Концепции](09-01-00-Password-Hashing-Sessions-And-CSRF-Concepts.md)

---

# 09-00. Module 09 Overview: Security Hardening, Auth & Deployment

**Цел:** Изграждане на защитена **PHP 8.3+** услуга от край до край — сигурно съхранение на пароли и сесии, краткоживеещи токени с ротация, защита на HTTP границите, минимални контейнерни образи и внедряване без прекъсване (*zero-downtime rollout*).

## 🧭 Карта на модула

| Код | Тема | Какъв клас рискове покрива |
| :--- | :--- | :--- |
| **09-01** | **Password Hashing, Sessions & CSRF** | Разбиване на пароли, session fixation, XSS кражба на cookie и CSRF |
| **09-02** | **JWT, OAuth2 & Refresh Token Rotation** | Подправени токени, дълъг прозорец при кражба и повторна употреба |
| **09-03** | **Input Hardening, SQLi, XSS, SSRF & File Uploads** | Инжекции, достъп до вътрешна мрежа и опасни качени файлове |
| **09-04** | **Multi-Stage Docker, PHP-FPM & Secrets Management** | Тежки образи, `root` процеси и изтичане на тайни в git / image layers |
| **09-05** | **Zero-Downtime Migrations & Rollout** | Заключени таблици, счупени активни реплики и `502` при deploy |
| **09-96..99** | **Справочен блок** | Оптимизации, cheat sheet, каталог на грешките, интервю въпроси и debugging |

## Слоеве на защита по пътя на продукционната заявка

```text
HTTPS (TLS 1.3 + HSTS)
   │
   ▼
Reverse Proxy / Edge (rate limit, лимит на тялото, защитни заглавки)
   │
   ▼
PHP 8.3 Runtime (non-root, multi-stage образ, display_errors=Off, тайни от runtime env)
   │
   ▼
Auth & AuthZ (Argon2id / EdDSA JWT + проверка на собственост per-resource в WHERE)
   │
   ▼
PostgreSQL / Object Storage (prepared statements, Expand–Contract миграции)
```

## Базови принципи за сигурно внедряване
1. **Защита по подразбиране (Fail-Closed):** При липсващ ключ, невалиден подпис, неизвестен `kid` или неразпознат MIME тип заявката се отхвърля веднага.
2. **Минимални привилегии навсякъде:** Контейнерът работи като непривилегирован потребител, БД потребителят на приложението няма права за `DROP DATABASE`, а API ключът има само нужните scopes.
3. **Съвместимост между две съседни версии:** По време на rolling deploy старата и новата версия работят едновременно — и схемата на БД, и форматът на токените/кеша трябва да са съвместими и за двете.

---

[⬅️ Module 08: Observability, Caching & Performance Profiling](../Module-08/README.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-01-00. Password Hashing, Sessions & CSRF: Концепции](09-01-00-Password-Hashing-Sessions-And-CSRF-Concepts.md)

© 2026 Dev-Library / 09-00. Module 09 Overview: Security Hardening, Auth & Deployment
