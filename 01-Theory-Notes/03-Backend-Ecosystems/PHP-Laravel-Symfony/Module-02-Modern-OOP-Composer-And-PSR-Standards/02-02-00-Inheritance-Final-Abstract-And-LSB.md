[⬅️ Предишна](02-01-01-Encapsulation-Visibility-And-Invariants-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-01-Inheritance-Final-Abstract-And-LSB-CheatSheet.md)

---

# 🐘 02-02-00. Inheritance, `final`, `abstract` & Late Static Binding (`static::`) — Теория & Капани

**Резюме:** Как работи единичното наследяване в **PHP 8.3+** (`extends`, `parent::`, `abstract`, `final` върху класове, методи и константи от PHP 8.1), разликата между ранното обвързване (`self::`) и късното статично обвързване (**Late Static Binding — `static::`**), както и капаните при презаписване на конструктори.

---

## 1. `self::`, `parent::` и Late Static Binding (`static::`)

В PHP ключовите думи за достъп до членове на класа се разделят на две категории според момента на разрешаване:

| Ключова дума | Момент на разрешаване | Към кой клас сочи в наследник `Child extends Parent` | Типична употреба |
| :--- | :--- | :--- | :--- |
| **`self::`** | По време на компилация (compile-time) | Винаги към класа, в който редът е **написан** (`Parent`) | `private` помощни методи и вътрешни константи |
| **`parent::`** | По време на компилация | Директно към родителския клас | Извикване на базов конструктор или разширяване на метод |
| **`static::`** | По време на изпълнение (runtime / LSB) | Към реалния клас, върху който е **извикан** методът (`Child`) | Полиморфни фабрики (`new static(...)`), константи и метаданни |

Препращащи (forwarding) и непрепращащи статични извиквания: `static::` запазва текущия извикан клас през верига от извиквания (`parent::foo()`, `self::foo()`, `static::foo()`), докато изричното име на клас (`ParentClass::foo()`) **нулира** контекста на Late Static Binding до `ParentClass`.

---

## 2. `abstract` и `final` в PHP 8.3+

1. **`abstract class`:** Не може да се инстанцира директно. Служи за шаблон (Template Method), при който базовият клас фиксира алгоритъма (`final public function execute()`), а наследниците имплементират конкретните `abstract protected` стъпки.
2. **`final` върху клас и метод:** Предотвратява нежелано наследяване или презаписване на критични инварианти. От PHP 8.0 `private` методите не участват в наследяването и маркирането им като `private final` издава warning (изключение е `private final function __construct()`).
3. **`final public const` (PHP 8.1+) и типизирани константи (PHP 8.3+):** Позволяват базовият клас да заключи както стойността (`final`), така и типа (`public const string`) на константа, така че наследник да не може да я подмени.

---

## 3. Чести капани при наследяване

* **Конструкторът на родителя не се извиква автоматично:** Ако наследникът дефинира собствен `__construct()`, PHP **не** извиква `parent::__construct()` сам — трябва да го напишете изрично, иначе `protected`/`private` свойствата на родителя остават неинициализирани (`Error: Typed property ... must not be accessed before initialization`).
* **`new static()` в базов клас без `abstract` конструктор:** Ако базовият клас извиква `new static($arg)`, а наследникът промени сигнатурата на `__construct()` с допълнителен задължителен параметър, кодът гърми чак по време на изпълнение с `ArgumentCountError`. Когато ползвате `new static()`, фиксирайте сигнатурата на конструктора чрез `abstract public function __construct(...)` в родителя.
* **Презаписване на `private` метод:** `private` метод в наследник със същото име не презаписва родителския — базовият клас продължава да вика собствения си `private` вариант.

---

[⬅️ Предишна](02-01-01-Encapsulation-Visibility-And-Invariants-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-01-Inheritance-Final-Abstract-And-LSB-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
