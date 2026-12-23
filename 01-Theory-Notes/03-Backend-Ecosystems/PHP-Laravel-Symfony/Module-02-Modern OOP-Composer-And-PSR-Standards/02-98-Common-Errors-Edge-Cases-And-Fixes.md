[⬅️ Предишна](02-97-Category-Cheat-Sheet-And-Libraries.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-99-Interview-QA-Traps-And-Debugging.md)

---

# 🐘 02-98. OOP Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Резюме:** Каталог на най-честите компилационни и runtime грешки при обектно-ориентирано проектиране в **PHP 8.3+**, точната причина и директното решение.

---

## 1. Класификация по фаза на възникване

| Фаза | Типична грешка / Симптом | Причина | Решение |
| :--- | :--- | :--- | :--- |
| **Compile-time** | `Trait method ... has not been applied, because there are collisions` | Два `trait`-а в един клас дефинират метод с еднакво име | Добавете блок `{ TraitA::m insteadof TraitB; TraitB::m as mAlt; }` |
| **Compile-time** | `Declaration of Child::handle(...) must be compatible with Parent::handle(...)` | Стеснен тип на параметър или разширен върнат тип в наследника (нарушен LSP) | Спазвайте контравариантност за параметри и ковариантност за върнат тип |
| **Compile-time** | `Type of Child::$count must be int (as in class Parent)` | Опит за промяна на типа на наследено свойство | Запазете точния тип на свойството (свойствата са инвариантни) |
| **Compile-time** | `Class Child cannot extend final class Parent` | Наследяване на `final` клас | Използвайте композиция или Decorator около общ интерфейс |
| **Runtime** | `Error: Typed property ... must not be accessed before initialization` | Пропуснато извикване на `parent::__construct()` в наследник | Извикайте `parent::__construct(...)` в конструктора на наследника |
| **Runtime** | `ReflectionException: Class ... is not instantiable` | Опит за autowiring на `interface`, `abstract class` или `enum` | Добавете изрично обвързване в DI контейнера и проверявайте `isInstantiable()` |

---

## 2. Тихи логически грешки и гранични случаи

1. **Сравнение на Value Objects с `===`:** Две инстанции с еднакви стойности връщат `false` при `===`. Добавете изричен метод `equals(self $other): bool`.
2. **Литералният низ `'self'` от `ReflectionNamedType::getName()`:** Когато параметър е типизиран като `self`, Reflection връща `'self'`, а не FQCN. Преобразувайте го чрез `$parameter->getDeclaringClass()?->getName()`.
3. **Заобиколен конструктор при `unserialize()`:** Повредени или остарели кеш записи могат да вкарат невалидни типове в `private` свойства. Повтаряйте проверката на инвариантите вътре в `__unserialize(array $data)`.
4. **Неизвикан `__get()` при `isset($obj->prop)` / `empty($obj->prop)`:** Винаги реализирайте `__isset()` заедно с `__get()`, ако изобщо ползвате динамични свойства.
5. **Плитко копиране при `clone`:** `clone $order` копира референциите към вложените обекти 1:1. Ако вложен обект е мутиращ (например колекция или `\DateTime`), клонирайте го изрично в `__clone()`.

---

[⬅️ Предишна](02-97-Category-Cheat-Sheet-And-Libraries.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
