[⬅️ 04-98. PHP HTTP, REST APIs & Validation Common Errors, Edge Cases & Fixes](04-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md)

---

# 04-99. PHP HTTP, REST APIs & Validation Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Подготовка за технически интервюта по PHP HTTP архитектура (**PSR-7/15/18**, **RFC 9457**, идемпотентност, **HMAC**, **SSRF** и rate limiting), скрити капани и практическо дебъгване на HTTP заявки.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани (Курсор на PSR-7 поток, DNS rebinding при SSRF, Retry storm)](#2-скрити-капани-курсор-на-psr-7-поток-dns-rebinding-при-ssrf-retry-storm)
* [3. Debugging & Profiling Techniques (`curl -i`, `X-Request-Id`, timing breakdown)](#3-debugging--profiling-techniques-curl--i-x-request-id-timing-breakdown)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Защо **PSR-7** прави `Request` и `Response` неизменяеми, след като `StreamInterface` вътре в тях е изменяем ресурс?“*
   * **Отговор:** Заглавките, методът и URI се подават през верига от middleware слоеве и неизменяемостта предотвратява скрити странични ефекти. Тялото е поток (`php://input` / сокет), защото копирането на стотици мегабайти при всяко `withHeader()` би изчерпало паметта.

2. **Въпрос:** *„Как проектираш **Idempotency-Key** за `POST /v1/payments`?“*
   * **Отговор:** Записваш ключа в уникален индекс заедно с хеш на тялото и статуса (`in_progress` / `completed`). При повторение със същия ключ и същото тяло връщаш запазения отговор; при същия ключ, но различно тяло — `422` или `409`.

3. **Въпрос:** *„Каква е разликата между `connect_timeout` и общия `timeout`?“*
   * **Отговор:** `connect_timeout` ограничава само установяването на TCP/TLS връзката (обикновено `1.5–3.0s`), докато `timeout` ограничава цялото чакане включително получаването на отговора (`5.0–10.0s`).

4. **Въпрос:** *„Как се предпазваш от replay атаки при входящи webhooks?“*
   * **Отговор:** Подписваш `timestamp . '.' . rawBody` с HMAC-SHA256, проверяваш с `hash_equals()`, отхвърляш заявки извън прозорец от `±300s` и пазиш уникалния `event_id` за дедупликация.

5. **Въпрос:** *„Защо **RFC 9457** (`application/problem+json`) е по-добър от произволни `{ "error": "..." }` обекти?“*
   * **Отговор:** Дава стандартизирани полета (`type`, `title`, `status`, `detail`, `instance`) плюс разширения като `errors` и `trace_id`, така че всички клиенти и SDK-та ги парсват по един и същ договор.

6. **Въпрос:** *„Как избираш между **Token Bucket** и **Fixed Window** за rate limiting?“*
   * **Отговор:** Fixed Window позволява двоен пик на границата между два прозореца (напр. в `:59` и `:01`). Token Bucket или Sliding Window изглаждат трафика и позволяват контролиран кратък burst.

---

## 2. СКРИТИ КАПАНИ (КУРСОР НА PSR-7 ПОТОК, DNS REBINDING ПРИ SSRF, RETRY STORM)

1. **Прочетено PSR-7 тяло без `rewind()`:**
   * Ако middleware за логове или HMAC прочете `$request->getBody()` до края и не извика `rewind()`, следващият контролер получава празен низ `""`.
2. **SSRF чрез HTTP пренасочване (`302 Location: http://169.254.169.254`):**
   * Проверка само на началния URL не стига — забрани автоматичните redirects или проверявай всеки нов `Location` хост и резолвирания IP адрес (`CURLOPT_RESOLVE`).
3. **Retry storm без jitter:**
   * Когато външна услуга се възстановява след срив, хиляди клиенти с фиксиран retry интервал я събарят отново. Добавяй експоненциален backoff със случаен jitter и спазвай `Retry-After`.

---

## 3. DEBUGGING & PROFILING TECHNIQUES (`CURL -I`, `X-REQUEST-ID`, TIMING BREAKDOWN)

*   **Точно измерване на DNS, TCP, TLS и TTFB с `curl`:**
    ```bash
    curl -sS -o /dev/null \
      -w "dns=%{time_namelookup}s connect=%{time_connect}s tls=%{time_appconnect}s ttfb=%{time_starttransfer}s total=%{time_total}s code=%{http_code}\n" \
      https://example.test
    ```
*   **Корелация на заявки през всички слоеве:**
    Приемай или генерирай `X-Request-Id` на входа, закачай го в структурираните логове, в изходящите HTTP заявки и в `RFC 9457` отговорите при грешка.
*   **Изолирани тестове на HTTP слоя:**
    ```bash
    vendor/bin/phpunit tests/PhpHttp
    ```

---

[⬅️ 04-98. PHP HTTP, REST APIs & Validation Common Errors, Edge Cases & Fixes](04-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 04: HTTP, REST APIs & Validation Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 04 — HTTP, REST APIs & Validation](README.md)

© 2026 Dev-Library / 04-99. PHP HTTP, REST APIs & Validation Interview Q&A, Скрити Капани & Debugging Techniques
