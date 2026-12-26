[⬅️ 05-96. Symfony 7 Enterprise Architecture Оптимизации: Кое е грешно, защо и как ...](05-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md) | [➡️ 05-98. Symfony 7 Enterprise Architecture Common Errors, Edge Cases & Fixes](05-98-Common-Errors-And-Fixes.md)

---

# 05-97. Symfony 7 Enterprise Architecture Category Cheat Sheet: Пълно обобщение по категории & Библиотеки

**Цел:** Бърза синтактична и архитектурна справка на едно място за **Symfony 7 DI**, **Messenger** (`command.bus`, `query.bus`, `event.bus`), **Console**, **Security (`firewall` + `Voter`)**, **Workflow** (`state_machine`) и основните пакети.

## 🧭 Съдържание по категории
* [1. Категория 1: DI атрибути в PHP 8.3+ / Symfony 7](#1-категория-1-di-атрибути-в-php-83--symfony-7)
* [2. Категория 2: Messenger конфигурация на 3 шини (`command`, `query`, `event`)](#2-категория-2-messenger-конфигурация-на-3-шини-command-query-event)
* [3. Категория 3: Symfony Console команда с `#[AsCommand]`](#3-категория-3-symfony-console-команда-с-ascommand)
* [4. Категория 4: Workflow `state_machine` конфигурация и guard listener](#4-категория-4-workflow-state_machine-конфигурация-и-guard-listener)
* [5. Категория 5: Важни Symfony 7 компоненти и пакети](#5-категория-5-важни-symfony-7-компоненти-и-пакети)
* [6. Категория 6: Stateless API firewall конфигурация (`security.yaml`)](#6-категория-6-stateless-api-firewall-конфигурация-securityyaml)

---

## 1. КАТЕГОРИЯ 1: DI АТРИБУТИ В PHP 8.3+ / SYMFONY 7

| Атрибут | Синтаксис | Приложение |
| :--- | :--- | :--- |
| **`#[AutoconfigureTag]`** | `#[AutoconfigureTag('app.export_formatter')]` | Автоматично маркира всички реализации на интерфейс |
| **`#[AutowireLocator]`** | `#[AutowireLocator('app.export_formatter', indexAttribute: 'format')]` | Мързелив service locator по ключ |
| **`#[AutowireIterator]`** | `#[AutowireIterator('app.health_check')]` | Обхождане на всички tagged услуги (напр. health checks) |
| **`#[Autowire]`** | `#[Autowire(env: 'APP_WEBHOOK_SECRET')]` | Инжектиране на env променлива или параметър |
| **`#[AsDecorator]`** | `#[AsDecorator(decorates: PaymentGatewayInterface::class)]` | Декориране на услуга (логове, кеш, retry) без промяна на оригинала |

---

## 2. КАТЕГОРИЯ 2: MESSENGER КОНФИГУРАЦИЯ НА 3 ШИНИ (`COMMAND`, `QUERY`, `EVENT`)

```yaml
framework:
    messenger:
        default_bus: command.bus
        buses:
            command.bus:
                middleware:
                    - doctrine_transaction
            query.bus: ~
            event.bus:
                default_middleware:
                    enabled: true
                    allow_no_handlers: true
                middleware:
                    - dispatch_after_current_bus
        failure_transport: failed
        transports:
            async:
                dsn: '%env(MESSENGER_TRANSPORT_DSN)%'
                retry_strategy:
                    max_retries: 3
                    delay: 1000
                    multiplier: 2
            failed: 'doctrine://default?queue_name=failed'
```

---

## 3. КАТЕГОРИЯ 3: SYMFONY CONSOLE КОМАНДА С `#[ASCOMMAND]`

```php
<?php

declare(strict_types=1);

use Symfony\Component\Console\Attribute\AsCommand;
use Symfony\Component\Console\Command\Command;
use Symfony\Component\Console\Input\InputInterface;
use Symfony\Component\Console\Input\InputOption;
use Symfony\Component\Console\Output\OutputInterface;

#[AsCommand(name: 'app:invoices:sync', description: 'Синхронизира неплатени фактури.')]
final class SyncInvoicesCommand extends Command
{
    protected function configure(): void
    {
        \$this->addOption('limit', null, InputOption::VALUE_REQUIRED, 'Максимум записи', '100');
    }

    protected function execute(InputInterface input, OutputInterface output): int
    {
        limit = max(1, (int) input->getOption('limit'));
        \(output->writeln(sprintf('Обработени до \%d фактури.', \)limit));

        return Command::SUCCESS;
    }
}
```

---

## 4. КАТЕГОРИЯ 4: WORKFLOW `STATE_MACHINE` КОНФИГУРАЦИЯ И GUARD LISTENER

```yaml
framework:
    workflows:
        purchase_order:
            type: state_machine
            audit_trail:
                enabled: true
            marking_store:
                type: method
                property: status
            supports:
                - App\Domain\PurchaseOrder
            initial_marking: draft
            places: [draft, submitted, approved, rejected]
            transitions:
                submit:
                    from: draft
                    to: submitted
                approve:
                    from: submitted
                    to: approved
```

---

## 5. КАТЕГОРИЯ 5: ВАЖНИ SYMFONY 7 КОМПОНЕНТИ И ПАКЕТИ

| Пакет | Инсталация | Основен API | За какво се използва |
| :--- | :--- | :--- | :--- |
| **`symfony/dependency-injection`** | `composer require symfony/dependency-injection` | `#[Autowire]`, `#[AutowireLocator]` | Компилиран DI контейнер и compiler passes |
| **`symfony/messenger`** | `composer require symfony/messenger` | `#[AsMessageHandler]`, `MessageBusInterface` | CQRS шини, асинхронни опашки, retry и failure transport |
| **`symfony/console`** | `composer require symfony/console` | `#[AsCommand]`, `Command::SUCCESS` | CLI команди, cron задачи и диагностика |
| **`symfony/security-bundle`** | `composer require symfony/security-bundle` | `Voter`, `#[IsGranted]` | Firewall-и, автентикация и ресурсна оторизация |
| **`symfony/workflow`** | `composer require symfony/workflow` | `WorkflowInterface::apply()` | Машини на състоянията, guards и audit trail |
| **`symfony/contracts`** | `composer require symfony/contracts` | `ResetInterface` | Изчистване на вътрешно състояние между съобщения в worker |

---

## 6. КАТЕГОРИЯ 6: STATELESS API FIREWALL КОНФИГУРАЦИЯ (`SECURITY.YAML`)

```yaml
security:
    firewalls:
        api:
            pattern: ^/api
            stateless: true
            access_token:
                token_handler: App\Security\ApiAccessTokenHandler
    access_control:
        - { path: ^/api/health, roles: PUBLIC_ACCESS }
        - { path: ^/api, roles: ROLE_API_CLIENT }
```

---

[⬅️ 05-96. Symfony 7 Enterprise Architecture Оптимизации: Кое е грешно, защо и как ...](05-96-Performance-And-Optimizations.md) | [📂 Назад към 🐘 Module 05: Symfony 7 Enterprise Architecture Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 05 — Symfony 7 Enterprise Architecture](README.md) | [➡️ 05-98. Symfony 7 Enterprise Architecture Common Errors, Edge Cases & Fixes](05-98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 05-97. Symfony 7 Enterprise Architecture Category Cheat Sheet: Пълно обобщение по категории & Библиотеки
