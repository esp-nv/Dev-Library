[⬅️ Предишна](05-00-Intro-To-Symfony-7-Enterprise-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-01-01-DI-Container-Autowiring-And-Compiler-Passes-CheatSheet.md)

---

# 🐘 05-01-00. DI Container, Autowiring, Attributes & Compiler Passes — Теория & Капани

**Резюме:** Как работи компилираният **Dependency Injection** контейнер в **Symfony 7**, кога да използвате PHP 8 атрибутите `#[Autowire]`, `#[AutoconfigureTag]` и `#[AutowireIterator]` вместо ръчен YAML, и как **Compiler Pass** позволява валидация и автоматично свързване на стратегии по време на компилация на кеша.

---

## 1. Компилация на контейнера в Symfony 7

За разлика от динамичните контейнери, които правят Reflection при всяка HTTP заявка, Symfony компилира графа от услуги в чист генериран PHP код още при `cache:warmup`:

```text
services.yaml + PHP атрибути ─► ContainerBuilder ─► Compiler Passes ─► Генериран PHP контейнер
                                                          │
                                                          ▼
                                            Валидация на цикли, тагове и типове
```

Този модел хваща липсващи зависимости, циклични връзки и невалидни аргументи още при build/deploy, преди приложението да приеме реален трафик.

---

## 2. Избор на механизъм за свързване на зависимости

| Механизъм | Кога се използва | Предимство |
| :--- | :--- | :--- |
| **Autowiring по тип** | Една имплементация на интерфейс | Нулева конфигурация |
| **`#[Autowire(env: ...)]` / `#[Autowire(param: ...)]`** | Скаларни настройки, env променливи или конкретно service ID | Декларативно до самия параметър в конструктора |
| **`#[AutoconfigureTag]` + `#[AutowireIterator]`** | Разширяем списък от стратегии (напр. платежни доставчици, експортери) | Добавянето на нов клас не изисква редакция на централния регистър |
| **`CompilerPassInterface`** | Когато трябва да проверите уникалност на ключове, да пренаредите дефиниции или да премахнете услуги при build | Пълен достъп до `ContainerBuilder` преди генерирането на кода |

---

## 3. Чести капани при DI в Symfony 7

* **Инжектиране на `ContainerInterface` или `ParameterBagInterface` вместо конкретни стойности:** Скрива реалните зависимости на класа и усложнява unit тестовете. Подавайте конкретните параметри през `#[Autowire('%app.webhook_ttl%')]`.
* **Инстанциране на всички стратегии при лека заявка:** Ако имате 8 тежки имплементации и избирате само една по ключ, използвайте `#[AutowireLocator('app.payment_gateway', indexAttribute: 'code')]` (мързеливо зареждане) вместо `#[AutowireIterator]`.
* **Забравена регистрация на `CompilerPassInterface`:** Класът не се открива автоматично само защото имплементира `CompilerPassInterface` — добавете `$container->addCompilerPass(new ...)` в `Kernel::build()` (или в Bundle класа).
* **Държане на състояние за текущата заявка в singleton услуга:** Всички услуги в Symfony са споделени по подразбиране. При **FrankenPHP** / **RoadRunner** или **Messenger** worker-и полета като `$this->currentUser` изтичат между заявките; имплементирайте `ResetInterface` само ако наистина държите вътрешен кеш.

---

[⬅️ Предишна](05-00-Intro-To-Symfony-7-Enterprise-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-01-01-DI-Container-Autowiring-And-Compiler-Passes-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
