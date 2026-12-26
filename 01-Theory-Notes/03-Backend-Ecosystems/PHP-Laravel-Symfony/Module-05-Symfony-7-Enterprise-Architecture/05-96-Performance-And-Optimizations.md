[⬅️ 05-05-01. Symfony Workflow: State Machines, Guards & Audit Trails CheatSheet](05-05-01-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails-CheatSheet.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md) | [➡️ 05-97. Symfony 7 Enterprise Architecture Category Cheat Sheet: Пълно обобщение ...](05-97-Category-Cheat-Sheet.md)

---

# 05-96. Symfony 7 Enterprise Architecture Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)

**Цел:** Инженерен анализ на най-честите грешки в производителността на **Symfony 7** (предварително инстанциране на всички tagged услуги срещу `#[AutowireLocator]`, синхронна обработка на тежки задачи в контролера срещу `Messenger` шини, тежки `Voter` проверки с повтарящи се SQL заявки и липсващ компилиран контейнер / preload в продукция), придружен с визуални блок-схеми.

## 🧭 Съдържание на темата
* [1. Оптимизация 1: `#[AutowireIterator]` за всички стратегии срещу мързелив `#[AutowireLocator]`](#1-оптимизация-1-autowireiterator-за-всички-стратегии-срещу-мързелив-autowirelocator)
* [2. Оптимизация 2: Тежка работа в HTTP контролера срещу `Messenger` (`command.bus` / `event.bus`)](#2-оптимизация-2-тежка-работа-в-http-контролера-срещу-messenger-commandbus--eventbus)
* [3. Оптимизация 3: Многократни заявки в `Security Voter` срещу ранно отхвърляне в `supports()`](#3-оптимизация-3-многократни-заявки-в-security-voter-срещу-ранно-отхвърляне-в-supports)
* [4. Оптимизация 4: Студен runtime контейнер срещу компилиран DI контейнер и OPcache preload](#4-оптимизация-4-студен-runtime-контейнер-срещу-компилиран-di-контейнер-и-opcache-preload)

---

## 1. ОПТИМИЗАЦИЯ 1: `#[AUTOWIREITERATOR]` ЗА ВСИЧКИ СТРАТЕГИИ СРЕЩУ МЪРЗЕЛИВ `#[AUTOWIRELOCATOR]`

### Блок-схема на проблема и решението:
```text
❌ БАВЕН ПОДХОД (#[AutowireIterator] при 12 експортьора — ползваш само 1):
   Конструкторът инстанцира ВСИЧКИ 12 услуги + техните DB/HTTP зависимости на всяка заявка!

✅ БЪРЗ ПОДХОД (#[AutowireLocator] — lazy service locator по ключ):
   $locator->get('xlsx') ──► Инстанцира САМО XlsxExporter; останалите 11 не се докосват!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

use Psr\Container\ContainerInterface;
use Symfony\Component\DependencyInjection\Attribute\AutowireLocator;

final readonly class ExportDispatcher
{
    public function __construct(
        #[AutowireLocator('app.export_formatter', indexAttribute: 'format')]
        private ContainerInterface $formatters,
    ) {}

    public function export(string $format, array $rows): string
    {
        if (!$this->formatters->has($format)) {
            throw new \InvalidArgumentException(sprintf('Неподдържан формат: %s', $format));
        }

        /** @var ExportFormatterInterface $formatter */
        $formatter = $this->formatters->get($format);

        return $formatter->render($rows);
    }
}
```
*   **Защо е по-добре:** Когато избираш точно една стратегия по ключ (формат, платежен шлюз, нотификационен канал), `#[AutowireLocator]` спестява памет и време за инициализация на неизползваните услуги.

---

## 2. ОПТИМИЗАЦИЯ 2: ТЕЖКА РАБОТА В HTTP КОНТРОЛЕРА СРЕЩУ `MESSENGER` (`COMMAND.BUS` / `EVENT.BUS`)

### Блок-схема на потока:
```text
❌ БАВЕН ЗА КЛИЕНТА (Генериране на PDF + SMTP имейл + ERP webhook в контролера):
   POST /orders ──► [DB: 15 ms] + [PDF: 900 ms] + [SMTP: 650 ms] + [ERP: 1200 ms] = 2.76 s!

✅ ОПТИМИЗИРАН (Транзакция + DispatchAfterCurrentBusMiddleware към async):
   POST /orders ──► [DB COMMIT: 15 ms] ──► enqueue event (2 ms) ──► 201 Created за ~17 ms!
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

use Symfony\Component\Messenger\MessageBusInterface;
use Symfony\Component\Messenger\Stamp\DispatchAfterCurrentBusStamp;

final readonly class ApproveOrderHandler
{
    public function __construct(
        private MessageBusInterface $eventBus,
    ) {}

    public function __invoke(ApproveOrderCommand $command): void
    {
        // 1. Промяна на агрегата в рамките на текущата транзакция

        // 2. Изпращане на асинхронното събитие чак след успешен COMMIT
        $this->eventBus->dispatch(
            new OrderApprovedEvent($command->orderId),
            [new DispatchAfterCurrentBusStamp()],
        );
    }
}
```
*   **Защо е по-добре:** Освобождава PHP-FPM процеса за милисекунди и гарантира, че worker-ът няма да прочете незаписано състояние преди `COMMIT`.

---

## 3. ОПТИМИЗАЦИЯ 3: МНОГОКРАТНИ ЗАЯВКИ В `SECURITY VOTER` СРЕЩУ РАННО ОТХВЪРЛЯНЕ В `SUPPORTS()`

### Блок-схема на проверката:
```text
❌ БАВЕН VOTER:
   Всяко isGranted() прави DB заявка за роли/членства, преди да провери типа на subject и attribute!

✅ БЪРЗ VOTER:
   1. supports(): проверка на низ + instanceof (наносекунди, 0 SQL заявки)
   2. voteOnAttribute(): първо евтина проверка по ownerId === userId, DB само при нужда
```

### Кодово сравнение:
```php
<?php

declare(strict_types=1);

use Symfony\Component\Security\Core\Authentication\Token\TokenInterface;
use Symfony\Component\Security\Core\Authorization\Voter\Voter;

/** @extends Voter<string, Invoice> */
final class InvoiceVoter extends Voter
{
    public const string EDIT = 'INVOICE_EDIT';

    protected function supports(string $attribute, mixed $subject): bool
    {
        return $attribute === self::EDIT && $subject instanceof Invoice;
    }

    protected function voteOnAttribute(string $attribute, mixed $subject, TokenInterface $token): bool
    {
        $user = $token->getUser();
        if (!$user instanceof AppUser) {
            return false;
        }

        return $subject->ownerId === $user->id && $subject->status === 'draft';
    }
}
```
*   **Защо е по-добре:** Symfony извиква всички регистрирани `Voter` класове при проверка на права; евтиният `supports()` елиминира ненужната работа мигновено.

---

## 4. ОПТИМИЗАЦИЯ 4: СТУДЕН RUNTIME КОНТЕЙНЕР СРЕЩУ КОМПИЛИРАН DI КОНТЕЙНЕР И OPCACHE PRELOAD

### Блок-схема на зареждането:
```text
❌ БЕЗ ЗАГРЯТ КЕШ (APP_DEBUG=1 в продукция):
   Всяка заявка проверява файлове, рефлексия, YAML/атрибути и маршрути!

✅ КОМПИЛИРАН ПРОДУКЦИОНЕН КОНТЕЙНЕР (APP_ENV=prod APP_DEBUG=0):
   1. composer dump-autoload --optimize --classmap-authoritative
   2. bin/console cache:warmup --env=prod
   3. opcache.preload = config/preload.php ──► Готов контейнер и класове директно в shared memory!
```

### Кодово сравнение:
```bash
APP_ENV=prod APP_DEBUG=0 composer dump-autoload --no-dev --classmap-authoritative
APP_ENV=prod APP_DEBUG=0 php bin/console cache:warmup
```
*   **Защо е по-добре:** Премахва рефлексията и дисковите проверки от горещия път на всяка HTTP заявка.

---

## 5. БЪРЗ ОДИТ НА ОПТИМИЗАЦИИТЕ В SYMFONY 7

| Сценарий | Бавен подход | Оптимизиран подход | Печалба |
| :--- | :--- | :--- | :--- |
| **Избор на 1 от N стратегии** | `#[AutowireIterator]` | `#[AutowireLocator]` | Инстанцира само избрания клас |
| **Странични ефекти след команда** | Синхронно в контролера | `event.bus` + `DispatchAfterCurrentBusStamp` | Бърз HTTP отговор и сигурен `COMMIT` |
| **Ресурсна оторизация** | Тежка логика преди `instanceof` | Строг `supports()` + евтини проверки | Нула излишни DB заявки |
| **Autowiring и маршрути в prod** | `APP_DEBUG=1` или студен кеш | `cache:warmup` + `classmap-authoritative` | Минимален bootstrap overhead |
| **Дългоживеещи Messenger worker-и** | Без рестарт и `clear()` | `--time-limit` + `--memory-limit` + `ResetInterface` | Стабилна RAM памет без утечки |
| **Жизнен цикъл на документ** | Разпръснати `if ($status === ...)` | `Workflow` state machine + guards | Ясни преходи и централизиран одит |

---

[⬅️ 05-05-01. Symfony Workflow: State Machines, Guards & Audit Trails CheatSheet](05-05-01-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails-CheatSheet.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md) | [➡️ 05-97. Symfony 7 Enterprise Architecture Category Cheat Sheet: Пълно обобщение ...](05-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 05-96. Symfony 7 Enterprise Architecture Оптимизации: Кое е грешно, защо и как е по-добре (с Блок-схеми)
