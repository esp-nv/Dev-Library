[⬅️ Предишна](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-01-Strict-Types-Union-Intersection-And-Match-Theory.md)

---

# 🐘 01-00. Intro & PHP 8.3+ Architecture Roadmap

**Резюме:** Архитектурен обзор на съвременния **PHP 8.3+** runtime — как Zend Engine компилира и изпълнява кода (Lexer → AST → Opcodes → OPcache → JIT), еволюцията на типовата система към строга статична проверка, жизнения цикъл на една заявка (**Shared-Nothing / PHP-FPM** срещу дългоживеещи worker процеси като **FrankenPHP**, **RoadRunner** и **Laravel Octane**) и пътна карта през шестте модула на справочника.

---

## 1. Как работи PHP 8.3+ под капака (Zend Engine Pipeline)

Всяко изпълнение на PHP скрипт преминава през четири ясни етапа в **Zend Engine**:

```text
[PHP Source (.php)]
        │
        ▼  1. Lexing & Parsing
[Abstract Syntax Tree (AST)]
        │
        ▼  2. Compilation
[Zend Opcodes (OP array)] ──► Кешират се в споделената памет от OPcache
        │
        ▼  3. Execution (Zend VM) + опционален Tracing JIT (машинен код)
[HTTP Response / CLI Output]
```

* **OPcache:** Премахва повторното четене, парсване и компилиране на `.php` файловете при всяка HTTP заявка. В продукция `opcache.validate_timestamps=0` (с изчистване при deploy) елиминира излишните `stat()` системни извиквания.
* **JIT (Just-In-Time Compiler):** Въведен в PHP 8.0 и доусъвършенстван в 8.3; компилира горещи цикли директно до x86_64/ARM64 машинен код. Дава най-голям ефект при CPU-интензивни изчисления (парсване, математика, изображения) и по-малък при типични I/O-bound CRUD приложения, където тясното място е базата данни.
* **Copy-on-Write (`zval` refcounting):** Променливите и масивите споделят памет при присвояване и подаване по стойност, докато една от референциите не направи промяна. Това прави работата с масиви и DTO обекти значително по-лека.

---

## 2. Модели на изпълнение: Shared-Nothing срещу Long-Running Workers

| Характеристика | PHP-FPM (Shared-Nothing) | Worker Runtime (FrankenPHP / RoadRunner / Octane) |
| :--- | :--- | :--- |
| **Живот на приложението** | Стартира и се унищожава за всяка заявка | Зарежда се веднъж в паметта и обслужва хиляди заявки |
| **Изолация на състоянието** | Пълна — статични променливи и течове на памет се чистят автоматично | Изисква внимание — статично състояние и singleton-и не бива да пазят данни от предишна заявка |
| **Типична латентност (bootstrap)** | 5–25 ms за зареждане на framework | < 1 ms (контейнерът и маршрутите са вече в паметта) |
| **Подходящ сценарий** | Стандартни уеб приложения, лесна експлоатация | Високонатоварени API услуги с ниска латентност |

---

## 3. Ключови възможности на PHP 8.3+

* **Типизирани константи на класове:** `public const string API_VERSION = 'v1';` — валидират се по време на компилация и наследяване.
* **`#[Override]` атрибут:** Гарантира, че методът наистина презаписва метод от родителски клас или интерфейс; при преименуване в базовия клас PHP хвърля фатална грешка веднага.
* **Дълбоко клониране на `readonly` свойства:** В рамките на `__clone()` вече може да се презаписва `readonly` свойство (напр. при клониране на вложен `DateTimeImmutable` или Value Object).
* **`json_validate()`:** Проверява валидността на JSON низ без да заделя памет за структурите от `json_decode()`.
* **Динамично четене на константи на класове и Enum-и:** `$className::{$constName}` вместо `constant()`.

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpFundamentals;

readonly class ApiConfig
{
    public const string DEFAULT_LOCALE = 'bg_BG';

    public function __construct(
        public string $baseUrl,
        public int $timeoutSeconds = 5,
    ) {
        if ($timeoutSeconds <= 0) {
            throw new \InvalidArgumentException('Timeout трябва да е положително число.');
        }
    }

    public function isValidPayload(string $rawJson): bool
    {
        return json_validate($rawJson);
    }
}
```

---

## 4. Пътна карта на справочника

1. **Module 01 — PHP 8.3+ Fundamentals & Modern Type System:** строги типове, `union`/`intersection`/`DNF` типове, `match`, генератори (`yield`), `DateTimeImmutable`, closures и `Throwable` йерархия.
2. **Module 02 — Modern OOP, Composer & PSR Standards:** `readonly` класове, `BackedEnum`, атрибути (`#[Attribute]`), SOLID и PSR-4/PSR-7/PSR-11/PSR-15.
3. **Module 03 — Persistence & ORM:** директно сравнение между **Eloquent (Active Record)** и **Doctrine ORM (Data Mapper)**, миграции, N+1 и ACID транзакции.
4. **Module 04 — Laravel 11+ Full-Stack & API Architecture:** Service Container, Form Requests, Sanctum/Policies, API Resources, RFC 9457 грешки и Horizon опашки.
5. **Module 05 — Symfony 7+ Enterprise Architecture:** HttpKernel, Autowiring, `#[MapRequestPayload]`, Security Voters, EventDispatcher и Symfony Messenger.
6. **Module 06 — Testing, Async Runtimes & Production Deployment:** PHPUnit/Pest, PHPStan Level 9, OPcache/JIT, FrankenPHP/Octane и zero-downtime deploy.

---

[⬅️ Предишна](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-01-Strict-Types-Union-Intersection-And-Match-Theory.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
