[⬅️ 09-00. Module 09 Overview: Security Hardening, Auth & Deployment](09-00-Security-Hardening-Auth-And-Deployment-Overview.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-01-01. Password Hashing, Sessions & CSRF CheatSheet](09-01-01-Password-Hashing-Sessions-And-CSRF-CheatSheet.md)

---

# 09-01-00. Password Hashing, Sessions & CSRF: Концепции

**Цел:** Сигурно съхранение на пароли с **Argon2id**, правилен жизнен цикъл на сървърни сесии в браузърни приложения и защита на променящите заявки срещу **CSRF** (*Cross-Site Request Forgery*).

## 1. Сравнение на алгоритмите за хеширане на пароли в PHP 8.3

| Алгоритъм | Устойчивост на GPU/ASIC | Особености в PHP 8.3 | Препоръка |
| :--- | :--- | :--- | :--- |
| **`PASSWORD_ARGON2ID`** | Висока (memory-hard + устойчив на side-channel) | Изисква `libargon2` при компилация | Първи избор за нови системи |
| **`PASSWORD_BCRYPT`** | Средна (CPU-hard, малко памет) | Орязва входа след 72 байта | Надежден fallback; при нужда подай SHA-384 pre-hash |
| **`sha256` / `sha512`** | Ниска (милиарди опити/сек) | Не е предназначен за пароли | Никога за пароли |

## 2. Жизнен цикъл на защитена браузърна сесия

```text
1. Преди вход:    анонимна сесия (само за CSRF токен и кошница)
2. Успешен вход:  password_verify() ──► session_regenerate_id(true)  (спира session fixation!)
                  + запис на auth_user_id и login_at в новата сесия
3. Всяка заявка:  cookie със Secure; HttpOnly; SameSite=Lax + проверка на idle/absolute TTL
4. Изход (logout): изчистване на \$_SESSION + изтриване на сесията в Redis + изтекло cookie
```

## 3. Защита срещу CSRF (двуслоен подход)
* **Първи слой (`SameSite=Lax` / `Strict`):** Браузърът не изпраща сесийната бисквитка при cross-site `POST` / `PUT` / `DELETE` заявки от чужд домейн.
* **Втори слой (Synchronizer Token):** Всяка променяща заявка изисква криптографски случаен CSRF токен (`bin2hex(random_bytes(32))`), вързан към текущата сесия и сравняван с `hash_equals()`.
* **Проверка на `Origin` / `Sec-Fetch-Site`:** Допълнителен евтин филтър в middleware за JSON API endpoints, работещи с бисквитки.

---

[⬅️ 09-00. Module 09 Overview: Security Hardening, Auth & Deployment](09-00-Security-Hardening-Auth-And-Deployment-Overview.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-01-01. Password Hashing, Sessions & CSRF CheatSheet](09-01-01-Password-Hashing-Sessions-And-CSRF-CheatSheet.md)

© 2026 Dev-Library / 09-01-00. Password Hashing, Sessions & CSRF: Концепции
