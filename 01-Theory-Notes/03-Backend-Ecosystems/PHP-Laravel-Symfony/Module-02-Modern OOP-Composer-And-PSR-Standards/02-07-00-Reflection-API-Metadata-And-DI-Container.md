[⬅️ Предишна](02-06-01-Magic-Methods-And-Serialization-Traps-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-07-01-Reflection-API-Metadata-And-DI-Container-CheatSheet.md)

---

# 🐘 02-07-00. Reflection API, Metadata & DI Container — Теория & Капани

**Резюме:** Как работят **Reflection API** (`ReflectionClass`, `ReflectionParameter`, `ReflectionNamedType`, `ReflectionUnionType`, `ReflectionIntersectionType`) и нативното **autowiring** в **PHP 8.3+** Dependency Injection контейнерите (по стандарта **PSR-11** `ContainerInterface`), както и как да избегнете циклични зависимости и излишен runtime overhead.

---

## 1. Йерархията `ReflectionType` при autowiring

Когато DI контейнерът инспектира конструктора на даден клас чрез `(new ReflectionClass($id))->getConstructor()`, свойството `$parameter->getType()` може да върне три различни подкласа на `\ReflectionType` (или `null`, ако параметърът няма тип):

| Клас | Кога се връща | Как се обработва от контейнера |
| :--- | :--- | :--- |
| **`ReflectionNamedType`** | Единичен тип (`LoggerInterface`, `?Clock`, `int`, `array`) | При `!$type->isBuiltin()` се резолвира услугата `$type->getName()`; при скалар се търси стойност по подразбиране или изрично обвързване |
| **`ReflectionUnionType`** | Union тип (`CacheInterface\|NullCache`) | Обхожда `$type->getTypes()` по ред и избира първия регистриран кандидат (или пада към default стойност) |
| **`ReflectionIntersectionType`** | Intersection тип (`Reader&Writer`) | Проверява дали регистрираната услуга удовлетворява всички съставни типове |

Важен детайл за `ReflectionNamedType::getName()`: при `self` или `parent` като тип на параметър `getName()` връща буквално низа `'self'` или `'parent'`, а не пълното име на класа. Преди подаване към контейнера го нормализирайте през `$parameter->getDeclaringClass()?->getName()` (или `getParentClass()?->getName()`).

---

## 2. Как работи един PSR-11 DI контейнер под капака

1. **Регистър на обвързвания (bindings) и споделени инстанции (singletons):** Картата `interface/id => concrete class | Closure` указва как се създава услугата, а вторият масив пази вече създадените singleton инстанции за текущия жизнен цикъл.
2. **Детекция на циклични зависимости (`A -> B -> A`):** Поддържайте стек `$resolving[$id] = true` по време на рекурсивното изграждане и го изчиствайте във `finally`. Без тази проверка цикълът удря лимита на стека или паметта с трудно четима фатална грешка.
3. **Избягване на Service Locator анти-шаблона:** Инжектирайте конкретните зависимости директно в конструктора, вместо да подавате целия `ContainerInterface` в бизнес сървисите (изключение са фабрики, команди и рутери на най-горния слой).

---

## 3. Чести капани при Reflection в продукция

* **Reflection на всяка HTTP заявка без кеш:** Инспекцията на стотици класове на всяка заявка добавя забележима латентност. Продукционните контейнери (Symfony DI, Laravel с кеширани планове) компилират графа на зависимостите веднъж при build/deploy.
* **Пропускане на `isInstantiable()`:** Опит за `newInstanceArgs()` върху `interface`, `abstract class`, `enum` или клас с `private __construct()` хвърля `ReflectionException`. Проверявайте `$ref->isInstantiable()` преди инстанциране.
* **Неправилна проверка за `isOptional()` при nullable параметри:** Параметър `public function __construct(?LoggerInterface $logger)` (без `= null`) има `allowsNull() === true`, но `isOptional() === false` — PHP изисква подаването на `null` като изричен аргумент.

---

[⬅️ Предишна](02-06-01-Magic-Methods-And-Serialization-Traps-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-07-01-Reflection-API-Metadata-And-DI-Container-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
