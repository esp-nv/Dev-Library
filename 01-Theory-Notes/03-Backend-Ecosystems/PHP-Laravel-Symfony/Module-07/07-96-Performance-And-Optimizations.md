[⬅️ Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-97. PHP Testing, Static Analysis & Quality Gates Category Cheat Sheet: Пълно обобщение ...](07-97-Category-Cheat-Sheet.md)

---

# 07-96. PHP Testing, Static Analysis & Quality Gates Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на най-честите грешки в скоростта и надеждността на тестовите и CI конвейери за **PHP 8.3+** (повторно изпълнение на миграции за всеки тест срещу транзакционно връщане / template DB, последователно пускане на PHPUnit срещу паралелно с `paratest`, студен PHPStan срещу result cache и бавен `password_hash` cost в тестовата среда), придружен с визуални блок-схеми.

## 🧭 Съдържание на темата
* [1. Оптимизация 1: Пускане на миграции преди всеки тест срещу транзакционен rollback](#1-оптимизация-1-пускане-на-миграции-преди-всеки-тест-срещу-транзакционен-rollback)
* [2. Оптимизация 2: Еднопроцесен PHPUnit срещу паралелно изпълнение с `paratest`](#2-оптимизация-2-еднопроцесен-phpunit-срещу-паралелно-изпълнение-с-paratest)
* [3. Оптимизация 3: Пълно повторно сканиране в PHPStan срещу кеширане на резултата в CI](#3-оптимизация-3-пълно-повторно-сканиране-в-phpstan-срещу-кеширане-на-резултата-в-ci)
* [4. Оптимизация 4: Продукционен bcrypt/argon2 cost в тестове срещу нисък тестов cost](#4-оптимизация-4-продукционен-bcryptargon2-cost-в-тестове-срещу-нисък-тестов-cost)

---

## 1. ОПТИМИЗАЦИЯ 1: ПУСКАНЕ НА МИГРАЦИИ ПРЕДИ ВСЕКИ ТЕСТ СРЕЩУ ТРАНЗАКЦИОНЕН ROLLBACK

### Блок-схема на проблема и решението:
```text
❌ БАВЕН ПОДХОД (DROP + CREATE + 60 миграции за всеки от 400 теста):
   400 × 450 ms = 180 секунди само за пресъздаване на празна схема!

✅ БЪРЗ ПОДХОД (1 път миграции при старт + BEGIN / ROLLBACK около всеки тест):
   1 × 450 ms схема + 400 × 2 ms rollback = ~1.25 секунди!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

use PHPUnit\Framework\TestCase;

abstract class DatabaseTestCase extends TestCase
{
    protected \PDO $pdo;

    protected function setUp(): void
    {
        parent::setUp();
        $this->pdo = SharedTestConnection::get();
        $this->pdo->beginTransaction();
    }

    protected function tearDown(): void
    {
        if ($this->pdo->inTransaction()) {
            $this->pdo->rollBack();
        }
        parent::tearDown();
    }
}
```
*   **Защо е по-добре:** Схемата се изгражда веднъж за целия run, а всеки тест започва с чисто състояние за милисекунди (при условие че тестваният код не пуска DDL заявки в MySQL).

---

## 2. ОПТИМИЗАЦИЯ 2: ЕДНОПРОЦЕСЕН PHPUNIT СРЕЩУ ПАРАЛЕЛНО ИЗПЪЛНЕНИЕ С `PARATEST`

### Блок-схема на CI времето:
```text
❌ ПОСЛЕДОВАТЕЛНО (1 CPU ядро от 8 налични):
   [1600 теста на 1 процес] ──► 4 мин 20 сек

✅ ПАРАЛЕЛНО (paratest с отделна тестова БД на worker чрез TEST_TOKEN):
   ├── Worker 1 (app_test_1) ┐
   ├── Worker 2 (app_test_2) ├──► ~42 сек общо!
   └── Worker 3..8           ┘
```

### Кодово сравнение:
```bash
# Изолирана база за всеки паралелен worker чрез променливата TEST_TOKEN
vendor/bin/paratest --processes=auto --runner=WrapperRunner
```
*   **Защо е по-добре:** Използва всички налични ядра на CI runner-а, а `TEST_TOKEN` предпазва паралелните процеси от сблъсък върху едни и същи таблици.

---

## 3. ОПТИМИЗАЦИЯ 3: ПЪЛНО ПОВТОРНО СКАНИРАНЕ В PHPSTAN СРЕЩУ КЕШИРАНЕ НА РЕЗУЛТАТА В CI

### Блок-схема на анализа:
```text
❌ БЕЗ CACHE (всеки PR анализира целия проект + vendor от нулата):
   55 сек при промяна на 2 файла!

✅ С tmpDir И КЕШ В CI:
   Анализира само променените файлове и зависимите от тях типове ──► 4–7 сек!
```

### Кодово сравнение:
```neon
parameters:
    level: 8
    tmpDir: var/cache/phpstan
    paths:
        - src
        - tests
```
*   **Защо е по-добре:** Бързата обратна връзка прави пускането на високо ниво (`level: 8` / `9`) практично както локално, така и при всеки push.

---

## 4. ОПТИМИЗАЦИЯ 4: ПРОДУКЦИОНЕН BCRYPT/ARGON2 COST В ТЕСТОВЕ СРЕЩУ НИСЪК ТЕСТОВ COST

### Блок-схема на времето за хеширане:
```text
❌ COST 12 ВЪВ ФАБРИКИ ЗА ПОТРЕБИТЕЛИ:
   300 теста × 220 ms = 66 секунди само за password_hash()!

✅ COST 4 В APP_ENV=test (продукцията остава на 12+):
   300 теста × 1.5 ms = 0.45 секунди!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

cost = (_ENV['APP_ENV'] ?? 'prod') === 'test' ? 4 : 12;
\$hash = password_hash(\(plainPassword, PASSWORD_BCRYPT, ['cost' =>\)cost]);
```
*   **Защо е по-добре:** Запазва същия алгоритъм и поведение при проверка (`password_verify()`), без да бави тестовия пакет с минути.

---

## 5. БЪРЗ ОДИТ НА ОПТИМИЗАЦИИТЕ В TESTING & QUALITY GATES

| Сценарий | Бавен подход | Оптимизиран подход | Печалба |
| :--- | :--- | :--- | :--- |
| **Изолация на DB тестове** | Пълни миграции на всеки тест | Веднъж схема + `beginTransaction()` / `rollBack()` | Десетки пъти по-бърз suite |
| **Голям брой тестове в CI** | Еднопроцесен `phpunit` | `paratest` + отделна БД по `TEST_TOKEN` | Скалира по броя CPU ядра |
| **Статичен анализ** | Без `tmpDir` кеш | `tmpDir` в CI cache | От ~1 мин на няколко секунди |
| **Потребителски фабрики** | `bcrypt` cost `12` в `test` | Cost `4` само при `APP_ENV=test` | Спестява десетки секунди |
| **Тестване на време / UUID** | `sleep(2)` и реален часовник | `ClockInterface` (PSR-20) в тестове | Мигновени и детерминистични тестове |
| **Архитектурни правила** | Ръчно търсене в code review | Автоматичен `deptrac` в CI | Хваща нарушения на слоевете веднага |

---

[⬅️ Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [📂 Назад към 🐘 Module 07: Testing, Static Analysis & Quality Gates Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 07 — Testing, Static Analysis & Quality Gates](README.md) | [➡️ 07-97. PHP Testing, Static Analysis & Quality Gates Category Cheat Sheet: Пълно обобщение ...](07-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 07-96. PHP Testing, Static Analysis & Quality Gates Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
