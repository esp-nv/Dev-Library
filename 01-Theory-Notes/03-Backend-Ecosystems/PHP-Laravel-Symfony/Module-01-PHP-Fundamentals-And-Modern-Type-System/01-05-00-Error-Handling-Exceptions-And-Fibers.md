[⬅️ Предишна](01-04-01-Classes-Readonly-Enums-And-Attributes-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-05-01-Error-Handling-Exceptions-And-Fibers-CheatSheet.md)

---

# 🐘 01-05-00. Error Handling, Exceptions & `Fiber` — Теория & Капани

**Резюме:** Как е изградена йерархията на грешките в **PHP 8.3+** (`Throwable`, `Error` и `Exception`), как работят multi-catch блоковете, `finally` и запазването на причината (`$previous`), както и как кооперативните **Fibers** (`\Fiber`, PHP 8.1+) позволяват прекъсване и възобновяване на стек без блокиране на event loop-а.

---

## 1. Йерархията `Throwable`: `Error` срещу `Exception`

В PHP потребителските класове не могат да имплементират `\Throwable` директно — наследяват `\Exception` (или SPL подклас като `\RuntimeException`, `\InvalidArgumentException`, `\DomainException`). Вътрешните грешки на Zend Engine наследяват `\Error`:

```text
Throwable (interface)
├── Error (грешки на езика и runtime-а)
│   ├── TypeError
│   │   └── ArgumentCountError
│   ├── ValueError
│   ├── ArithmeticError
│   │   └── DivisionByZeroError
│   ├── ParseError
│   └── UnhandledMatchError
└── Exception (приложни и домейн изключения)
    ├── LogicException (бъг в кода: InvalidArgumentException, DomainException, OutOfRangeException)
    └── RuntimeException (външен срив: мрежа, файл, база данни, заключване)
```

Практически правила и капани при `try` / `catch` / `finally`:

1. **Multi-catch и catch без променлива (PHP 8.0+):** Синтаксисът `catch (TimeoutException|ConnectionException)` хваща няколко несвързани типа в един блок без излишна променлива `$e`.
2. **Не губете оригиналния stack trace:** Когато обвивате техническа грешка в домейн изключение, винаги подавайте оригиналния обект като трети аргумент `$previous`: `throw new PaymentFailedException('Плащането отказа.', 0, $e);`.
3. **Капанът с `return` във `finally`:** Блокът `finally` се изпълнява винаги преди излизане от метода. Ако сложите `return` вътре във `finally`, той тихо презаписва върнатата стойност или **поглъща** хвърленото изключение от `try`/`catch`.
4. **Класически warnings/notices не се хващат от `catch (\Throwable)`:** Функции от стандартната библиотека (напр. `fopen()` при липсващ файл) излъчват `E_WARNING`, освен ако не ползвате флагове като `JSON_THROW_ON_ERROR` или собствен `set_error_handler()`, който преобразува грешката в `\ErrorException`.

---

## 2. Кооперативна многозадачност с `Fiber` (PHP 8.1+)

`\Fiber` представлява лек, изолиран call stack, който може да спре изпълнението си на произволна дълбочина чрез `Fiber::suspend($value)` и по-късно да бъде възобновен отвън с `$fiber->resume($result)` или прекъснат с изключение чрез `$fiber->throw($exception)`:

| Характеристика | `\Generator` (`yield`) | `\Fiber` (`Fiber::suspend()`) | OS нишка / процес |
| :--- | :--- | :--- | :--- |
| **Дълбочина на прекъсване** | Само директно в тялото на генератора | Навсякъде надолу в стека от извиквания | Навсякъде (преемптивно от ОС) |
| **Планиране** | Кооперативно (управлява се от извикващия) | Кооперативно (управлява се от scheduler / event loop) | Преемптивно (от ядрото на ОС) |
| **Типична употреба** | Поточно четене и трансформации | Async I/O библиотеки (Revolt, Amp, ReactPHP) | Тежки CPU изчисления |

Важен капан: сам по себе си `\Fiber` **не прави** блокиращи функции като `sleep()` или стандартен `curl_exec()` асинхронни. Той е ниско ниво примитив, върху който event loop библиотеките изграждат неблокиращо I/O. Извикването на `Fiber::suspend()` извън активен `Fiber` хвърля `\FiberError`.

---

[⬅️ Предишна](01-04-01-Classes-Readonly-Enums-And-Attributes-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-05-01-Error-Handling-Exceptions-And-Fibers-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
