[⬅️ Предишна](../Module-04-Laravel-11-Full-Stack-And-API-Architecture/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../Module-06-Testing-Async-Runtimes-And-Production-Deployment/06-00-Intro-To-Async-Workers-And-Queues.md)

---

# 🐘 Module 05 — Symfony 7 Enterprise Architecture (`PHP 8.3+`)

**Резюме:** Пълен практически справочник за изграждане на модулни, строго типизирани приложения със **Symfony 7** — от компилиран **Dependency Injection** контейнер и **Messenger** шини до **Console** команди със сигнали, stateless **Security** автентикация и `Voter` класове, както и **Workflow** машини на състоянията с одит дневник.

---

## Съдържание

| Тема | Теория & Капани (`-00`) | Syntax & Cheat Sheet (`-01`) |
| :--- | :--- | :--- |
| **05-00. Въведение** | [05-00-Intro-To-Symfony-7-Enterprise-Architecture.md](05-00-Intro-To-Symfony-7-Enterprise-Architecture.md) | — |
| **05-01. DI Container, Autowiring & Compiler Passes** | [05-01-00-DI-Container-Autowiring-And-Compiler-Passes.md](05-01-00-DI-Container-Autowiring-And-Compiler-Passes.md) | [05-01-01-DI-Container-Autowiring-And-Compiler-Passes-CheatSheet.md](05-01-01-DI-Container-Autowiring-And-Compiler-Passes-CheatSheet.md) |
| **05-02. Symfony Messenger: Buses & Transports** | [05-02-00-Symfony-Messenger-Buses-Middleware-And-Transports.md](05-02-00-Symfony-Messenger-Buses-Middleware-And-Transports.md) | [05-02-01-Symfony-Messenger-Buses-Middleware-And-Transports-CheatSheet.md](05-02-01-Symfony-Messenger-Buses-Middleware-And-Transports-CheatSheet.md) |
| **05-03. Symfony Console: Commands, Signals & Exit Codes** | [05-03-00-Symfony-Console-Commands-IO-Signals-And-Exit-Codes.md](05-03-00-Symfony-Console-Commands-IO-Signals-And-Exit-Codes.md) | [05-03-01-Symfony-Console-Commands-IO-Signals-And-Exit-Codes-CheatSheet.md](05-03-01-Symfony-Console-Commands-IO-Signals-And-Exit-Codes-CheatSheet.md) |
| **05-04. Symfony Security: Authenticators & Voters** | [05-04-00-Symfony-Security-Authenticators-Firewalls-And-Voters.md](05-04-00-Symfony-Security-Authenticators-Firewalls-And-Voters.md) | [05-04-01-Symfony-Security-Authenticators-Firewalls-And-Voters-CheatSheet.md](05-04-01-Symfony-Security-Authenticators-Firewalls-And-Voters-CheatSheet.md) |
| **05-05. Symfony Workflow: State Machines & Audit Trails** | [05-05-00-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails.md](05-05-00-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails.md) | [05-05-01-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails-CheatSheet.md](05-05-01-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails-CheatSheet.md) |


| **05-96** | [Symfony 7 Enterprise Architecture Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)](05-96-Performance-And-Optimizations.md) | `#[AutowireLocator]`, `event.bus` след `COMMIT`, бърз `Voter` и OPcache preload |
| **05-97** | [Symfony 7 Enterprise Architecture Category Cheat Sheet: Пълно обобщение по категории & Библиотеки](05-97-Category-Cheat-Sheet.md) | DI атрибути, 3 Messenger шини, `#[AsCommand]`, Workflow и stateless firewall |
| **05-98** | [Symfony 7 Enterprise Architecture Common Errors, Edge Cases & Fixes (Каталог на грешките)](05-98-Common-Errors-And-Fixes.md) | DI alias, `HandlerFailedException`, poison pill, `ResetInterface` и Workflow |
| **05-99** | [Symfony 7 Enterprise Architecture Interview Q&A, Скрити Капани & Debugging Techniques](05-99-Interview-QA-Traps-And-Debugging.md) | Top 6 Senior въпроса, `bus:` капани, `Voter` стратегии и `bin/console debug:*` |


---

## Бърза проверка на примерите

```bash
vendor/bin/phpunit tests/SymfonyDi tests/SymfonyMessenger tests/SymfonyConsole tests/SymfonySecurity tests/SymfonyWorkflow
```

Всички тестове в модула работят изолирано без стартирано Symfony ядро, директно върху съответните компоненти (`ContainerBuilder`, `StackMiddleware`, `CommandTester`, `UsernamePasswordToken` и `StateMachine`).

---

[⬅️ Предишна](../Module-04-Laravel-11-Full-Stack-And-API-Architecture/README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](../Module-06-Testing-Async-Runtimes-And-Production-Deployment/06-00-Intro-To-Async-Workers-And-Queues.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
