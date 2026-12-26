[⬅️ 07-98. PHP Testing, Static Analysis & Quality Gates Common Errors, Edge Cases & Fixes](07-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md)

---

# 07-99. PHP Testing, Static Analysis & Quality Gates Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Подготовка за технически интервюта по качество на PHP кода (**PHPUnit**, **PHPStan**, **Rector**, **Deptrac**, тестови двойници), скрити капани и практическо диагностициране на падащи и бавни тестове.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани (Мокване на чужд код, 100% line coverage без assertions, скрит ред на тестовете)](#2-скрити-капани-мокване-на-чужд-код-100-line-coverage-без-assertions-скрит-ред-на-тестовете)
* [3. Debugging & Profiling Techniques (`--filter`, `--order-by=random`, `--debug-types`)](#3-debugging--profiling-techniques---filter---order-byrandom---debug-types)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Каква е разликата между **Stub**, **Fake** и **Mock**?“*
   * **Отговор:** **Stub** връща предварително зададени отговори; **Fake** е работеща олекотена реализация (напр. in-memory repository); **Mock** проверява взаимодействията (дали и с какви аргументи е извикан метод).

2. **Въпрос:** *„Как въвеждаш **PHPStan** в стар проект с хиляди съществуващи грешки?“*
   * **Отговор:** Стартираш на ниско ниво или генерираш `phpstan-baseline.neon` за текущия дълг, пускаш проверката задължително в CI за всеки нов PR и поетапно вдигаш нивото, като чистиш baseline-а по модули.

3. **Въпрос:** *„Каква е ролята на **Rector** спрямо **PHPStan** и **PHP-CS-Fixer**?“*
   * **Отговор:** PHP-CS-Fixer форматира стила, PHPStan намира типови и логически несъответствия без да пипа кода, а Rector автоматично трансформира AST дървото за миграции между версии и рефакторинг.

4. **Въпрос:** *„Защо пускаме тестовете с `--order-by=random`?“*
   * **Отговор:** За да хванем скрити зависимости между тестове (споделено статично състояние, неизтрити редове в БД или променени глобални променливи), които иначе се появяват случайно в CI.

5. **Въпрос:** *„Кога предпочиташ интеграционен тест пред unit тест с мокове?“*
   * **Отговор:** При SQL заявки, миграции, транзакции, сериализация и HTTP маршрути — там мокването на repository или клиент проверява собствените ти предположения, а не реалния договор.

6. **Въпрос:** *„Защо **100% code coverage** не гарантира липса на бъгове?“*
   * **Отговор:** Покритието измерва само кои редове са минали при изпълнение, но не и дали граничните условия, изключенията и бизнес инвариантите са проверени с точни assertions.

---

## 2. СКРИТИ КАПАНИ (МОКВАНЕ НА ЧУЖД КОД, 100% LINE COVERAGE БЕЗ ASSERTIONS, СКРИТ РЕД НА ТЕСТОВЕТЕ)

1. **Мокване директно на `PDO` или `EntityManager`:**
   * Вързва теста към вътрешния ред на извикванията и се чупи при всеки безопасен рефакторинг. Тествай repository класа срещу реална тестова БД.
2. **Подтискане на PHPStan грешки с `@phpstan-ignore` без причина:**
   * Използвай `@phpstan-ignore` само с конкретен идентификатор на правилото и кратък коментар защо типът е гарантиран извън анализатора.
3. **Забравен `--dry-run` за Rector и PHP-CS-Fixer в CI:**
   * В CI стъпката трябва да проверява и да връща ненулев exit code при разлика, вместо да променя файлове тихо.

---

## 3. DEBUGGING & PROFILING TECHNIQUES (`--FILTER`, `--ORDER-BY=RANDOM`, `--DEBUG-TYPES`)

```bash
# Възпроизвеждане на тест, който зависи от реда на изпълнение
vendor/bin/phpunit --order-by=random --random-order-seed=1735200000

# Изолирано пускане на един тест метод
vendor/bin/phpunit --filter=testAppliesPercentageDiscount

# Проверка какъв тип вижда PHPStan на конкретен ред (чрез \PHPStan\dumpType(\$var))
vendor/bin/phpstan analyse src/Domain/Invoice.php --level=8
```

---

[⬅️ 07-98. PHP Testing, Static Analysis & Quality Gates Common Errors, Edge Cases & Fixes](07-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md)

© 2026 Dev-Library / 07-99. PHP Testing, Static Analysis & Quality Gates Interview Q&A, Скрити Капани & Debugging Techniques
