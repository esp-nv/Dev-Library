[⬅️ 09-03-01. Input Hardening, SQLi, XSS, SSRF & File Uploads CheatSheet](09-03-01-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-04-01. Multi-Stage Docker, PHP-FPM & Secrets Management CheatSheet](09-04-01-Multi-Stage-Docker-PHP-FPM-And-Secrets-CheatSheet.md)

---

# 09-04-00. Multi-Stage Docker, PHP-FPM & Secrets Management: Концепции

**Цел:** Изграждане на лек, възпроизводим и защитен продукционен контейнер за **PHP 8.3 FPM** — без компилатори, dev пакети и вградени тайни, с правилно оразмерен пул от worker-и и плавно спиране при deploy.

## 1. Разделение на слоевете в Multi-Stage build

```text
Stage 1 (ext-builder):   инсталира C headers, компилира pdo_pgsql, intl, redis, opcache
Stage 2 (vendor-build):  composer install --no-dev --prefer-dist + classmap-authoritative
Stage 3 (runtime):       чист php:8.3-fpm-alpine + само готовите .so модули, src/, config/ и vendor/
                         работи като app (UID 10001), read-only rootfs + tmpfs за /tmp и var/
```

## 2. Оразмеряване на PHP-FPM пула (`pm = static` срещу `dynamic`)

| Параметър | Как се смята | Какво предотвратява |
| :--- | :--- | :--- |
| **`pm.max_children`** | `(Лимит RAM на контейнера - 256 MiB резерв) / среден RSS на 1 worker` | OOMKill под пиково натоварване |
| **`pm.max_requests`** | `500` – `1000` | Бавно натрупване на памет от C разширения |
| **`request_terminate_timeout`** | `30s` (малко над HTTP таймаута на приложението) | Зависнали worker-и при бавен външен сокет |
| **`process_control_timeout`** | `30s` | Прекъснати заявки по средата на изпълнение при `SIGQUIT` |

## 3. Управление на тайни в продукция
* **Никога в Git, `Dockerfile` `ENV`/`ARG` или build слоеве:** Всичко подадено като `ARG` или копирано в междинен слой остава четимо в метаданните или историята на образа.
* **Runtime инжектиране чрез файлове (`*_FILE`) или secret store:** Монтирането на тайна като read-only файл (напр. `/run/secrets/db_password`) избягва изтичането ѝ при дъмп на променливите на средата (`/proc/self/environ`).

---

[⬅️ 09-03-01. Input Hardening, SQLi, XSS, SSRF & File Uploads CheatSheet](09-03-01-Input-Hardening-SQLi-XSS-SSRF-And-Uploads-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-04-01. Multi-Stage Docker, PHP-FPM & Secrets Management CheatSheet](09-04-01-Multi-Stage-Docker-PHP-FPM-And-Secrets-CheatSheet.md)

© 2026 Dev-Library / 09-04-00. Multi-Stage Docker, PHP-FPM & Secrets Management: Концепции
