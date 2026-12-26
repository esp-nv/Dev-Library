[⬅️ Предишна](04-02-01-JSON-Parsing-And-Strict-Input-Validation-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-01-REST-Status-Codes-Pagination-And-Problem-Details-CheatSheet.md)

---

# 🐘 04-03-00. REST Status Codes, Cursor Pagination & RFC 9457 Problem Details — Теория & Капани

**Резюме:** Как да избирате точния HTTP статус код (`200`, `201`, `204`, `400`, `401`, `403`, `404`, `409`, `422`), защо **keyset (cursor) пагинацията** превъзхожда `LIMIT ... OFFSET` при растящи таблици и как да структурирате грешките по стандарта **RFC 9457** (`application/problem+json`).

---

## 1. Матрица на HTTP статус кодовете в REST API

| Статус код | Кога се връща | Задължителен детайл / хедър |
| :--- | :--- | :--- |
| **`200 OK`** | Успешно четене (`GET`) или обновление (`PUT`/`PATCH`) с тяло | JSON обект или страница с `items` и `next_cursor` |
| **`201 Created`** | Създаден нов ресурс (`POST`) | Хедър `Location: /customers/{id}` + създаденият ресурс |
| **`204 No Content`** | Успешно изтриване (`DELETE`) или действие без тяло | Празно тяло (не изпращайте `""` JSON или `{}`) |
| **`400 Bad Request`** | Счупен JSON синтаксис или невалиден курсор | RFC 9457 `application/problem+json` |
| **`401 Unauthorized`** | Липсващ, изтекъл или невалиден токен | Хедър `WWW-Authenticate: Bearer` |
| **`403 Forbidden`** | Потребителят е автентикиран, но няма право на ресурса | При чувствителни ресурси може да се замени с `404`, за да не се издава съществуване |
| **`409 Conflict`** | Дублиран уникален ключ (`UniqueConstraintViolation`) или конфликт на състояние | Стабилен `type` URI (напр. `.../problems/duplicate-email`) |
| **`422 Unprocessable Content`** | Синтактично валиден JSON с нарушени правила по полета | Полета `errors` с карта `{field: [messages]}` |

---

## 2. Защо keyset (cursor) пагинацията бие `OFFSET`

При `LIMIT 20 OFFSET 100000` СУБД прочита и изхвърля 100 000 реда, преди да върне 20. Освен това, ако между две заявки се вмъкне нов запис, потребителят вижда дублиран или пропуснат ред.

```text
Заявка:  SELECT id, email FROM customers WHERE id > :after_id ORDER BY id ASC LIMIT :limit + 1
                                                                               ▲
                                              Четем 1 ред отгоре, за да знаем дали има следваща страница
```

* **Трикът с `limit + 1`:** Вместо скъпа втора заявка `SELECT COUNT(*)`, поискайте `limit + 1` реда. Ако дойдат `limit + 1` реда, върнете първите `limit` и кодирайте последния върнат `id` в непрозрачен (opaque) Base64URL курсор; ако дойдат `<= limit`, `next_cursor` е `null`.
* **Уникален tie-breaker:** Когато сортирате по неуникална колона (напр. `created_at`), винаги добавяйте `id` като втори ключ: `WHERE (created_at, id) > (:ts, :id) ORDER BY created_at ASC, id ASC`.

---

## 3. Чести капани при пагинация и RFC 9457

* **Връщане на `200 OK` с `{"ok": false, "error": "..."}`:** Това чупи HTTP кешовете, API gateway метриките и автоматичното разпознаване на грешки в клиентските библиотеки.
* **Директно излагане на вътрешни `id` или SQL колони в курсора:** Кодирайте курсора като Base64URL JSON (и при нужда го подписвайте с HMAC), за да можете да променяте вътрешната структура, без да чупите клиентите.
* **Липса на горна граница за `limit`:** Клиентска заявка `?limit=1000000` може да натовари базата данни и паметта. Ограничавайте `limit` в строг диапазон (напр. `1..100`).

---

[⬅️ Предишна](04-02-01-JSON-Parsing-And-Strict-Input-Validation-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-03-01-REST-Status-Codes-Pagination-And-Problem-Details-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
