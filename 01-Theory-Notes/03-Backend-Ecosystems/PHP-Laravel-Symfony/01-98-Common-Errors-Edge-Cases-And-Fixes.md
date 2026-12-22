[⬅️ Предишна](01-97-Category-Cheat-Sheet-And-Libraries.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-99-Interview-QA-Traps-And-Debugging.md)

---

# 🐘 01-98. Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Резюме:** Систематичен каталог на най-честите грешки и гранични случаи в **PHP 8.3+**, разделени по фаза на възникване (**Compile-time**, **Autoload / Bootstrap**, **Runtime**), с точната причина и минималното правилно решение.

---

## 1. Класификация по фаза на възникване

| Фаза | Типична грешка / Симптом | Причина | Решение |
| :--- | :--- | :--- | :--- |
| **Compile-time** | `Property ... cannot have type callable` | `callable` е псевдотип и не е позволен за свойства | Ползвайте `\Closure` и `\Closure::fromCallable()` |
| **Compile-time** | `Readonly property ... must have type` | `readonly` свойство без изрична типова декларация | Добавете конкретен тип (или `mixed` при нужда) |
| **Autoload / Bootstrap** | `Class "App\..." not found` само в Linux | Разминаване в главни/малки букви на файл или папка спрямо PSR-4 | Уеднаквете имената 1:1 и пуснете `composer dump-autoload -o` |
| **Runtime** | `TypeError` между два файла въпреки `strict_types=1` | Директивата важи за **извикващия** файл, не за дефиницията | Поставяйте `declare(strict_types=1);` във всеки `.php` файл |
| **Runtime** | `UnhandledMatchError` | Входната стойност не съвпада с нито един клон на `match` | Покрийте всички `enum` случаи или добавете явен `default` |
| **Runtime** | `ValueError` при `MyEnum::from($input)` | Външен вход съдържа непозната стойност за `BackedEnum` | Ползвайте `MyEnum::tryFrom($input)` и валидирайте `null` |
| **Runtime** | `FiberError: Cannot suspend outside of a fiber` | Извикване на `Fiber::suspend()` директно извън стартиран `\Fiber` | Проверявайте `Fiber::getCurrent() !== null` |

---

## 2. Гранични случаи, които не хвърлят изключение

1. **JSON масив се превръща в JSON обект:** След `unset($list[1])` или `array_filter($list)` липсващият индекс прави `array_is_list($list) === false` и `json_encode()` излъчва `{"0":...,"2":...}`. Фикс: обвийте резултата с `array_values()`.
2. **Плаваща запетая при парични суми:** `(0.1 + 0.2) === 0.3` е `false`. Съхранявайте суми в най-малката парична единица (`int $cents`) или използвайте `brick/math`.
3. **Превъртане на невалидни дати в `DateTimeImmutable::createFromFormat()`:** Вход `'2026-02-30'` се превръща тихо в `2026-03-02`, освен ако не проверите `DateTimeImmutable::getLastErrors()` за `warning_count > 0`.
4. **Повреждане на UTF-8 низ от `substr()` / `trim($s, $chars)`:** Байтовите функции могат да срежат многобайтов символ на кирилица наполовина. Ползвайте `mb_substr()` и `preg_replace()` с `/u`.
5. **Презаписан последен елемент след `foreach ($items as &$item)`:** Висящата референция остава активна след края на цикъла — извиквайте `unset($item);` веднага след цикъла или избягвайте `&$item`.

---

[⬅️ Предишна](01-97-Category-Cheat-Sheet-And-Libraries.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
