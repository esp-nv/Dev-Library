[⬅️ Предишна](01-03-01-Functions-Closures-And-Arrow-Functions-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-01-Classes-Readonly-Enums-And-Attributes-CheatSheet.md)

---

# 🐘 01-04-00. Classes, `readonly`, `enum` & Attributes — Теория & Капани

**Резюме:** Как работят модерните обектни конструкции в **PHP 8.3+** — **Constructor Property Promotion**, `readonly` свойства и класове (включително дълбокото клониране в PHP 8.3), **Pure** и **Backed `enum`** типове, както и нативните **Attributes** (`#[Attribute]`) чрез Reflection API.

---

## 1. Constructor Property Promotion и `readonly` (PHP 8.1–8.3)

**Constructor Property Promotion** позволява едновременно деклариране и инициализация на свойства директно в сигнатурата на `__construct()`. В комбинация с `readonly` това е стандартният начин за писане на DTO-та, Value Objects и сервизи:

| Конструкция | Поведение в PHP 8.3+ | Чест капан |
| :--- | :--- | :--- |
| **`readonly` свойство** | Инициализира се **веднъж** от обхвата на класа, който го декларира; изисква изричен тип | Не може да има стойност по подразбиране извън promoted конструктор |
| **`readonly class`** | Автоматично прави всички свойства `readonly` и забранява динамични свойства | Всички наследници и родители също трябва да са `readonly` |
| **Плитка имутабилност** | Забранява презаписване на референцията, не и вътрешна мутация на вложен обект | `readonly` свойство с `\DateTime` остава мутиращо — ползвайте `\DateTimeImmutable` |
| **`__clone()` (PHP 8.3)** | Позволява еднократно преинициализиране на `readonly` свойства по време на `clone` | Валидно е само вътре в `__clone()` (или извикан от него helper) |

От PHP 8.2 създаването на недекларирани динамични свойства върху обикновен клас е deprecated (освен при `stdClass` или клас с `#[AllowDynamicProperties]`), което хваща печатни грешки в имена на полета още по време на разработка.

---

## 2. `enum`: Pure срещу Backed изброими типове

В PHP 8.1+ `enum` е специален вид клас (сингълтон инстанции за всеки `case`), който може да имплементира интерфейси, да съдържа методи и да използва trait-ове без свойства:

* **Pure `enum`:** Няма скаларна стойност (`case Draft;`). Сравнява се директно с `===` (`$a === OrderStatus::Draft`).
* **Backed `enum` (`: string` или `: int`):** Всеки `case` има уникална скаларна стойност (`->value`) и име (`->name`). Предоставя два вградени статични метода:
  * `from(int|string $value): self` — хвърля `\ValueError` при непозната стойност (подходящ за вътрешни инварианти).
  * `tryFrom(int|string $value): ?self` — връща `null` при непозната стойност (подходящ за вход от HTTP/JSON).
* **Ограничения и капани:** `enum` не поддържа наследяване (`extends`), конструктор (`__construct`) и свойства с инстанционно състояние. Константните изрази за стойности на `case` трябва да са уникални в рамките на същия `enum`.

---

## 3. Attributes (`#[...]`) и Reflection

Attributes (PHP 8.0+) заменят неструктурираните DocBlock анотации (`@Route`, `@Assert`) с истински PHP класове, валидирани от парсера и достъпни през Reflection API:

1. **Деклариране на атрибут:** Класът се маркира с `#[Attribute($flags)]`, където флаговете ограничават валидните цели — `Attribute::TARGET_CLASS`, `Attribute::TARGET_METHOD`, `Attribute::TARGET_PROPERTY`, `Attribute::TARGET_PARAMETER`, `Attribute::TARGET_CLASS_CONSTANT` или `Attribute::TARGET_ALL`.
2. **Повторяемост:** По подразбиране един атрибут може да се постави само веднъж върху дадена цел. За многократно прилагане добавете битовия флаг `Attribute::IS_REPEATABLE`.
3. **Мързеливо инстанциране:** Синтаксисът `#[MyAttr(...)]` не създава обект при зареждане на файла — конструкторът му се извиква едва при `$refAttribute->newInstance()`. Затова аргументите му трябва да са константни изрази.

---

[⬅️ Предишна](01-03-01-Functions-Closures-And-Arrow-Functions-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-04-01-Classes-Readonly-Enums-And-Attributes-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
