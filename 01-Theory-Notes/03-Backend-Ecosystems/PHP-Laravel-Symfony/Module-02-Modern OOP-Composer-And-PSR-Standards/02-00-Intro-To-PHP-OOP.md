[⬅️ Предишна](01-99-Interview-QA-Traps-And-Debugging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-01-00-Encapsulation-Visibility-And-Invariants.md)

---

# 🐘 02-00. Intro to PHP 8.3+ OOP — Архитектурна Пътна Карта

**Резюме:** Как обектно-ориентираният модел на **PHP 8.3+** съчетава класически единичен inheritance, интерфейси, `trait` хоризонтална композиция, `readonly` класове, типизирани константи (PHP 8.3) и късно статично обвързване (**Late Static Binding — `static::`**), сравнено директно с **C# (.NET)** и **Java 21+**.

---

## 1. Обектният модел на PHP 8.3+ спрямо C# и Java

| Концепция | PHP 8.3+ | C# (.NET) | Java 21+ |
| :--- | :--- | :--- | :--- |
| **Видимост на членове** | `public`, `protected`, `private` (на ниво **клас**, не само инстанция) | `public`, `protected`, `private`, `internal` | `public`, `protected`, `private`, package-private |
| **Наследяване** | Единично (`extends`); забрана с `final` | Единично; забрана с `sealed` | Единично; забрана с `final` |
| **Множествени контракти** | `implements A, B, C` + Intersection типове `A&B` | `interface` + default методи | `interface` + `default`/`static` методи |
| **Хоризонтално споделяне** | `trait` (copy-paste в класа при компилация) | Extension методи / default интерфейси | Default интерфейс методи |
| **Имутабилен модел** | `final readonly class` | `public sealed record` | `public record` |
| **Типизирани константи** | `public const int LIMIT = 100;` (PHP 8.3) | `public const int Limit = 100;` | `public static final int LIMIT = 100;` |
| **Статично полиморфно извикване** | `static::class` / `new static()` (LSB) | Generic/virtual фабрики | Статични фабрики (няма LSB) |

Ключова архитектурна разлика: в PHP видимостта `private` е **на ниво клас** — две различни инстанции на един и същ клас (`$a` и `$b`) могат да четат директно `private` свойствата си (напр. при `$moneyA->equals($moneyB)`).

---

## 2. Композиция пред наследяване и кога се ползва `trait`

1. **По подразбиране класовете са `final`:** Отваряйте клас за наследяване само когато има ясна точка на разширение и документирани инварианти за наследниците. Това предотвратява крехки базови класове (fragile base class).
2. **Интерфейси за зависимости, `abstract` класове за общ жизнен цикъл:** Сървиси, репозиторита и адаптери зависят от `interface`, за да се подменят лесно в тестове и DI контейнера (Laravel / Symfony).
3. **Внимателно с `trait`:** `trait` не дефинира тип (не можете да напишете `function handle(AuditableTrait $x)`). Ползвайте го само за малка, безсъстоятелна техническа механика; за бизнес поведение предпочитайте инжектиран колаборатор.

---

## 3. Пътна карта на Module 02

| Номер | Тема | Файлове |
| :--- | :--- | :--- |
| **02-01** | Encapsulation, Visibility & Domain Invariants | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **02-02** | Inheritance, `final`, `abstract` & Late Static Binding (`static::`) | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **02-03** | Interfaces, Traits & Conflict Resolution (`insteadof` / `as`) | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **02-04** | Polymorphism, Variance (Covariance / Contravariance) & Value Objects | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **02-05** | SOLID Principles in Modern PHP 8.3+ | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **02-06** | Magic Methods (`__get`, `__call`, `__invoke`, `__serialize`) & Капани | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **02-07** | Reflection API, Metadata & Dependency Injection Container | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |
| **02-08** | Design Patterns in PHP (Strategy, Factory, Decorator, Specification) | `-00` Теория & Капани · `-01` Syntax & Cheat Sheet |

---

[⬅️ Предишна](01-99-Interview-QA-Traps-And-Debugging.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-01-00-Encapsulation-Visibility-And-Invariants.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
