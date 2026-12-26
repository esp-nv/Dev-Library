[⬅️ 09-05-01. Zero-Downtime Migrations & Rollout CheatSheet](09-05-01-Zero-Downtime-Migrations-And-Rollout-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-97. PHP Security Hardening, Auth & Deployment Category Cheat Sheet](09-97-Category-Cheat-Sheet.md)

---

# 09-96. PHP Security Hardening, Auth & Deployment Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на най-честите архитектурни и производителностни компромиси при **PHP 8.3+** сигурност, автентикация и внедряване (хеширане на пароли с калибриран `PASSWORD_ARGON2ID`, краткоживеещи JWT + ротация на refresh токени, multi-stage Docker образи без build инструменти и zero-downtime миграции по схемата Expand–Contract).

## 🧭 Съдържание на темата
* [1. Оптимизация 1: Бърз хеш (`sha256` / сляп cost) срещу калибриран `PASSWORD_ARGON2ID`](#1-оптимизация-1-бърз-хеш-sha256--сляп-cost-срещу-калибриран-password_argon2id)
* [2. Оптимизация 2: Дългоживеещ JWT срещу кратък access token + ротиран refresh token](#2-оптимизация-2-дългоживеещ-jwt-срещу-кратък-access-token--ротиран-refresh-token)
* [3. Оптимизация 3: Еднослоен Docker образ с компилатори срещу multi-stage образ без root](#3-оптимизация-3-еднослоен-docker-образ-с-компилатори-срещу-multi-stage-образ-без-root)
* [4. Оптимизация 4: Блокиращ `ALTER TABLE ... RENAME` срещу Expand–Contract rollout](#4-оптимизация-4-блокиращ-alter-table--rename-срещу-expandcontract-rollout)

---

## 1. ОПТИМИЗАЦИЯ 1: БЪРЗ ХЕШ (`SHA256` / СЛЯП COST) СРЕЩУ КАЛИБРИРАН `PASSWORD_ARGON2ID`

### Блок-схема на проблема и решението:
```text
❌ БЪРЗ ХЕШ (hash('sha256', $password)) ИЛИ ПРЕКАЛЕНО ВИСОК COST:
   sha256     ──► милиарди опити в секунда на GPU при изтекла база
   cost = 15  ──► 1.8 s CPU на login заявка; 30 паралелни входа насищат PHP-FPM!

✅ КАЛИБРИРАН PASSWORD_ARGON2ID (~150–250 ms на целевия сървър) + password_needs_rehash():
   Устойчив на GPU/ASIC атаки и предвидим за PHP-FPM worker-ите при пиков вход!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

final readonly class PasswordHasher
{
    /** @param array{memory_cost: int, time_cost: int, threads: int} $options */
    public function __construct(
        private array $options = [
            'memory_cost' => 65_536, // 64 MiB
            'time_cost' => 3,
            'threads' => 1,
        ],
    ) {}

    public function hash(string $plainPassword): string
    {
        return password_hash($plainPassword, PASSWORD_ARGON2ID, $this->options);
    }

    /** @return array{valid: bool, upgraded_hash: string|null} */
    public function verifyAndUpgrade(string $plainPassword, string $storedHash): array
    {
        if (!password_verify($plainPassword, $storedHash)) {
            return ['valid' => false, 'upgraded_hash' => null];
        }

        $upgraded = password_needs_rehash($storedHash, PASSWORD_ARGON2ID, $this->options)
            ? $this->hash($plainPassword)
            : null;

        return ['valid' => true, 'upgraded_hash' => $upgraded];
    }
}
```
*   **Защо е по-добре:** Пази потребителските пароли с memory-hard алгоритъм и позволява плавно вдигане на параметрите при следващ успешен вход без принудителна смяна на пароли.

---

## 2. ОПТИМИЗАЦИЯ 2: ДЪЛГОЖИВЕЕЩ JWT СРЕЩУ КРАТЪК ACCESS TOKEN + РОТИРАН REFRESH TOKEN

### Блок-схема на жизнения цикъл:
```text
❌ JWT С TTL = 30 ДНИ:
   При откраднат токен или блокиран акаунт токенът остава валиден седмици наред!

✅ ACCESS JWT (10–15 мин, локална проверка на подписа) + REFRESH TOKEN (в БД като SHA-256 хеш):
   Нормални API заявки ──► 0 заявки към БД за сесия (бързо)
   Подновяване        ──► еднократна употреба + ротация; повторен стар токен ревокира семейството!
```
*   **Защо е по-добре:** Запазва бързата stateless проверка на всяка API заявка, но ограничава прозореца на компрометиране до минути и засича повторна употреба на откраднат refresh токен.

---

## 3. ОПТИМИЗАЦИЯ 3: ЕДНОСЛОЕН DOCKER ОБРАЗ С КОМПИЛАТОРИ СРЕЩУ MULTI-STAGE ОБРАЗ БЕЗ ROOT

### Блок-схема на образа:
```text
❌ ЕДНОСЛОЕН ОБРАЗ (~780 MB, работи като root):
   Съдържа gcc, autoconf, git, composer, tests/ и Xdebug в продукция

✅ MULTI-STAGE ОБРАЗ (~130–160 MB, работи като www-data / UID 10001):
   Stage 1 (builder): компилира ext-redis/pdo_pgsql и пуска composer --no-dev
   Stage 2 (runtime): копира само готовите .so модули, src/, config/ и vendor/
```
*   **Защо е по-добре:** По-бързо теглене при автоскалиране и rollout, по-малка повърхност за атака и невъзможност процесът да презаписва системни файлове.

---

## 4. ОПТИМИЗАЦИЯ 4: БЛОКИРАЩ `ALTER TABLE ... RENAME` СРЕЩУ EXPAND–CONTRACT ROLLOUT

### Блок-схема на преименуване на колона без прекъсване:
```text
❌ ДИРЕКТЕН RENAME COLUMN по време на deploy:
   Старите контейнери (още активни 30–90 s) хвърлят SQLSTATE[42703]: Undefined column!

✅ EXPAND ──► DUAL-WRITE & BACKFILL ──► SWITCH READS ──► CONTRACT:
   Deploy 1: добавя новата колона (nullable), кодът пише и в двете, чете старата
   Job:      попълва историческите редове на партиди (по 1 000 реда)
   Deploy 2: кодът чете новата колона и спира записа в старата
   Deploy 3: премахва старата колона след потвърдена стабилност
```

---

## 5. БЪРЗ ОДИТ НА ОПТИМИЗАЦИИТЕ В SECURITY, AUTH & DEPLOYMENT

| Област | Рисков / бавен подход | Продукционно решение | Полза |
| :--- | :--- | :--- | :--- |
| **Пароли** | Бърз хеш или прекален cost | Калибриран `PASSWORD_ARGON2ID` + rehash | Защита без CPU DoS |
| **Токени** | 30-дневен JWT | 10–15 мин JWT + ротация на refresh хеш | Бърза проверка + мигновено отнемане |
| **Docker образ** | Еднослоен като `root` | Multi-stage като непривилегирован потребител | По-малък образ и по-малък риск |
| **Схема на БД** | Директен `RENAME` / `DROP` | Expand–Contract на отделни deploy-и | Нулево прекъсване при rollout |
| **Сравнение на тайни** | `===` върху HMAC подпис | `hash_equals($expected, $actual)` | Защита срещу timing атаки |

---

[⬅️ 09-05-01. Zero-Downtime Migrations & Rollout CheatSheet](09-05-01-Zero-Downtime-Migrations-And-Rollout-CheatSheet.md) | [📂 Назад към 🐘 Module 09: Security Hardening, Auth & Deployment Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 09 — Security Hardening, Auth & Deployment](README.md) | [➡️ 09-97. PHP Security Hardening, Auth & Deployment Category Cheat Sheet](09-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 09-96. PHP Security Hardening, Auth & Deployment Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
