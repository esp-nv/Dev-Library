[⬅️ Предишна](03-01-01-PDO-Connections-DSN-And-Options-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-01-Prepared-Statements-And-SQL-Injection-Defense-CheatSheet.md)

---

# 🐘 03-02-00. Prepared Statements, Parameter Binding & SQL Injection Defense — Теория & Капани

**Резюме:** Как работят сървърните **prepared statements** в **PDO (`PHP 8.3+`)** при `PDO::ATTR_EMULATE_PREPARES => false`, разликата между `bindValue()` и `bindParam()`, как се защитават частите на SQL заявката, които **не могат** да се параметризират (имена на таблици, колони, `ORDER BY` посока), и как се обработват `IN (...)` списъци и `LIKE` шаблони без SQL инжекции.

---

## 1. Защо параметризирането спира SQL инжекциите

При реални prepared statements (`PDO::ATTR_EMULATE_PREPARES => false`) комуникацията със СУБД минава през две отделни фази:

```text
Фаза 1 (PREPARE): SQL шаблон с placeholder-и  ──► СУБД парсва AST и план на заявката
Фаза 2 (EXECUTE): Сурови стойности на параметри ──► Поставят се само като данни в листата на AST
```

Понеже синтактичното дърво (AST) вече е фиксирано във фаза 1, вход като `' OR '1'='1' --` никога не може да се интерпретира като SQL ключова дума или коментар — третира се единствено като литерална стойност.

---

## 2. `execute([...])` срещу `bindValue()` срещу `bindParam()`

| Метод | Кога се чете стойността | Задава ли изричен `PDO::PARAM_*` тип | Препоръка |
| :--- | :--- | :--- | :--- |
| **`$stmt->execute($params)`** | При извикването на `execute()` | Не (праща всички като `PARAM_STR`, освен при поддръжка от драйвера) | Удобно за прости низови/числови заявки |
| **`$stmt->bindValue($k, $v, $type)`** | **Веднага** при извикване на `bindValue()` | Да (`PARAM_INT`, `PARAM_BOOL`, `PARAM_NULL`, `PARAM_STR`, `PARAM_LOB`) | Предпочитано за `LIMIT`/`OFFSET`, `bool` и `null` |
| **`$stmt->bindParam($k, $var, $type)`** | По **референция**, чак при `execute()` | Да | Само при повторно изпълнение в цикъл; лесен източник на бъгове при `foreach` |

---

## 3. Къде placeholder-ите НЕ работят и чести капани

1. **Идентификатори (`ORDER BY`, име на колона или таблица, `ASC`/`DESC`):** SQL не позволява placeholder на мястото на колона (`ORDER BY :col` сортира по константен низ, а не по стойността в колоната). Разрешавайте динамични колони и посоки **само чрез строг бял списък (`match` или `enum`)**.
2. **Повтарящи се именувани placeholder-и при `ATTR_EMULATE_PREPARES => false`:** В MySQL и PostgreSQL заявка от вида `WHERE email = :q OR backup_email = :q` с подаден само един ключ `['q' => $val]` хвърля `SQLSTATE[HY093]: Invalid parameter number`. Задавайте отделни имена (`:primary_email`, `:backup_email`).
3. **Метасимволи в `LIKE` (`%` и `_`):** Параметризирането спира SQL инжекцията, но потребителски вход `'100%'` или `'a_b'` все още действа като wildcard в `LIKE`. Екранирайте `\`, `%` и `_` и добавете изрична клауза `ESCAPE '\'`.
4. **Празен списък за `WHERE id IN (...)`:** Генерирането на `WHERE id IN ()` е синтактична грешка във всички SQL диалекти. При празен масив върнете `[]` веднага, без да изпращате заявка към базата данни.

---

[⬅️ Предишна](03-01-01-PDO-Connections-DSN-And-Options-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-02-01-Prepared-Statements-And-SQL-Injection-Defense-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
