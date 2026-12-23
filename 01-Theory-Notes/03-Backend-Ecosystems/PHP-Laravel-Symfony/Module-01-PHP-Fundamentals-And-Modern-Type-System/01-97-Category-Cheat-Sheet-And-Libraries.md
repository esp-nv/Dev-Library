[⬅️ Предишна](01-96-Performance-And-Optimizations.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 🐘 01-97. Category Cheat Sheet & Библиотеки

**Резюме:** Бърз справочник по 5 категории за модерния **PHP 8.3+** синтаксис и таблица с утвърдените библиотеки за статичен анализ, форматиране, тестване, HTTP и логове.

---

## 1. Типова система и контрол на потока

* `declare(strict_types=1);` — строга проверка на скалари на ниво извикващ файл (`int` → `float` остава валидно).
* Union / Intersection / DNF: `int|string|null`, `Countable&Traversable`, `(HasId&Auditable)|null`.
* Самостоятелни типове: `null`, `false`, `true`, `void`, `never`, `mixed`.
* `match ($x) { 1, 2 => 'low', default => throw new \UnhandledMatchError() }` — строго сравнение `===`, без fall-through.

## 2. Масиви, колекции и потоци

* `array_is_list($arr)` — проверява дали ключовете са точно `0..n-1`.
* `array_values($arr)` — преиндексира списък преди `json_encode()`.
* `array_column($rows, 'email', 'id')` — извличане и индексиране по ключ.
* `yield` / `yield from` — мързелив `Generator` с $O(1)$ памет.
* `php://temp/maxmemory:2097152` — буфер в RAM с автоматичен преход към временен файл.

## 3. Функции и `Closure`

* `static fn (int $x): int => $x * 2` — прихваща използваните променливи по стойност и не задържа `$this`.
* `trim(...)`, `Formatter::slug(...)` — first-class callable, връща `\Closure`.
* `private \Closure $handler;` — валидно свойство (за разлика от псевдотипа `callable`).

## 4. Обекти, `enum` и атрибути

* `final readonly class Money { public function __construct(public int $cents, public string $currency) {} }`
* `enum Status: string { case Paid = 'paid'; }` — `Status::from(...)` и `Status::tryFrom(...)`.
* `#[Attribute(Attribute::TARGET_CLASS | Attribute::IS_REPEATABLE)]` — нативни метаданни през `ReflectionClass::getAttributes()`.

## 5. Текст, дати, JSON и грешки

* `str_starts_with()`, `str_ends_with()`, `str_contains()` и `mb_strlen($s, 'UTF-8')` / `mb_substr($s, 0, 10, 'UTF-8')`.
* `DateTimeImmutable::createFromFormat('!Y-m-d', $raw, new DateTimeZone('UTC'))`.
* `json_validate($json)` (PHP 8.3) и `json_decode($json, true, 512, JSON_THROW_ON_ERROR)`.
* `catch (TimeoutException|ConnectionException)` + запазване на `previous: $e`.

---

## 6. Ключови библиотеки в PHP 8.3+ екосистемата

| Категория | Пакет (Composer) | Роля |
| :--- | :--- | :--- |
| **Статичен анализ** | `phpstan/phpstan` или `vimeo/psalm` | Открива типови грешки, `null` достъпи и невалидни DNF контракти преди runtime |
| **Code Style / Автофикс** | `friendsofphp/php-cs-fixer` или `laravel/pint` | Единен PER-CS / PSR-12 стил в целия екип |
| **Unit тестове** | `phpunit/phpunit` (или `pestphp/pest`) | Модулни и интеграционни тестове |
| **HTTP клиент** | `guzzlehttp/guzzle` или `symfony/http-client` | Таймаути, retry политики и PSR-18 интеграция |
| **Логване** | `monolog/monolog` | Структурирани JSON логове по PSR-3 |
| **Десетична аритметика** | `brick/math` | Точни парични и финансови сметки без `float` грешки |

---

[⬅️ Предишна](01-96-Performance-And-Optimizations.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
