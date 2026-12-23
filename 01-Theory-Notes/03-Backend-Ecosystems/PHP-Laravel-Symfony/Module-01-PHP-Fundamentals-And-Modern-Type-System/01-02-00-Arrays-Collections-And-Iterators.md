[⬅️ Предишна](01-01-01-Strict-Types-Union-Intersection-And-Match-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-01-Arrays-Collections-And-Iterators-CheatSheet.md)

---

# 🐘 01-02-00. Arrays, Collections & Iterators — Теория & Капани

**Резюме:** Как е реализиран типът `array` в **PHP 8.3+** (подредена хеш-таблица `HashTable` в Zend Engine), разликата между списъци (`array_is_list()`) и асоциативни масиви, семантиката **copy-on-write (CoW)** при подаване на масиви, както и кога да заменим масивите с **Generators (`yield`)**, **SPL структури** или обектни колекции (`IteratorAggregate` + `Countable`).

---

## 1. Под капака: `array` е подредена хеш-таблица (`HashTable`)

За разлика от C# (`T[]`, `List<T>`, `Dictionary<TKey, TValue>`) и Java (`ArrayList`, `LinkedHashMap`), в PHP има една универсална структура `array`. В Zend Engine тя е **подредена хеш-таблица (`HashTable`)**:

* **Запазва реда на вмъкване:** Итерацията с `foreach` винаги минава в реда на добавяне на ключовете, а не по числова стойност на ключа.
* **По-висок разход на памет:** Всеки елемент е `Bucket` (`zval` + хеш + ключ), затова масив от 1 000 000 числа заема десетки мегабайти вместо ~4 MB при плътен типизиран масив.
* **Списък срещу асоциативен масив:** От PHP 8.1 функцията `array_is_list(array $array): bool` проверява дали ключовете са точно `0, 1, ..., n - 1` в този ред. Това е критично при `json_encode()`, защото масив с липсващ индекс (`[0 => 'a', 2 => 'c']`) се сериализира като JSON обект `{"0":"a","2":"c"}`, а не като JSON масив `["a","c"]`.

| Концепция | PHP 8.3+ | C# (.NET) | Java 21+ |
| :--- | :--- | :--- | :--- |
| **Индексиран списък** | `array` (`array_is_list() === true`) | `List<T>` | `ArrayList<T>` |
| **Подреден речник** | `array` (асоциативен) | `OrderedDictionary` | `LinkedHashMap<K, V>` |
| **Мързелив поток** | `Generator` (`yield`) | `IEnumerable<T>` (`yield return`) | `Stream<T>` / `Iterator<T>` |
| **Типизирана колекция** | `final readonly class` + `IteratorAggregate` | `IReadOnlyList<T>` | `List<T>` (immutable) |

---

## 2. Copy-on-Write (CoW) и чести капани

Масивите в PHP се предават **по стойност**, но Zend Engine използва **copy-on-write (CoW)** с броене на референции (`refcount`):

1. **Четенето не копира памет:** Подаването на голям масив към функция, която само чете елементите му, споделя същия `HashTable` в паметта.
2. **Първата промяна отделя копие:** Щом функцията промени елемент (или добави ключ), PHP копира целия `HashTable`, преди да запише промяната.
3. **Капанът с `foreach ($items as &$item)`:** Референцията `&$item` остава жива и след края на цикъла и сочи към последния елемент. Следващ `foreach ($items as $item)` без `unset($item);` тихо презаписва последния елемент на масива.
4. **Капанът с `unset()` върху списък:** `unset($list[1])` оставя „дупка“ в ключовете (`0, 2`). Когато API очаква JSON масив, преиндексирайте с `array_values($list)`.
5. **Капанът с автоматичното преобразуване на ключове:** Числови низове като `'42'` се преобразуват автоматично в `int` ключ `42`, а `bool` (`true`/`false`) и `float` (`1.9`) се орязват до `1` и `0`.

---

## 3. Итератори и Generators (`yield`)

Когато обработвате големи файлове, курсори от база данни или потоци от събития, зареждането на всичко в `array` изчерпва `memory_limit`.

* **`Generator` (имплементира `Iterator`):** Функция с `yield` връща обект `Generator`, който произвежда по един елемент при поискване с константна памет $O(1)$.
* **Еднократно обхождане:** Веднъж изчерпан, `Generator` не може да се върне в началото (`rewind()` след стартиране хвърля `Exception`). Ако са нужни две минавания, материализирайте с `iterator_to_array($gen, preserve_keys: false)`.
* **`yield from`:** Делегира директно към друг масив, `Traversable` или вложен генератор без междинни копия.
* **Домейн колекции:** За бизнес обекти (напр. `OrderLineCollection`) увийте валидиран списък в клас, имплементиращ `IteratorAggregate` и `Countable`, вместо да разнасяте суров `array` из целия код.

---

[⬅️ Предишна](01-01-01-Strict-Types-Union-Intersection-And-Match-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-02-01-Arrays-Collections-And-Iterators-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
