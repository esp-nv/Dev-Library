[⬅️ Предишна](01-07-01-Files-Streams-And-SPL-Structures-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-08-01-Namespaces-Autoloading-And-Composer-CheatSheet.md)

---

# 🐘 01-08-00. Namespaces, Autoloading (PSR-4) & Composer — Теория & Капани

**Резюме:** Как PHP разрешава имената на класове, функции и константи в `namespace`, как стандартът **PSR-4** и стекът `spl_autoload_register()` зареждат файлове при поискване, както и как **Composer** управлява зависимостите, `composer.lock`, оптимизацията на classmap-а и продукционния build.

---

## 1. Разрешаване на имена в `namespace`

В PHP пространствата от имена (`namespace`) организират класове, интерфейси, trait-ове, `enum`-и, функции и константи. Начинът на търсене зависи от вида на символа:

| Вид символ | Без `use` и без водещ `\` | С водещ `\` (`\strlen`) | При липса в текущия `namespace` |
| :--- | :--- | :--- | :--- |
| **Клас / Интерфейс / Enum** | Търси се **само** в текущия `namespace` | Търси се в глобалния `namespace` | Хвърля `Error: Class "..." not found` |
| **Функция** | Първо текущия `namespace`, после глобалния | Директно в глобалния (позволява специални opcode оптимизации в Zend Engine) | Преминава към глобалния `namespace` |
| **Константа** | Първо текущия `namespace`, после глобалния | Директно в глобалния | Преминава към глобалния `namespace` |

Практически детайл: `use` декларациите са **чисто compile-time псевдоними** на ниво текущ файл. Те не зареждат файлове и не се наследяват от `include`/`require` файлове.

---

## 2. PSR-4 Autoloading и `spl_autoload_register()`

Вместо ръчни вериги от `require_once`, PHP извиква регистрираните функции в опашката `spl_autoload_register()` в момента, в който кодът за пръв път докосне непознат клас, интерфейс, trait или `enum`:

```text
App\Domain\Orders\OrderId
 │         └─ относителен клас: Orders\OrderId  ──►  Orders/OrderId.php
 └─ PSR-4 префикс: App\Domain\  ──►  src/Domain/
                                      Резултат: src/Domain/Orders/OrderId.php
```

Капани при PSR-4 и Linux файлови системи:

1. **Чувствителност към главни и малки букви:** На Windows и macOS (по подразбиране) `orderId.php` се намира вместо `OrderId.php`, но в Linux контейнер autoload-ът се проваля с `Class not found`. Името на файла и поддиректориите трябва да съвпадат 1:1 с регистъра на `namespace`-а и класа.
2. **PSR-4 не зарежда самостоятелни функции и константи:** Файлове с helper функции се добавят в секцията `autoload.files` на `composer.json` и се зареждат при всяка заявка.
3. **Един клас на файл:** Поставянето на два класа в един файл чупи автоматичното откриване за втория клас, докато първият не бъде зареден.

---

## 3. Composer: зависимости, `composer.lock` и продукционен classmap

| Елемент / Команда | Предназначение | Правило за продукция |
| :--- | :--- | :--- |
| **`composer.json`** | Декларира диапазони на версии (`^`, `~`), PHP платформа и PSR-4 мапинг | Комитва се винаги в Git |
| **`composer.lock`** | Заключва точните версии и контролни суми на всички преки и транзитивни пакети | Комитва се за приложения; в CI/CD се пуска `composer install`, не `update` |
| **`--no-dev`** | Пропуска тестови и debug пакети (`require-dev`) | Задължително при сглобяване на Docker образ |
| **`--classmap-authoritative`** (`-a`) | Генерира пълен масив `Клас => файл` и спира проверките по диска (`file_exists`) | Намалява I/O при всяка заявка; след добавяне на нов файл изисква rebuild |
| **`config.platform.php`** | Фиксира целевата PHP версия при резолване на пакети | Предпазва от инсталиране на пакет, несъвместим с продукционния runtime |

---

[⬅️ Предишна](01-07-01-Files-Streams-And-SPL-Structures-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-08-01-Namespaces-Autoloading-And-Composer-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
