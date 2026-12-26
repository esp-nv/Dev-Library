[⬅️ 07-02-01. Real Database Integration Tests CheatSheet](07-02-01-Real-Database-Integration-Tests-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-03-01. PHPStan & Psalm Strict Types CheatSheet](07-03-01-PHPStan-And-Psalm-Strict-Types-CheatSheet.md)

---

# 07-03-00. PHPStan & Psalm: Концепции за строг статичен анализ

**Цел:** Откриване на грешки в типовете, `null` дереференции, липсващи ключове в масиви и счупени договори между класове още преди кодът да се изпълни.

## 1. Какво добавя статичният анализ над нативните PHP 8.3 типове

```text
Нативен PHP 8.3 runtime:
   function handle(array \$items): ?string   ──► знае само че е array и string|null

PHPStan / Psalm (преди изпълнение):
   @param non-empty-list<array{id: positive-int, sku: non-empty-string}> \$items
   @return non-empty-string                 ──► доказва структурата на масива и липсата на null!
```

## 2. Нива на строгост и стратегия за внедряване (Ratchet подход)

| Етап | Ниво в PHPStan | Какво се проверява | Практическо правило |
| :--- | :--- | :--- | :--- |
| **Начален** | `level: 5` | Типове на аргументи, извиквания на методи и свойства | Добър минимум при наследен проект |
| **Продукционен стандарт** | `level: 8` | Пълна проверка на `null` стойности и върнати типове | Цел за всички нови PHP 8.3+ услуги |
| **Максимална строгост** | `level: 9` / `10` | Строго третиране на `mixed` без неявни операции | Изисква явни type guards на външните граници |

## 3. Baseline дисциплина и `@phpstan-ignore`
* **Замразен baseline:** При внедряване в голям проект генерирай `phpstan-baseline.neon`, но забрани добавянето на нови редове в PR-и. Baseline файлът може само да намалява.
* **Точен идентификатор при изключение:** Когато даден израз е гарантиран извън анализатора (например валидиран от външна библиотека), пиши `@phpstan-ignore <identifier> (кратка причина)` вместо общ `@phpstan-ignore-next-line`.
* **PHPStan срещу Psalm:** PHPStan има по-голяма екосистема от разширения (`phpstan-doctrine`, `phpstan-symfony`, `larastan`); Psalm добавя вграден taint analysis за проследяване на недоверен вход към SQL и HTML. В повечето екипи един основен анализатор на високо ниво е напълно достатъчен.

---

[⬅️ 07-02-01. Real Database Integration Tests CheatSheet](07-02-01-Real-Database-Integration-Tests-CheatSheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-03-01. PHPStan & Psalm Strict Types CheatSheet](07-03-01-PHPStan-And-Psalm-Strict-Types-CheatSheet.md)

© 2026 Dev-Library / 07-03-00. PHPStan & Psalm: Концепции за строг статичен анализ
