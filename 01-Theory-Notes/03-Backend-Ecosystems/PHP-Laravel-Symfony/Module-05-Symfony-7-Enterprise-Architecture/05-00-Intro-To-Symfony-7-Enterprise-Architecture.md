[⬅️ Предишна](../Module-04-Laravel-11-Full-Stack-And-API-Architecture/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-01-00-DI-Container-Autowiring-And-Compiler-Passes.md)

---

# 🐘 05-00. Въведение в Symfony 7 Enterprise Architecture (`PHP 8.3+`)

**Резюме:** Как да проектирате модулни, строго типизирани приложения със **Symfony 7** — от компилиран **Dependency Injection** контейнер и **Messenger** шина за команди/събития до **Console** команди, **Security** voters и **Workflow** машини на състоянията.

---

## 1. Поток на една заявка и команда в Symfony 7

```text
HTTP / CLI Вход ─► HttpKernel / Console Application
                        │
                        ▼
             Security Firewall + Voters (автентикация и фини права по ресурс)
                        │
                        ▼
             Controller / Command (тънък слой, #[MapRequestPayload])
                        │
                        ▼
             Messenger MessageBus (Command / Event ─► middleware ─► Handler)
                        │
                        ▼
             Domain Service + Workflow (валидни преходи на състояния)
```

---

## 2. Пътна карта на Module 05

1. **`05-01` — DI Container, Autowiring, Attributes & Compiler Passes:** Компилиран контейнер, `#[Autowire]`, `#[AutoconfigureTag]`, `#[TaggedIterator]` и събиране на стратегии без ръчна регистрация.
2. **`05-02` — Symfony Messenger: Buses, Middleware & Transports:** Разделяне на `command.bus`, `query.bus` и `event.bus`, `#[AsMessageHandler]`, Doctrine транзакционен middleware и маршрутизация към `async` / `failed` транспорт.
3. **`05-03` — Symfony Console: Commands, IO, Signals & Exit Codes:** Типизирани команди с `#[AsCommand]`, `SymfonyStyle`, обработка на `SIGTERM`/`SIGINT` (`SignalableCommandInterface`) и коректни exit кодове (`Command::SUCCESS`, `Command::FAILURE`).
4. **`05-04` — Symfony Security: Authenticators, Firewalls & Voters:** Stateless API автентикация, разделяне на роли от ресурсна логика чрез `Voter` класове и защита от privilege escalation.
5. **`05-05` — Symfony Workflow: State Machines, Guards & Audit Trails:** Декларативни преходи (`places` и `transitions`), блокиране на невалидни промени чрез `#[AsGuardListener]` и запис на одит събития при преход.

---

## 3. Базови архитектурни правила за Symfony 7

* **Дръжте контролерите и Console командите тънки:** Един контролер приема заявката (напр. през `#[MapRequestPayload]`), проверява право през `Voter` (`$this->denyAccessUnlessGranted(...)`), изпраща команда по `MessageBusInterface` и връща отговор.
* **Предпочитайте атрибути и интерфейси пред service locator-и:** Инжектирайте зависимостите през конструктора; избягвайте наследяване на `AbstractController` в домейн услуги или инжектиране на целия `ContainerInterface`.
* **Отделяйте синхронните промени от страничните ефекти:** Изпращайте домейн събития (`event.bus`) към асинхронен транспорт едва след успешен `commit` на транзакцията.

---

[⬅️ Предишна](../Module-04-Laravel-11-Full-Stack-And-API-Architecture/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-01-00-DI-Container-Autowiring-And-Compiler-Passes.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
