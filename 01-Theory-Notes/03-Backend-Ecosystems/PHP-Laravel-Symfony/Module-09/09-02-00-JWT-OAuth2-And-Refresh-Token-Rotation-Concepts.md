[⬅️ 09-01-01. Password Hashing, Sessions & CSRF CheatSheet](09-01-01-Password-Hashing-Sessions-And-CSRF-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-02-01. JWT, OAuth2 & Refresh Token Rotation CheatSheet](09-02-01-JWT-OAuth2-And-Refresh-Token-Rotation-CheatSheet.md)

---

# 09-02-00. JWT, OAuth2 & Refresh Token Rotation: Концепции

**Цел:** Правилно разделение между краткоживеещ **Access JWT** (подписан с асиметричен ключ `EdDSA` / `RS256` и `kid`) и сървърно проследяван **Refresh Token** с еднократна ротация и засичане на повторна употреба (*reuse detection*).

## 1. Поток на ротация и засичане на компрометиран Refresh Token

```text
Вход:
   Издава Access JWT (15 мин) + Refresh R1 (family_id = F1, в БД стои само SHA-256(R1))

Нормално подновяване:
   Клиентът праща R1 ──► БД намира R1 (status = active)
                     ──► маркира R1 като rotated
                     ──► издава R2 (family_id = F1) + нов Access JWT

Опит за повторна употреба на откраднатия R1:
   Атакуващ праща R1 ──► БД вижда R1 (status = rotated!)
                     ──► РЕВОКИРА ВСИЧКИ токени с family_id = F1 (вкл. R2)
                     ──► връща 401 Unauthorized (изисква нов вход)
```

## 2. Задължителни проверки при валидация на Access JWT

| Поле / Заглавка | Проверка | Защо е критична |
| :--- | :--- | :--- |
| **`alg` и `kid`** | Фиксиран сървърен allowlist (`EdDSA`), ключът се търси по `kid` | Блокира смяна на алгоритъм и улеснява ротацията на ключове |
| **`iss` и `aud`** | Точно съвпадение с очаквания издател и текущото API | Спира използване на токен от друга услуга |
| **`exp` и `nbf`** | Валиден интервал с малък допустим clock skew (`<= 30 s`) | Ограничава живота на изтекъл токен |
| **`sub` и `scope`** | Минимални данни (без пароли, имейли или чувствителни профили) | Payload-ът на JWT е Base64URL четим, не е криптиран |

## 3. OAuth2 Authorization Code + PKCE (за SPA и мобилни клиенти)
* Публичните клиенти не могат да пазят `client_secret` — използват `code_verifier` (случаен низ 43–128 символа) и `code_challenge = BASE64URL(SHA256(code_verifier))` с `code_challenge_method=S256`.
* Параметърът `state` се проверява задължително при callback-а, за да се предотврати login CSRF.

---

[⬅️ 09-01-01. Password Hashing, Sessions & CSRF CheatSheet](09-01-01-Password-Hashing-Sessions-And-CSRF-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-02-01. JWT, OAuth2 & Refresh Token Rotation CheatSheet](09-02-01-JWT-OAuth2-And-Refresh-Token-Rotation-CheatSheet.md)

© 2026 Dev-Library / 09-02-00. JWT, OAuth2 & Refresh Token Rotation: Концепции
