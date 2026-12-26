[⬅️ 07-00. Module 07 Overview: Testing, Static Analysis & Quality Gates](07-00-Testing-Static-Analysis-And-Quality-Gates-Overview.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-01-01. PHPUnit 11 & Pest Testing Strategy CheatSheet](07-01-01-PHPUnit-11-And-Pest-Testing-Strategy-CheatSheet.md)

---

# 07-01-00. PHPUnit 11 & Pest: Концепции и тестова стратегия

**Цел:** Ясно разграничение между видовете тестове, избор между **PHPUnit 11** и **Pest**, правилно използване на тестови двойници и структуриране на тестове, които издържат на рефакторинг.

## 1. Практическа форма на тестовете (Testing Trophy)

```text
          /   E2E (5%)   \          Критични потребителски пътища (checkout, login)
         /----------------\
        / Integration (35%)\        Repository + реална БД, HTTP контролери, Messenger
       /--------------------\
      /     Unit (50%)       \      Чисти Value Objects, калкулатори, state transitions
     /------------------------\
    /  Static Analysis (10%)   \    PHPStan / Psalm + Deptrac върху 100% от кода
```

## 2. PHPUnit 11 срещу Pest

| Критерий | PHPUnit 11 | Pest |
| :--- | :--- | :--- |
| **Стил** | Класове, методи и PHP атрибути (`#[Test]`, `#[DataProvider]`) | Функционални затваряния (`it(...)`, `describe(...)`, `expect(...)`) |
| **Двигател** | Основният стандартен test runner за PHP | Работи директно върху PHPUnit |
| **IDE навигация и рефакторинг** | Отлична поддръжка без специални плъгини | Изисква Pest плъгин за пълно удобство |
| **Най-добър избор** | Корпоративни и дългоживеещи Symfony/PHP проекти | Продуктови екипи и Laravel проекти с фокус върху четимост |

## 3. Тестови двойници (Test Doubles) — кой кога се използва

1. **Dummy:** Подава се само за да удовлетвори сигнатурата на конструктора; никога не се извиква реално.
2. **Stub:** Връща предварително подготвен отговор (напр. фиксиран валутен курс или фиксиран `ClockInterface`), без да проверява колко пъти е извикан.
3. **Fake:** Работеща олекотена реализация на интерфейс (напр. `InMemoryOrderRepository` с PHP масив), която пази състояние в рамките на теста.
4. **Mock:** Проверява взаимодействието на външна граница (напр. че платежният шлюз е извикан точно веднъж със същия `idempotencyKey`).

## 4. Правилото Arrange – Act – Assert
* **Arrange:** Създай минималните валидни обекти за конкретния сценарий чрез малки helper/builder методи.
* **Act:** Изпълни точно едно публично действие.
* **Assert:** Провери наблюдаемото поведение (върната стойност, ново състояние или очаквано изключение), а не частни свойства чрез рефлексия.

---

[⬅️ 07-00. Module 07 Overview: Testing, Static Analysis & Quality Gates](07-00-Testing-Static-Analysis-And-Quality-Gates-Overview.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-01-01. PHPUnit 11 & Pest Testing Strategy CheatSheet](07-01-01-PHPUnit-11-And-Pest-Testing-Strategy-CheatSheet.md)

© 2026 Dev-Library / 07-01-00. PHPUnit 11 & Pest: Концепции и тестова стратегия
