[⬅️ 07-03-01. PHPStan & Psalm Strict Types CheatSheet](07-03-01-PHPStan-And-Psalm-Strict-Types-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-04-01. Rector Automated Refactoring CheatSheet](07-04-01-Rector-Automated-Refactoring-CheatSheet.md)

---

# 07-04-00. Rector: Концепции за автоматизиран AST рефакторинг

**Цел:** Безопасна и повторяема модернизация на големи PHP кодови бази (constructor property promotion, `readonly` класове, атрибути, премахване на мъртъв код и надграждане на PHP/Symfony/Laravel версии).

## 1. Как работи Rector под капака

```text
PHP файл ──► AST парсер (nikic/php-parser) + PHPStan типове
                 │
                 ▼
         Прилагане на конфигурираните Rector правила
                 │
                 ▼
         Презапис само на променените възли (запазва останалия код)
                 │
                 ▼
         php-cs-fixer + phpstan + phpunit (задължителна проверка)
```

## 2. Разлика между трите инструмента за код

| Инструмент | Променя ли файловете | Какво решава |
| :--- | :--- | :--- |
| **`PHP-CS-Fixer`** | Да | Интервали, импорти, запетаи и PER-CS форматиране |
| **`PHPStan` / `Psalm`** | Не | Докладва типови и логически грешки |
| **`Rector`** | Да | Структурен рефакторинг на AST дървото и миграции между версии |

## 3. Безопасен работен процес в екип
1. **Едно множество правила на PR:** Пусни първо `deadCode`, в отделен PR `typeDeclarations`, и чак след това `php83` — така ревюто е кратко и ясно.
2. **Не смесвай Rector с бизнес промени:** Когато целият diff е автоматично генериран, грешка при преглед се забелязва веднага.
3. **В CI винаги `--dry-run`:** CI проверява дали новият код спазва същите правила и спира merge при несъответствие, без да редактира файлове тихо.

---

[⬅️ 07-03-01. PHPStan & Psalm Strict Types CheatSheet](07-03-01-PHPStan-And-Psalm-Strict-Types-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-04-01. Rector Automated Refactoring CheatSheet](07-04-01-Rector-Automated-Refactoring-CheatSheet.md)

© 2026 Dev-Library / 07-04-00. Rector: Концепции за автоматизиран AST рефакторинг
