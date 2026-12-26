[⬅️ 05-98. Symfony 7 Enterprise Architecture Common Errors, Edge Cases & Fixes](05-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md)

---

# 05-99. Symfony 7 Enterprise Architecture Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Подготовка за технически интервюта по **Symfony 7** (DI контейнер, `CompilerPass`, `Messenger`, `Security Voter`, `Workflow`), критични подводни камъни и ежедневни `bin/console` команди за диагностика.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани (Забравен `bus:` атрибут, `Voter` стратегия, stateful услуги в worker)](#2-скрити-капани-забравен-bus-атрибут-voter-стратегия-stateful-услуги-в-worker)
* [3. Debugging & Profiling Techniques (`debug:container`, `debug:messenger`, `workflow:dump`)](#3-debugging--profiling-techniques-debugcontainer-debugmessenger-workflowdump)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Кога използваш `CompilerPass` вместо обикновено `#[AutowireIterator]` или `#[AutowireLocator]`?“*
   * **Отговор:** Атрибутите покриват 95% от случаите за събиране на стратегии. `CompilerPass` е нужен, когато модифицираш дефиниции на услуги по време на компилация (напр. динамично подреждане по приоритет, премахване на неизползвани дефиниции или регистриране на условни декоратори).

2. **Въпрос:** *„Защо разделяме Messenger на `command.bus`, `query.bus` и `event.bus`?“*
   * **Отговор:** Защото всяка шина има различен договор и middleware: `command.bus` има точно един handler и транзакция, `query.bus` не променя състояние и връща резултат през `HandledStamp`, а `event.bus` допуска 0..N handler-и и изпраща асинхронните реакции след `COMMIT`.

3. **Въпрос:** *„Каква е разликата между `state_machine` и `workflow` в `symfony/workflow`?“*
   * **Отговор:** При `state_machine` обектът е в точно едно състояние в даден момент (напр. фактура: `draft` -> `issued`). При `workflow` (Petri net) обектът може да е едновременно в няколко паралелни състояния.

4. **Въпрос:** *„Как работят стратегиите за гласуване на `Voter`-ите (`affirmative`, `consensus`, `unanimous`)?“*
   * **Отговор:** По подразбиране Symfony използва `affirmative` — достатъчно е поне един `Voter` да върне `ACCESS_GRANTED`. При `unanimous` нито един `Voter` не трябва да откаже достъп, ако поне един е гласувал.

5. **Въпрос:** *„Защо `ResetInterface` е важен при Symfony Messenger?“*
   * **Отговор:** В дългоживеещ worker контейнерът не се пресъздава за всяко съобщение. След всяко съобщение Symfony извиква `services_resetter`, който нулира услугите с `ResetInterface` (напр. локални кешове, логове, `EntityManager`).

6. **Въпрос:** *„Как връщаш резултат от `query.bus`?“*
   * **Отговор:** Използваш `HandleTrait` (`$this->handle($query)`) или четеш последния `HandledStamp` от върнатия `Envelope`.

---

## 2. СКРИТИ КАПАНИ (ЗАБРАВЕН `BUS:` АТРИБУТ, `VOTER` СТРАТЕГИЯ, STATEFUL УСЛУГИ В WORKER)

1. **Handler, регистриран на грешната шина:**
   * При конфигурация с няколко шини винаги посочвай изрично `#[AsMessageHandler(bus: 'command.bus')]`, за да не се закачи handler-ът към `default_bus` по погрешка.
2. **Връщане на `false` вместо `ACCESS_ABSTAIN`:**
   * Наследяването на базовия `Voter` клас автоматично връща `ACCESS_ABSTAIN`, когато `supports()` е `false`. Ако имплементираш `VoterInterface` директно и върнеш `ACCESS_DENIED`, чупиш `unanimous` стратегията.
3. **Кеширане на `Request` в конструктор на услуга:**
   * Вместо да инжектираш `Request` директно, инжектирай `RequestStack` и чети текущата заявка вътре в метода.

---

## 3. DEBUGGING & PROFILING TECHNIQUES (`DEBUG:CONTAINER`, `DEBUG:MESSENGER`, `WORKFLOW:DUMP`)

```bash
# Проверка на tagged услуги и autowiring
bin/console debug:container --tag=app.export_formatter
bin/console debug:autowiring ExportFormatterInterface

# Проверка на всички Messenger шини, съобщения и handler-и
bin/console debug:messenger

# Проверка на Security firewall и достъп
bin/console debug:firewall api

# Визуализация на Workflow граф като SVG
bin/console workflow:dump purchase_order | dot -Tsvg -o purchase_order.svg

# Тестове на Module 05
vendor/bin/phpunit tests/SymfonyDi tests/SymfonyMessenger tests/SymfonyConsole tests/SymfonySecurity tests/SymfonyWorkflow
```

---

[⬅️ 05-98. Symfony 7 Enterprise Architecture Common Errors, Edge Cases & Fixes](05-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md)

© 2026 Dev-Library / 05-99. Symfony 7 Enterprise Architecture Interview Q&A, Скрити Капани & Debugging Techniques
