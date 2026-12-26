[⬅️ 05-97. Symfony 7 Enterprise Architecture Category Cheat Sheet: Пълно обобщение ...](05-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md) | [➡️ 05-99. Symfony 7 Enterprise Architecture Interview Q&A, Скрити Капани & Debugging](05-99-Interview-QA-Traps-And-Debugging.md)

---

# 05-98. Symfony 7 Enterprise Architecture Common Errors, Edge Cases & Fixes (Каталог на грешките)

**Цел:** Практически наръчник за диагностициране и фиксиране на най-честите грешки в **Symfony 7** (DI autowiring, `Messenger` `HandlerFailedException` и `UnrecoverableMessageHandlingException`, `Workflow` `NotEnabledTransitionException`, stateful singleton услуги), гранични случаи (**Edge Cases**) и йерархията на изключенията.

## 🧭 Съдържание на темата
* [1. Грешки при DI контейнера (`Autowire` / множество реализации без alias)](#1-грешки-при-di-контейнера-autowire--множество-реализации-без-alias)
* [2. Грешки при Messenger (`HandlerFailedException` и безкраен retry на poison pill)](#2-грешки-при-messenger-handlerfailedexception-и-безкраен-retry-на-poison-pill)
* [3. Гранични случаи (Edge Cases): `Workflow` преходи, `stateless` firewall и `ResetInterface`](#3-гранични-случаи-edge-cases-workflow-преходи-stateless-firewall-и-resetinterface)
* [4. Йерархия на изключенията в Messenger и Exception Chaining](#4-йерархия-на-изключенията-в-messenger-и-exception-chaining)
* [5. Подробна справка: Кога възниква всяка грешка и в коя фаза?](#5-подробна-справка-кога-възниква-всяка-грешка-и-в-коя-фаза)

---

## 1. ГРЕШКИ ПРИ DI КОНТЕЙНЕРА (`AUTOWIRE` / МНОЖЕСТВО РЕАЛИЗАЦИИ БЕЗ ALIAS)

### `Cannot autowire service ... argument "$gateway" references interface ...`
*   **Причина:** Има две или повече реализации на един интерфейс (напр. `StripeGateway` и `MockGateway`) и контейнерът не знае коя е реализацията по подразбиране.
*   **Грешно срещу Правилно:**
```yaml
# ✅ ПРАВИЛНО: Явен alias за подразбиране или #[Target('stripe.gateway')] в конструктора
services:
    App\Payment\PaymentGatewayInterface: '@App\Payment\StripeGateway'
```

---

## 2. ГРЕШКИ ПРИ MESSENGER (`HANDLERFAILEDEXCEPTION` И БЕЗКРАЕН RETRY НА POISON PILL)

### Непоправима грешка се повтаря напразно 3 пъти преди да влезе в `failed`
*   **Причина:** По подразбиране Messenger повтаря всяко изключение според `retry_strategy`. За логически или валидационни грешки хвърли `UnrecoverableMessageHandlingException`, за да отиде съобщението директно в `failed` транспорта.
*   **Грешно срещу Правилно:**
```php
<?php

declare(strict_types=1);

use Symfony\Component\Messenger\Attribute\AsMessageHandler;
use Symfony\Component\Messenger\Exception\UnrecoverableMessageHandlingException;

#[AsMessageHandler(bus: 'command.bus')]
final readonly class SendInvoiceEmailHandler
{
    public function __invoke(SendInvoiceEmail \$message): void
    {
        if (!str_contains(\$message->recipientEmail, '@')) {
            throw new UnrecoverableMessageHandlingException('Невалиден имейл адрес.');
        }
    }
}
```

---

## 3. ГРАНИЧНИ СЛУЧАИ (EDGE CASES): `WORKFLOW` ПРЕХОДИ, `STATELESS` FIREWALL И `RESETINTERFACE`

| Граничен случай (Edge Case) | Какво се чупи в Runtime | Как се фиксира правилно |
| :--- | :--- | :--- |
| **Директен `$order->setStatus('approved')`** | Заобикаля guards, логове и audit trail | Дръж промяната ограничена до `WorkflowInterface::apply()` |
| **Кеширан `$currentTenant` в singleton услуга** | В Messenger worker следващото съобщение вижда данни от предишното | Подавай `tenantId` в съобщението или имплементирай `ResetInterface` |
| **Липсващ `stateless: true` на `/api` firewall** | Създава PHP сесии и CSRF проблеми за API клиенти | Задай `stateless: true` за всички token/JWT API firewall-и |
| **Проверка `catch (DomainException $e)` след `$bus->dispatch()`** | Messenger обвива грешката в `HandlerFailedException` | Разопаковай чрез `$e->getWrappedExceptions()` |

---

## 4. ЙЕРАРХИЯ НА ИЗКЛЮЧЕНИЯТА В MESSENGER И EXCEPTION CHAINING

```php
<?php

declare(strict_types=1);

use Symfony\Component\Messenger\Exception\HandlerFailedException;

try {
    commandBus->dispatch(new ApproveOrderCommand(orderId));
} catch (HandlerFailedException \$e) {
    foreach (e->getWrappedExceptions() as wrapped) {
        if (\$wrapped instanceof \DomainException) {
            throw \$wrapped;
        }
    }
    throw \$e;
}
```

---

## 5. ПОДРОБНА СПРАВКА: КОГА ВЪЗНИКВА ВСЯКА ГРЕШКА И В КОЯ ФАЗА?

| Клас грешка | Фаза на възникване | При какво възниква (Точна причина) | Пример и как се предотвратява |
| :--- | :--- | :--- | :--- |
| **`ServiceNotFoundException` / DI compile error** | **Компилация на контейнера (`cache:warmup`)** | Неразрешена зависимост или двусмислен интерфейс | Добави alias или `#[Target(...)]` |
| **`HandlerFailedException`** | **Runtime (`MessageBusInterface::dispatch`)** | Handler-ът е хвърлил изключение | Разопаковай с `getWrappedExceptions()` |
| **`UnrecoverableMessageHandlingException`** | **Runtime (Messenger worker)** | Непоправима грешка по данните | Пропуска retry и праща директно в `failed` |
| **`NotEnabledTransitionException`** | **Runtime (`Workflow::apply`)** | Невалиден статус или блокиран guard | Проверявай `can()` преди `apply()` и връщай `409` |
| **`AccessDeniedException`** | **Runtime (Security firewall / `Voter`)** | Потребителят няма право за ресурса | Връща `403` (или `401` при неавтентикиран вход) |

---

[⬅️ 05-97. Symfony 7 Enterprise Architecture Category Cheat Sheet: Пълно обобщение ...](05-97-Category-Cheat-Sheet.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md) | [➡️ 05-99. Symfony 7 Enterprise Architecture Interview Q&A, Скрити Капани & Debugging](05-99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 05-98. Symfony 7 Enterprise Architecture Common Errors, Edge Cases & Fixes (Каталог на грешките)
