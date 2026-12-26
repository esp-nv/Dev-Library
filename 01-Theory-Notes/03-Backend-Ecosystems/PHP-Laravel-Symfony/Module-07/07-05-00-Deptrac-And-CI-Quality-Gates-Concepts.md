[⬅️ 07-04-01. Rector Automated Refactoring CheatSheet](07-04-01-Rector-Automated-Refactoring-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-05-01. Deptrac Architecture & CI Quality Gates CheatSheet](07-05-01-Deptrac-Architecture-And-CI-Quality-Gates-CheatSheet.md)

---

# 07-05-00. Deptrac & CI Quality Gates: Концепции

**Цел:** Превръщане на архитектурните правила между слоевете в автоматична проверка, която не позволява на инфраструктурни детайли (ORM, HTTP клиенти, рамки) да изтичат в домейн модела.

## 1. Посока на позволените зависимости

```text
   ┌──────────────────┐
   │  Infrastructure  │   (PDO, Doctrine, HTTP контролери, Redis, Messenger)
   └────────┬─────────┘
            │ може да използва
            ▼
   ┌──────────────────┐
   │   Application    │   (Use cases, command/query handlers, транзакции)
   └────────┬─────────┘
            │ може да използва
            ▼
   ┌──────────────────┐
   │      Domain      │   (Entities, Value Objects, Domain Events, Repository интерфейси)
   └──────────────────┘
            ✕ забранена обратна зависимост към Application / Infrastructure!
```

## 2. Как Deptrac спира архитектурната ерозия
* **Проверка по реални токени:** Deptrac сканира `use` декларациите, type hints, `new` извикванията, атрибутите и наследяването.
* **`--fail-on-uncovered`:** Гарантира, че нов клас в нова подпапка не остава извън правилата незабелязано.
* **Един договор между локалната машина и CI:** Всяка проверка в GitHub Actions / GitLab CI извиква директно `composer` скрипт, за да може грешката да се възпроизведе с една команда локално.

---

[⬅️ 07-04-01. Rector Automated Refactoring CheatSheet](07-04-01-Rector-Automated-Refactoring-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-05-01. Deptrac Architecture & CI Quality Gates CheatSheet](07-05-01-Deptrac-Architecture-And-CI-Quality-Gates-CheatSheet.md)

© 2026 Dev-Library / 07-05-00. Deptrac & CI Quality Gates: Концепции
