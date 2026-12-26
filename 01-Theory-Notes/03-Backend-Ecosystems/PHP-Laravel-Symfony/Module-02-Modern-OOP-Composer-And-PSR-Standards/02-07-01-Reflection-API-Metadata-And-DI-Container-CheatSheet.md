[⬅️ Предишна](02-07-00-Reflection-API-Metadata-And-DI-Container.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-08-00-Design-Patterns-In-PHP.md)

---

# 🐘 02-07-01. Reflection API, Metadata & DI Container — Syntax & Cheat Sheet

**Резюме:** Продукционен минимален autowiring DI контейнер в **PHP 8.3+** с поддръжка на singleton обвързвания, фабрични `Closure`-и, детекция на циклични зависимости, нормализация на `self` типове и **PHPUnit** тестове.

---

## 1. Минимален Autowiring DI контейнер върху Reflection API

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop;

use Closure;
use ReflectionClass;
use ReflectionNamedType;
use ReflectionParameter;
use RuntimeException;

final class AutowiringContainer
{
    /** @var array<string, class-string|Closure(self): object> */
    private array \$bindings = [];

    /** @var array<string, object> */
    private array \$instances = [];

    /** @var array<string, true> */
    private array \$resolving = [];

    /**
     * @param class-string|Closure(self): object \$concrete
     */
    public function singleton(string \(id, string\vert{}Closure\)concrete): void
    {
        \$this->bindings[\(id] =\)concrete;
        unset(\(this->instances[\)id]);
    }

    public function has(string \$id): bool
    {
        return isset(\(this->instances[\)id])
            || isset(\(this->bindings[\)id])
            || class_exists(\$id);
    }

    public function get(string \$id): object
    {
        if (isset(\(this->instances[\)id])) {
            return \(this->instances[\)id];
        }

        if (isset(\(this->resolving[\)id])) {
            throw new RuntimeException("Открита е циклична зависимост при резолване на: {\$id}");
        }

        \(this->resolving[\)id] = true;

        try {
            \(target =\)this->bindings[\(id] ?? \)id;
            \(object =\)target instanceof Closure
                ? \(target(\)this)
                : \(this->build(\)target);

            \$this->instances[\(id] =\)object;

            return \$object;
        } finally {
            unset(\(this->resolving[\)id]);
        }
    }

    private function build(string \$className): object
    {
        if (!class_exists(\$className)) {
            throw new RuntimeException("Класът не съществува: {\$className}");
        }

        \(reflection = new ReflectionClass(\)className);
        if (!\$reflection->isInstantiable()) {
            throw new RuntimeException("Типът не може да бъде инстанциран директно: {\$className}");
        }

        \(constructor =\)reflection->getConstructor();
        if (\$constructor === null) {
            return \$reflection->newInstance();
        }

        \$arguments = array_map(
            \(this->resolveParameter(...),\)constructor->getParameters(),
        );

        return \(reflection->newInstanceArgs(\)arguments);
    }

    private function resolveParameter(ReflectionParameter \$parameter): mixed
    {
        \(type =\)parameter->getType();

        if (\(type instanceof ReflectionNamedType && !\)type->isBuiltin()) {
            \(dependencyId = match (\)type->getName()) {
                'self' => \$parameter->getDeclaringClass()?->getName(),
                'parent' => \$parameter->getDeclaringClass()?->getParentClass()?->getName(),
                default => \$type->getName(),
            };

            if (\$dependencyId !== null && \(this->has(\)dependencyId)) {
                return \(this->get(\)dependencyId);
            }
        }

        if (\$parameter->isDefaultValueAvailable()) {
            return \$parameter->getDefaultValue();
        }

        if (\(type !== null &&\)type->allowsNull()) {
            return null;
        }

        throw new RuntimeException(
            sprintf(
                'Не може да се резолвне параметърът \$%s на %s::__construct().',
                \(parameter->getName(),\)parameter->getDeclaringClass()?->getName() ?? 'unknown',
            ),
        );
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\PhpOop\Tests;

use DevLibrary\PhpOop\AutowiringContainer;
use PHPUnit\Framework\TestCase;
use RuntimeException;

interface ClockPort
{
    public function now(): string;
}

final readonly class FixedClock implements ClockPort
{
    public function now(): string
    {
        return '2026-12-23T08:00:00+02:00';
    }
}

final readonly class AuditStampService
{
    public function __construct(
        private ClockPort \$clock,
        private string \$prefix = 'AUD',
    ) {}

    public function stamp(): string
    {
        return \(this->prefix . ':' .\)this->clock->now();
    }
}

final readonly class CycleNodeA
{
    public function __construct(public CycleNodeB \$b) {}
}

final readonly class CycleNodeB
{
    public function __construct(public CycleNodeA \$a) {}
}

final class ReflectionAndDiContainerTest extends TestCase
{
    public function testAutowiresInterfaceAndDefaultScalarParameter(): void
    {
        \(container = new AutowiringContainer();\)container->singleton(ClockPort::class, FixedClock::class);

        \(service =\)container->get(AuditStampService::class);

        self::assertInstanceOf(AuditStampService::class, \$service);
        self::assertSame('AUD:2026-12-23T08:00:00+02:00', \$service->stamp());
        self::assertSame(\(service,\)container->get(AuditStampService::class));
    }

    public function testDetectsCircularDependenciesExplicitly(): void
    {
        \$container = new AutowiringContainer();

        \(this->expectException(RuntimeException::class);\)this->expectExceptionMessage('циклична зависимост');
        \$container->get(CycleNodeA::class);
    }
}
```

---

[⬅️ Предишна](02-07-00-Reflection-API-Metadata-And-DI-Container.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-08-00-Design-Patterns-In-PHP.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
