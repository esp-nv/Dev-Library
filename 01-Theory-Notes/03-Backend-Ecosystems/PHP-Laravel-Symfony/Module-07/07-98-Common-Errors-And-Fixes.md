[⬅️ 07-97. PHP Testing, Static Analysis & Quality Gates Category Cheat Sheet: Пълно обобщение ...](07-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-99. PHP Testing, Static Analysis & Quality Gates Interview Q&A, Скрити Капани & Debugging](07-99-Interview-QA-Traps-And-Debugging.md)

---

# 07-98. PHP Testing, Static Analysis & Quality Gates Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Практически наръчник за диагностициране и фиксиране на най-честите проблеми при **PHPUnit**, **PHPStan**, **Rector** и интеграционни тестове (нестабилни тестове от реално време, прекомерно мокване, SQLite срещу PostgreSQL разлики и невалиден baseline).

## 🧭 Съдържание на темата
* [1. Грешки от реално системно време (`new DateTimeImmutable()` в тест)](#1-грешки-от-реално-системно-време-new-datetimeimmutable-в-тест)
* [2. Грешки от SQLite `:memory:` вместо реална СУБД при SQL-специфични заявки](#2-грешки-от-sqlite-memory-вместо-реална-субд-при-sql-специфични-заявки)
* [3. Гранични случаи (Edge Cases): `assertEquals`, нестатичен data provider и раздут baseline](#3-гранични-случаи-edge-cases-assertequals-нестатичен-data-provider-и-раздут-baseline)
* [4. Правилно подреждане на `expectException()` и проверка на кода на грешката](#4-правилно-подреждане-на-expectexception-и-проверка-на-кода-на-грешката)
* [5. Подробна справка: Кога възниква всяка грешка и в коя фаза?](#5-подробна-справка-кога-възниква-всяка-грешка-и-в-коя-фаза)

---

## 1. ГРЕШКИ ОТ РЕАЛНО СИСТЕМНО ВРЕМЕ (`NEW DATETIMEIMMUTABLE()` В ТЕСТ)

### Тестът минава през деня, но гърми в `23:59:59` или при смяна на датата
*   **Причина:** Кодът и тестът четат системния часовник поотделно и преминават границата на секундата или полунощ.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

use Psr\Clock\ClockInterface;

// ❌ ГРЕШНО: Директно четене на системното време вътре в домейн услугата
// \$expiresAt = (new \DateTimeImmutable())->modify('+15 minutes');

// ✅ ПРАВИЛНО: Инжектиран PSR-20 ClockInterface (фиксиран часовник в тестовете)
final readonly class TokenIssuer
{
    public function __construct(private ClockInterface \$clock) {}

    public function expiresAt\((): \DateTimeImmutable { return \$this->clock->now()->modify('+15 minutes'); } } \%\%\)MAGIT_PARSER_PROTECT%%```

---

## 2. ГРЕШКИ ОТ SQLITE `:MEMORY:` ВМЕСТО РЕАЛНА СУБД ПРИ SQL-СПЕЦИФИЧНИ ЗАЯВКИ

### Тестът минава на SQLite, но гърми в продукция на PostgreSQL / MySQL
*   **Причина:** SQLite не поддържа `FOR UPDATE SKIP LOCKED`, `JSONB` оператори, частични типове или същите `SQLSTATE` кодове при `UNIQUE` нарушение.
*   **Грешно срещу Правилно:**
    * Дръж чистите unit тестове без база данни.
    * Пускай repository и Outbox интеграционните тестове срещу реален контейнер с **PostgreSQL** или **MySQL** (същата основна версия като продукция).

---

## 3. ГРАНИЧНИ СЛУЧАИ (EDGE CASES): `ASSERTEQUALS`, НЕСТАТИЧЕН DATA PROVIDER И РАЗДУТ BASELINE

| Граничен случай (Edge Case) | Какво се чупи | Как се фиксира правилно |
| :--- | :--- | :--- |
| **`assertEquals(0, 'abc')` / `assertEquals('01', 1)`** | Хлабаво сравнение крие грешки в типовете | Ползвай `assertSame()` навсякъде |
| **Нестатичен метод за `#[DataProvider]` в PHPUnit 11** | Фатална грешка при събиране на тестовете | Обявявай provider методите като `public static function` |
| **Нови грешки, добавени в `phpstan-baseline.neon`** | Статичният анализ спира да пази новия код | Замрази baseline-а и позволявай само намаляването му в PR |
| **Забравен `tearDown()` при глобално състояние** | Следващият тест наследява променен `$_ENV` или статичен кеш | Възстановявай състоянието в `try / finally` или `tearDown()` |

---

## 4. ПРАВИЛНО ПОДРЕЖДАНЕ НА `EXPECTEXCEPTION()` И ПРОВЕРКА НА КОДА НА ГРЕШКАТА

```php
<?php

declare(strict_types=1);

// ✅ Регистрирай очакваното изключение непосредствено преди реда, който трябва да го хвърли
\$service = new OrderService();

\(this->expectException(\DomainException::class);\)this->expectExceptionMessage('Поръчката вече е приключена.');

service->cancel(closedOrder);
```

---

## 5. ПОДРОБНА СПРАВКА: КОГА ВЪЗНИКВА ВСЯКА ГРЕШКА И В КОЯ ФАЗА?

| Инструмент / Грешка | Фаза на възникване | При какво възниква (Точна причина) | Пример и как се предотвратява |
| :--- | :--- | :--- | :--- |
| **PHPStan type error** | **Статичен анализ (преди runtime)** | Несъвместим тип, възможен `null` или липсващ ключ | Пускай `phpstan analyse` на ниво `8+` |
| **Deptrac violation** | **Архитектурна проверка в CI** | `Domain` импортира клас от `Infrastructure` | Изолирай чрез интерфейс в `Domain` |
| **PHPUnit risky test** | **Runtime (test runner)** | Тестът няма нито една assertion проверка | Добави явна `assertSame()` / `expectException()` |
| **Flaky тест (ту минава, ту пада)** | **Runtime (CI)** | Зависимост от ред на изпълнение, време или случайни данни | Фиксиран `ClockInterface`, seed и изолирани транзакции |

---

[⬅️ 07-97. PHP Testing, Static Analysis & Quality Gates Category Cheat Sheet: Пълно обобщение ...](07-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-99. PHP Testing, Static Analysis & Quality Gates Interview Q&A, Скрити Капани & Debugging](07-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 07-98. PHP Testing, Static Analysis & Quality Gates Common Errors, Edge Cases & Fixes (Каталог на грешките)
