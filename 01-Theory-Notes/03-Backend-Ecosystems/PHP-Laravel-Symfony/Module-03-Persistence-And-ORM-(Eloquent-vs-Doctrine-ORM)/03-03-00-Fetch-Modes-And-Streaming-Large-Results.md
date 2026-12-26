[⬅️ Предишна](03-02-01-Prepared-Statements-And-SQL-Injection-Defense-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-01-Fetch-Modes-And-Streaming-Large-Results-CheatSheet.md)

---

# 🐘 03-03-00. Fetch Modes, Streaming Large Result Sets & Memory Control — Теория & Капани

**Резюме:** Как да избирате правилния **PDO** режим на четене (`FETCH_ASSOC`, `FETCH_COLUMN`, `FETCH_KEY_PAIR`, `FETCH_UNIQUE`, `FETCH_FUNC`), защо `fetchAll()` изчерпва `memory_limit` при големи експорти и как да стриймвате стотици хиляди редове с `Generator` (`yield`) и небуферирани заявки без да блокирате връзката.

---

## 1. Сравнение на основните `PDO::FETCH_*` режими

| Режим | Върната структура | Разход на памет | Типична употреба |
| :--- | :--- | :--- | :--- |
| **`PDO::FETCH_ASSOC`** | `['id' => 1, 'email' => 'a@b.bg']` | Нисък | Стандартно четене и ръчна хидратация към `readonly` DTO |
| **`PDO::FETCH_COLUMN`** | Единична скаларна стойност (`1` или `'a@b.bg'`) | Минимален | Списък с ID-та, `COUNT(*)` и проверки за съществуване |
| **`PDO::FETCH_KEY_PAIR`** | `[1 => 'a@b.bg', 2 => 'c@d.bg']` | Нисък | Справочници (точно 2 колони в `SELECT`) |
| **`PDO::FETCH_UNIQUE`** | `[1 => ['email' => 'a@b.bg', ...]]` | Среден | Индексиране по първата уникална колона без допълнителен цикъл |
| **`PDO::FETCH_BOTH`** | Дублира всяка колона по име **и** индекс | **~2x по-висок** | Избягвайте винаги (заменете на ниво връзка с `FETCH_ASSOC`) |

Практически детайл: избягвайте `PDO::FETCH_CLASS` върху `readonly` класове със строги инварианти — по подразбиране PDO записва свойствата **преди** да извика `__construct()` (освен при `PDO::FETCH_PROPS_LATE`), което чупи `readonly` инициализацията или заобикаля валидацията. Четете с `PDO::FETCH_ASSOC` и конструирайте обекта изрично.

---

## 2. Буферирани срещу небуферирани заявки при стрийминг

Дори да обхождате резултата с `while (($row = $stmt->fetch()) !== false)` и `yield`, драйверът на MySQL (`mysqlnd`) по подразбиране **буферира целия резултат в RAM на PHP процеса** още по време на `execute()`:

```text
Буферирана заявка (по подразбиране в mysqlnd):
execute() ──► Всички 500 000 реда се зареждат в PHP памет ──► fetch() чете от RAM

Стрийминг (Generator + небуферирана заявка или keyset batching):
execute() ──► Ред 1 ──► yield (CSV / HTTP stream) ──► GC освобождава ──► Ред 2 ... O(1) памет
```

1. **MySQL (`pdo_mysql`):** За голям експорт задайте `$pdo->setAttribute(PDO::MYSQL_ATTR_USE_BUFFERED_QUERY, false);` върху **отделна** връзка и го върнете на `true` във `finally` (или затворете курсора с `$stmt->closeCursor()`). Докато небуферираният курсор не бъде изчетен докрай, втора заявка по същата връзка хвърля грешка (`Cannot execute queries while other unbuffered queries are active`).
2. **PostgreSQL (`pdo_pgsql`):** `libpq` също чете целия резултат наведнъж при обикновен `SELECT`. За истинско поточно четене отворете транзакция и използвайте сървърен курсор (`DECLARE export_cur NO SCROLL CURSOR FOR ...` + `FETCH 1000 FROM export_cur`), или четете на страници чрез keyset pagination (`WHERE id > :last_id ORDER BY id ASC LIMIT 1000`).
3. **Затваряне на курсора (`$stmt->closeCursor()`):** При ранно прекъсване на `Generator` (напр. `break` след първите 50 реда) извиквайте `$stmt->closeCursor();` във `finally` блока на генератора, за да освободите връзката веднага.

---

## 3. Чести капани при четене на резултати

* **Проверка `while ($row = $stmt->fetch())` при `FETCH_COLUMN`:** Ако колоната съдържа `0`, `''` или `'0'`, условието се оценява като `false` и цикълът спира преждевременно. Винаги сравнявайте строго: `while (($value = $stmt->fetchColumn()) !== false)`.
* **Използване на `PDOStatement::rowCount()` след `SELECT`:** Стандартът на PDO гарантира коректен `rowCount()` само за `DELETE`, `INSERT` и `UPDATE`. При `SELECT` драйвери като SQLite връщат `0`. За брой редове пускайте `SELECT COUNT(*)` или бройте итерираните елементи.
* **`FETCH_KEY_PAIR` с 3 колони:** Заявка с различен от 2 брой колони хвърля `\PDOException` (`SQLSTATE[HY000]: General error: PDO::FETCH_KEY_PAIR fetch mode requires the result set to contain exactly 2 columns`).

---

[⬅️ Предишна](03-02-01-Prepared-Statements-And-SQL-Injection-Defense-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-03-01-Fetch-Modes-And-Streaming-Large-Results-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
