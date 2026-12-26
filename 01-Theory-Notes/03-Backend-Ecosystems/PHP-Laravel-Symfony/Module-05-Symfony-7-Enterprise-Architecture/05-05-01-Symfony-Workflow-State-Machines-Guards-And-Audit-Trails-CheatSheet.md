[⬅️ Предишна](05-05-00-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# 🐘 05-05-01. Symfony Workflow: State Machines, Guards & Audit Trails — Syntax & Cheat Sheet

**Резюме:** YAML конфигурация за `state_machine` върху поръчка, guard и audit listener-и чрез атрибутите `#[AsGuardListener]` и `#[AsCompletedListener]`, както и **PHPUnit** тест върху реален `StateMachine` екземпляр.

---

## 1. Конфигурация (`config/packages/workflow.yaml`)

```yaml
framework:
    workflows:
        purchase_order:
            type: 'state_machine'
            audit_trail:
                enabled: true
            marking_store:
                type: 'method'
                property: 'status'
            supports:
                - DevLibrary\SymfonyWorkflow\PurchaseOrder
            initial_marking: draft
            places:
                - draft
                - pending_review
                - approved
                - rejected
            transitions:
                submit:
                    from: draft
                    to: pending_review
                approve:
                    from: pending_review
                    to: approved
                reject:
                    from: pending_review
                    to: rejected
```

---

## 2. `PurchaseOrder`, `#[AsGuardListener]` и `#[AsCompletedListener]`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyWorkflow;

use Symfony\Component\Workflow\Attribute\AsCompletedListener;
use Symfony\Component\Workflow\Attribute\AsGuardListener;
use Symfony\Component\Workflow\Event\CompletedEvent;
use Symfony\Component\Workflow\Event\GuardEvent;

final class PurchaseOrder
{
    public function __construct(
        public readonly int \$id,
        public readonly int \$totalCents,
        private string \$status = 'draft',
    ) {}

    public function getStatus(): string
    {
        return \$this->status;
    }

    public function setStatus(string \$status): void
    {
        this->status = status;
    }
}

final readonly class PurchaseOrderGuardListener
{
    #[AsGuardListener(workflow: 'purchase_order', transition: 'submit')]
    public function guardSubmit(GuardEvent \$event): void
    {
        subject = event->getSubject();
        if (!\$subject instanceof PurchaseOrder) {
            return;
        }

        if (\(subject->totalCents <= 0) {\)event->setBlocked(true, 'Поръчка с нулева или отрицателна сума не може да се подаде.');
        }
    }
}

final class PurchaseOrderAuditListener
{
    /** @var list<array{order_id: int, transition: string, from: list<string>, to: list<string>}> */
    public array \$entries = [];

    #[AsCompletedListener(workflow: 'purchase_order')]
    public function recordTransition(CompletedEvent \$event): void
    {
        subject = event->getSubject();
        transition = event->getTransition();

        if (!\(subject instanceof PurchaseOrder \vert{}\vert{}\)transition === null) {
            return;
        }

        \$this->entries[] = [
            'order_id' => \$subject->id,
            'transition' => \$transition->getName(),
            'from' => \$transition->getFroms(),
            'to' => \$transition->getTos(),
        ];
    }
}
```

---

## 3. Unit тестове (`PHPUnit` + `StateMachine`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyWorkflow\Tests;

use DevLibrary\SymfonyWorkflow\PurchaseOrder;
use DevLibrary\SymfonyWorkflow\PurchaseOrderAuditListener;
use DevLibrary\SymfonyWorkflow\PurchaseOrderGuardListener;
use PHPUnit\Framework\TestCase;
use Symfony\Component\EventDispatcher\EventDispatcher;
use Symfony\Component\Workflow\DefinitionBuilder;
use Symfony\Component\Workflow\Event\CompletedEvent;
use Symfony\Component\Workflow\Event\GuardEvent;
use Symfony\Component\Workflow\MarkingStore\MethodMarkingStore;
use Symfony\Component\Workflow\StateMachine;
use Symfony\Component\Workflow\Transition;

final class PurchaseOrderWorkflowTest extends TestCase
{
    public function testBlocksEmptyOrderSubmitAndRecordsCompletedAuditEntry(): void
    {
        \$dispatcher = new EventDispatcher();
        \(guard = new PurchaseOrderGuardListener();\)audit = new PurchaseOrderAuditListener();

        \$dispatcher->addListener(
            'workflow.purchase_order.guard.submit',
            static fn (GuardEvent \$e) => guard->guardSubmit(e),
        );
        \$dispatcher->addListener(
            'workflow.purchase_order.completed',
            static fn (CompletedEvent \$e) => audit->recordTransition(e),
        );

        \$definition = (new DefinitionBuilder())
            ->addPlaces(['draft', 'pending_review', 'approved', 'rejected'])
            ->addTransition(new Transition('submit', 'draft', 'pending_review'))
            ->addTransition(new Transition('approve', 'pending_review', 'approved'))
            ->addTransition(new Transition('reject', 'pending_review', 'rejected'))
            ->build();

        \(machine = new StateMachine(\)definition,
            new MethodMarkingStore(singleState: true, property: 'status'),
            \$dispatcher,
            'purchase_order',
        );

        \$zeroOrder = new PurchaseOrder(id: 1, totalCents: 0);
        self::assertFalse(machine->can(zeroOrder, 'submit'));

        \$validOrder = new PurchaseOrder(id: 2, totalCents: 4500);
        self::assertTrue(machine->can(validOrder, 'submit'));
        machine->apply(validOrder, 'submit');

        self::assertSame('pending_review', \$validOrder->getStatus());
        self::assertSame([
            [
                'order_id' => 2,
                'transition' => 'submit',
                'from' => ['draft'],
                'to' => ['pending_review'],
            ],
        ], \$audit->entries);
    }
}
```

---

[⬅️ Предишна](05-05-00-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
