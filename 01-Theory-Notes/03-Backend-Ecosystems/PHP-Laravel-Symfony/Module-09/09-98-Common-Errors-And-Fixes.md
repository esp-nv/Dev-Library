[⬅️ 09-97. PHP Security Hardening, Auth & Deployment Category Cheat Sheet](09-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-99. PHP Security Hardening, Auth & Deployment Interview Q&A & Debugging](09-99-Interview-QA-Traps-And-Debugging.md)

---

# 09-98. PHP Security Hardening, Auth & Deployment Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Диагностика и конкретни решения за най-честите пробиви и грешки при оторизация, обработка на файлове, JWT валидация и продукционно внедряване.

## 🧭 Съдържание на темата
* [1. Broken Object Level Authorization (BOLA / IDOR) при достъп по ID](#1-broken-object-level-authorization-bola--idor-при-достъп-по-id)
* [2. Доверяване на `alg` заглавката в JWT или липса на `aud` / `iss` проверка](#2-доверяване-на-alg-заглавката-в-jwt-или-липса-на-aud--iss-проверка)
* [3. Небезопасно качване на файлове и path traversal](#3-небезопасно-качване-на-файлове-и-path-traversal)
* [4. Прекъснати заявки при deploy (липса на graceful shutdown в PHP-FPM)](#4-прекъснати-заявки-при-deploy-липса-на-graceful-shutdown-в-php-fpm)

---

## 1. BROKEN OBJECT LEVEL AUTHORIZATION (BOLA / IDOR) ПРИ ДОСТЪП ПО ID

*   **Симптом:** Потребител A изпраща `GET /api/invoices/1042` (принадлежаща на потребител B) и получава чуждата фактура, защото маршрутът проверява само дали има валиден токен.
*   **Фикс:** Ограничавай заявката още в `WHERE` клаузата по текущия собственик или наемател (`WHERE id = :id AND tenant_id = :tenant_id`) и проверявай политиката за достъп за всеки ресурс.

---

## 2. ДОВЕРЯВАНЕ НА `ALG` ЗАГЛАВКАТА В JWT ИЛИ ЛИПСА НА `AUD` / `ISS` ПРОВЕРКА

*   **Симптом:** Токен, издаден за друга вътрешна услуга или подписан с неочакван алгоритъм, се приема като валиден.
*   **Фикс:** Фиксирай очаквания алгоритъм в конфигурацията на сървъра (напр. `EdDSA` или `RS256`) и проверявай задължително `iss` (издател), `aud` (получател), `exp` и `nbf` с малък clock skew (`<= 30 s`).

---

## 3. НЕБЕЗОПАСНО КАЧВАНЕ НА ФАЙЛОВЕ И PATH TRAVERSAL

| Грешка | Риск | Фикс |
| :--- | :--- | :--- |
| **Запис под оригиналното име от клиента (`$_FILES['f']['name']`)** | Презаписване на файлове или `../` излизане от директорията | Генерирай UUID име и пази оригиналното само в БД |
| **Проверка само на `$_FILES['f']['type']`** | Клиентът свободно подправя `Content-Type` заглавката | Определяй реалния MIME тип чрез `finfo(FILEINFO_MIME_TYPE)` по allowlist |
| **Запис на качени файлове в `public/`** | Директно изпълнение на качен скрипт през уеб сървъра | Съхранявай извън document root или в S3/object storage |

---

## 4. ПРЕКЪСНАТИ ЗАЯВКИ ПРИ DEPLOY (ЛИПСА НА GRACEFUL SHUTDOWN В PHP-FPM)

*   **Симптом:** При всяко пускане на нова версия потребителите виждат кратки `502 Bad Gateway` грешки.
*   **Фикс:** Задай `process_control_timeout = 30s` в PHP-FPM, изпращай `SIGQUIT` (плавно спиране след приключване на текущите заявки) вместо `SIGTERM` за мигновено прекъсване и конфигурирай `preStop` изчакване (`sleep 5`) в оркестратора.

---

[⬅️ 09-97. PHP Security Hardening, Auth & Deployment Category Cheat Sheet](09-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-99. PHP Security Hardening, Auth & Deployment Interview Q&A & Debugging](09-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 09-98. PHP Security Hardening, Auth & Deployment Common Errors, Edge Cases & Fixes (Каталог на грешките)
