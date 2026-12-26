[⬅️ Module 08: Observability, Caching & Performance Profiling](../Module-08/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ Module 10](../Module-10/README.md)

---

# 🐘 Module 09: Security Hardening, Auth & Deployment

**Цел:** Изграждане на защитена **PHP 8.3+** услуга от край до край — сигурно съхранение на пароли и сесии, краткоживеещи токени с ротация, защита на HTTP границите, минимални контейнерни образи и внедряване без прекъсване (*zero-downtime rollout*).

## 🧭 Карта на файловете

| Код | Файл | Фокус |
| :--- | :--- | :--- |
| **09-00** | [09-00. Module 09 Overview](09-00-Security-Hardening-Auth-And-Deployment-Overview.md) | Слоеве на защита и базови принципи за сигурно внедряване |
| **09-01** | [09-01-00 Концепции](09-01-00-Password-Hashing-Sessions-And-CSRF-Concepts.md) · [09-01-01 CheatSheet](09-01-01-Password-Hashing-Sessions-And-CSRF-CheatSheet.md) | `PASSWORD_ARGON2ID`, `__Host-` сесии и двуслойна CSRF защита |
| **09-02** | [09-02-00 Концепции](09-02-00-JWT-OAuth2-And-Refresh-Token-Rotation-Concepts.md) · [09-02-01 CheatSheet](09-02-01-JWT-OAuth2-And-Refresh-Token-Rotation-CheatSheet.md) | Access JWT (`kid`), PKCE (`S256`) и refresh token rotation с reuse detection |
| **09-03** | [09-03-00 Концепции](09-03-00-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-Concepts.md) · [09-03-01 CheatSheet](09-03-01-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-CheatSheet.md) | Allowlist за `ORDER BY`, XSS кодиране, SSRF с `CURLOPT_RESOLVE` и file uploads |
| **09-04** | [09-04-00 Концепции](09-04-00-Multi-Stage-Docker-PHP-FPM-And-Secrets-Concepts.md) · [09-04-01 CheatSheet](09-04-01-Multi-Stage-Docker-PHP-FPM-And-Secrets-CheatSheet.md) | Multi-stage Dockerfile (`UID 10001`), PHP-FPM пул и `*_FILE` тайни |
| **09-05** | [09-05-00 Концепции](09-05-00-Zero-Downtime-Migrations-And-Rollout-Concepts.md) · [09-05-01 CheatSheet](09-05-01-Zero-Downtime-Migrations-And-Rollout-CheatSheet.md) | Expand–Contract, неблокиращ PostgreSQL DDL, keyset backfill и `preStop` |
| **09-96** | [09-96. Performance & Optimizations](09-96-Performance-And-Optimizations.md) | Калибриран Argon2id, кратки токени, multi-stage образи и Expand–Contract |
| **09-97** | [09-97. Category Cheat Sheet](09-97-Category-Cheat-Sheet.md) | Защитни HTTP заглавки, HMAC webhook проверка и SSRF филтър |
| **09-98** | [09-98. Common Errors & Fixes](09-98-Common-Errors-And-Fixes.md) | BOLA/IDOR, JWT `alg`/`aud`/`iss`, опасни качвания и `502` при deploy |
| **09-99** | [09-99. Interview Q&A & Debugging](09-99-Interview-QA-Traps-And-Debugging.md) | Senior въпроси, скрити капани и одит команди преди release |

## Препоръчителен ред на четене
1. Започни с [09-00](09-00-Security-Hardening-Auth-And-Deployment-Overview.md) за картата на защитните слоеве.
2. Покрий автентикацията и входните граници (`09-01` до `09-03`), след това пакетирането и внедряването (`09-04` и `09-05`).
3. Преди всеки продукционен release мини през проверките в [09-97](09-97-Category-Cheat-Sheet.md) и [09-98](09-98-Common-Errors-And-Fixes.md).

---

[⬅️ Module 08: Observability, Caching & Performance Profiling](../Module-08/README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ Module 10](../Module-10/README.md)

© 2026 Dev-Library / Module 09: Security Hardening, Auth & Deployment
