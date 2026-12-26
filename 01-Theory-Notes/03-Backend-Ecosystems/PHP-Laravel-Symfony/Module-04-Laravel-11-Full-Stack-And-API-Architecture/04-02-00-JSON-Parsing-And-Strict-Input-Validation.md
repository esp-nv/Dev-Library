[⬅️ Предишна](04-01-01-PSR-7-Requests-Responses-And-Middleware-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-01-JSON-Parsing-And-Strict-Input-Validation-CheatSheet.md)

---

# 🐘 04-02-00. JSON Parsing & Strict Input Validation — Теория & Капани

**Резюме:** Как да парсвате JSON тела безопасно в **PHP 8.3+** чрез `json_decode(..., JSON_THROW_ON_ERROR)` и `json_validate()`, как да различавате JSON обект `{}` от JSON масив `[]` и как да валидирате входа към строги `readonly` DTO обекти, като събирате всички грешки по полета за **`422 Unprocessable Content`**.

---

## 1. Конвейер за декодиране и валидация на входа

```text
Сурово HTTP тяло ─► Проверка за размер (напр. <= 1 MiB)
                         │
                         ▼
               json_decode(..., associative: false, depth: 32, JSON_THROW_ON_ERROR)
                         │
        ┌────────────────┴────────────────┐
  JsonException или                 Валиден stdClass
  коренът не е stdClass                   │
        ▼                                 ▼
  400 Bad Request               Проверка на полета (събира всички грешки)
                                          │
                         ┌────────────────┴────────────────┐
                   Има грешки                         Всичко е валидно
                         ▼                                 ▼
               422 Unprocessable Content            Типизиран readonly DTO
```

Декодирането с `associative: false` (към `stdClass`) пази критичната разлика между JSON обект `{}` (`stdClass`) и JSON списък `[]` (`array`). При `associative: true` и двете стават `[]` в PHP, което позволява клиент да изпрати `[]` на мястото на обект или да подмени асоциативна карта с индексиран масив.

---

## 2. `json_validate()` срещу `json_decode()` в PHP 8.3+

| Функция | Разход на памет | Кога да се използва |
| :--- | :--- | :--- |
| **`json_validate($json, depth: 32)`** | Минимален (не строи PHP масиви/обекти) | Когато само проверявате валидност преди запис на суров JSON (напр. в PostgreSQL `jsonb` колона) |
| **`json_decode($json, false, 32, JSON_THROW_ON_ERROR)`** | Пропорционален на структурата | Когато веднага мапвате и валидирате полетата към домейн DTO |

---

## 3. Чести капани при валидация в PHP

* **Приемане на `"10"` или `true` за целочислено поле (`is_numeric()` / `(int)` cast):** В JSON числата нямат кавички (`10`), а низовете са `"10"`. Проверявайте строго с `is_int($value)` (в PHP `is_int(true)` и `is_int(10.0)` са `false`).
* **Броене на символи с `strlen()` вместо `mb_strlen()`:** За кирилица (напр. имена и адреси на български) една буква е 2 байта в UTF-8. За дължина на текст винаги ползвайте `mb_strlen($trimmed, 'UTF-8')`.
* **Mass assignment на неизвестни ключове:** Ако директно подавате декодирания JSON към модел или заявка, клиентът може да добави полета като `role: "admin"` или `status: "paid"`. Конструирайте `readonly` DTO само от изрично проверените ключове и по желание отхвърляйте непознати свойства (`property_exists` / списък с позволени ключове).
* **Спиране на първата грешка:** Връщането само на първото невалидно поле кара фронтенда да прави по една заявка за всяко поле. Събирайте грешките в карта `array<string, list<string>>` и ги върнете наведнъж.

---

[⬅️ Предишна](04-01-01-PSR-7-Requests-Responses-And-Middleware-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-02-01-JSON-Parsing-And-Strict-Input-Validation-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
