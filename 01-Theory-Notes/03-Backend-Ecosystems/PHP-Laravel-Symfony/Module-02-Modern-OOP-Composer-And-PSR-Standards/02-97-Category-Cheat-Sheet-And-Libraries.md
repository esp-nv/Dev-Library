[⬅️ Предишна](02-96-Performance-And-Optimizations.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 🐘 02-97. OOP Category Cheat Sheet & Библиотеки

**Резюме:** Бърз справочник по 5 категории за обектно-ориентирания синтаксис на **PHP 8.3+** и таблица с утвърдените PSR стандарти и библиотеки за DI, часовник, събития и архитектурни тестове.

---

## 1. Капсулиране и инварианти

* Класова видимост: `private` позволява директен достъп до `$other->field` в друга инстанция на същия клас.
* Именуван конструктор: `private function __construct(...)` + `public static function fromRaw(string $raw): self`.
* Типизирани константи (PHP 8.3): `final public const int MAX_ITEMS = 100;`.

## 2. Наследяване и Late Static Binding

* `self::` — compile-time обвързване към класа на дефиницията.
* `static::` — runtime обвързване (LSB) към реалния извикан клас (`new static(...)`).
* Фиксирана сигнатура за LSB фабрики: `abstract public function __construct(string $value);` в базовия клас.

## 3. Интерфейси, `trait`-ове и Variance

* Приоритет на методи: `Текущ клас > trait > Родителски клас`.
* Конфликти между `trait`-ове: `TraitA::run insteadof TraitB;` и `TraitB::run as runLegacy;`.
* Variance: ковариантен върнат тип (стесняване), контравариантен параметър (разширяване), инвариантно свойство.

## 4. Магически методи и сериализация

* `__invoke(...)` — обектът се вика като функция; `__toString(): string` — имплицитен `\Stringable`.
* `#[SensitiveParameter]` + `__debugInfo()` — защита на тайни в stack trace-ове и `var_dump()`.
* `__serialize()` / `__unserialize(array $data)` — заменят `__sleep()` / `__wakeup()` и изискват повторна валидация.

## 5. Reflection и шаблони за проектиране

* `ReflectionType` подкласове: `ReflectionNamedType`, `ReflectionUnionType`, `ReflectionIntersectionType`.
* Шаблони с най-висока стойност: `Strategy`, `Factory` (`match` върху `enum`), `Decorator`, `Specification`.

---

## 6. PSR стандарти и библиотеки за OOP архитектура

| Категория | Пакет / Стандарт | Роля |
| :--- | :--- | :--- |
| **DI контейнер** | `psr/container` (PSR-11), `php-di/php-di`, `symfony/dependency-injection` | Стандартен договор и компилиран граф на зависимостите |
| **Системен часовник** | `psr/clock` (PSR-20) | Детерминистично тестване на време чрез инжектиран `ClockInterface` |
| **Event Dispatcher** | `psr/event-dispatcher` (PSR-14) | Слабо свързани домейн и приложни събития |
| **Архитектурни правила** | `deptrac/deptrac` или `phpat/phpat` | Автоматична проверка в CI, че домейнът не зависи от инфраструктурата |
| **Обектен хидратор / Mapper** | `cuyz/valinor` | Строго мапване на JSON/масиви към типизирани DTO и Value Objects |

---

[⬅️ Предишна](02-96-Performance-And-Optimizations.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
