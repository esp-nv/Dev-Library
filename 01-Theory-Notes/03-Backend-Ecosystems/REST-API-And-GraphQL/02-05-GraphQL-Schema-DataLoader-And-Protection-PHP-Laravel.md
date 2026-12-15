[⬅️ Предишна](02-04-GraphQL-Schema-DataLoader-And-Protection-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-00-WebSockets-SSE-And-Real-Time-Architecture.md)

---

# 🐘 02-05. GraphQL Schema, Resolvers, Batching (DataLoader) & Query Protection — PHP / Laravel

**Резюме:** Продукционна имплементация на ключовите GraphQL механизми в **PHP 8.3+ / Laravel 11+**. Покрива отложен **`DeferredDataLoader`** (съвместим с `webonyx/graphql-php` Deferred модела) с per-request кеширане за елиминиране на **проблема N+1**, **Query Depth & Complexity Guard (`QueryProtectionGuard`)**, интеграция с **Nuwave Lighthouse (`@belongsTo`, `config/lighthouse.php` security rules)** и изолирани **`PHPUnit`** тестове.

---

## 1. Отложен Batching `DataLoader` (`DeferredDataLoader`)

В PHP (`webonyx/graphql-php` и Lighthouse) резолвърите връщат **Deferred / Promise обекти** през първата фаза на обхождане на нивото, като всички натрупани ключове се зареждат наведнъж при извикване на `resolve()` (или `loadMany()`), елиминирайки проблема N+1:

```php
<?php

declare(strict_types=1);

namespace DevLibrary\GraphQL;

use Closure;
use InvalidArgumentException;
use RuntimeException;

final class DataLoaderException extends RuntimeException {}

/**
 * @template TKey of int|string
 * @template TValue
 */
final class DeferredDataLoader
{
    /** @var array<TKey, bool> */
    private array $queuedKeys = [];

    /** @var array<TKey, TValue> */
    private array $cache = [];

    /** @var array<TKey, bool> */
    private array $resolvedKeys = [];

    /**
     * @param Closure(list<TKey>): array<TKey, TValue> $batchLoadFn
     */
    public function __construct(
        private readonly Closure $batchLoadFn,
        private readonly int $maxBatchSize = 100,
    ) {
        if ($maxBatchSize <= 0) {
            throw new InvalidArgumentException('maxBatchSize трябва да бъде положително число.');
        }
    }

    /**
     * Регистрира ключ в опашката и връща ленива функция (Deferred resolver) за стойността му.
     *
     * @param TKey $key
     * @return Closure(): (TValue|null)
     */
    public function loadDeferred(int|string $key): Closure
    {
        if (!array_key_exists($key, $this->resolvedKeys)) {
            $this->queuedKeys[$key] = true;
        }

        return function () use ($key): mixed {
            $this->dispatchQueue();
            return $this->cache[$key] ?? null;
        };
    }

    /**
     * Изчиства кеша за конкретен ключ или за целия per-request loader.
     *
     * @param TKey|null $key
     */
    public function clear(int|string|null $key = null): void
    {
        if ($key === null) {
            $this->cache = [];
            $this->resolvedKeys = [];
            $this->queuedKeys = [];
            return;
        }

        unset($this->cache[$key], $this->resolvedKeys[$key], $this->queuedKeys[$key]);
    }

    private function dispatchQueue(): void
    {
        if ($this->queuedKeys === []) {
            return;
        }

        $keys = array_keys($this->queuedKeys);
        $this->queuedKeys = [];

        foreach (array_chunk($keys, $this->maxBatchSize) as $chunk) {
            $loadedMap = ($this->batchLoadFn)($chunk);
            if (!is_array($loadedMap)) {
                throw new DataLoaderException('batchLoadFn трябва да върне асоциативен масив [key => value].');
            }

            foreach ($chunk as $key) {
                $this->cache[$key] = $loadedMap[$key] ?? null;
                $this->resolvedKeys[$key] = true;
            }
        }
    }
}
```

---

## 2. Защита от Дълбоки и Сложни Заявки (`QueryProtectionGuard`)

Анализира селекционното дърво на GraphQL заявката **преди** изпълнение на резолвърите и блокира заявки, надвишаващи максималната дълбочина (`maxDepth`) или ценовия бюджет (`maxComplexity`):

```php
<?php

declare(strict_types=1);

namespace DevLibrary\GraphQL;

use RuntimeException;

final readonly class SelectionNode
{
    /**
     * @param array<string, int|string> $arguments
     * @param list<SelectionNode> $children
     */
    public function __construct(
        public string $name,
        public array $arguments = [],
        public array $children = [],
    ) {}
}

final class GraphQLSecurityException extends RuntimeException
{
    public function __construct(
        public readonly string $errorCode,
        string $message,
    ) {
        parent::__construct($message);
    }
}

final readonly class QueryProtectionGuard
{
    /**
     * @param array<string, int> $fieldWeights
     * @param array<string, string> $listMultipliers
     */
    public function __construct(
        private int $maxDepth = 6,
        private int $maxComplexity = 1000,
        private array $fieldWeights = [],
        private array $listMultipliers = [],
    ) {}

    /**
     * @param list<SelectionNode> $roots
     * @return array{depth: int, complexity: int}
     */
    public function validate(array $roots): array
    {
        $maxSeenDepth = 0;
        $totalCost = 0;

        foreach ($roots as $root) {
            $metrics = $this->inspect($root, 1);
            $maxSeenDepth = max($maxSeenDepth, $metrics['depth']);
            $totalCost += $metrics['complexity'];
        }

        if ($maxSeenDepth > $this->maxDepth) {
            throw new GraphQLSecurityException(
                'QUERY_MAX_DEPTH_EXCEEDED',
                "Дълбочината на заявката ({$maxSeenDepth}) надвишава лимита ({$this->maxDepth})."
            );
        }

        if ($totalCost > $this->maxComplexity) {
            throw new GraphQLSecurityException(
                'QUERY_MAX_COMPLEXITY_EXCEEDED',
                "Сложността на заявката ({$totalCost}) надвишава бюджета ({$this->maxComplexity})."
            );
        }

        return ['depth' => $maxSeenDepth, 'complexity' => $totalCost];
    }

    /**
     * @return array{depth: int, complexity: int}
     */
    private function inspect(SelectionNode $node, int $currentDepth): array
    {
        $baseWeight = $this->fieldWeights[$node->name] ?? 1;
        $multiplier = 1;

        if (isset($this->listMultipliers[$node->name])) {
            $argName = $this->listMultipliers[$node->name];
            $rawArg = $node->arguments[$argName] ?? 10;
            if (is_int($rawArg) && $rawArg > 0) {
                $multiplier = $rawArg;
            }
        }

        if ($node->children === []) {
            return ['depth' => $currentDepth, 'complexity' => $baseWeight];
        }

        $deepestBranch = $currentDepth;
        $childrenCost = 0;

        foreach ($node->children as $child) {
            $childMetrics = $this->inspect($child, $currentDepth + 1);
            $deepestBranch = max($deepestBranch, $childMetrics['depth']);
            $childrenCost += $childMetrics['complexity'];
        }

        return [
            'depth' => $deepestBranch,
            'complexity' => $baseWeight + ($multiplier * $childrenCost),
        ];
    }
}
```

---

## 3. Продукционна Интеграция с Nuwave Lighthouse (Laravel 11+)

В **Nuwave Lighthouse** Eloquent релациите (`@belongsTo`, `@hasMany`) автоматично използват вградения `RelationBatchLoader` (една SQL `WHERE id IN (...)` заявка), а защитата се настройва в `config/lighthouse.php`:

```graphql
# graphql/schema.graphql (composer require nuwave/lighthouse)
type Customer {
  id: ID!
  email: String!
  full_name: String!
}

type Order {
  id: ID!
  total_amount: Float!
  currency: String!
  # Lighthouse автоматично групира всички customer_id в единична заявка (без N+1)
  customer: Customer! @belongsTo
}

type Query {
  orders(first: Int! = 20 @rules(apply: ["min:1", "max:100"])): [Order!]! @paginate(defaultCount: 20, maxCount: 100)
}
```

```php
<?php

// Примерен фрагмент от config/lighthouse.php за продукционна защита:
return [
    'security' => [
        'max_query_complexity' => 1000,
        'max_query_depth' => 6,
        'disable_introspection' => env('APP_ENV') === 'production'
            ? \GraphQL\Validator\Rules\DisableIntrospection::ENABLED
            : \GraphQL\Validator\Rules\DisableIntrospection::DISABLED,
    ],
];
```

---

## 4. Unit Тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace Tests\Unit;

use DevLibrary\GraphQL\DeferredDataLoader;
use DevLibrary\GraphQL\GraphQLSecurityException;
use DevLibrary\GraphQL\QueryProtectionGuard;
use DevLibrary\GraphQL\SelectionNode;
use PHPUnit\Framework\TestCase;

final class GraphQLPrimitivesTest extends TestCase
{
    public function testDeferredDataLoaderBatchesAndCachesPerRequest(): void
    {
        /** @var list<list<string>> \(batchCalls */\)batchCalls = [];

        \$loader = new DeferredDataLoader(
            batchLoadFn: static function (array \(ids) use (&\)batchCalls): array {
                \(batchCalls[] =\)ids;
                \$db = [
                    'c1' => ['id' => 'c1', 'name' => 'Иван Петров'],
                    'c2' => ['id' => 'c2', 'name' => 'Мария Георгиева'],
                ];

                \$result = [];
                foreach (ids as id) {
                    \(result[\)id] = \(db[\)id] ?? null;
                }
                return \$result;
            },
            maxBatchSize: 50,
        );

        // Фаза 1: Регистрираме 4 отложени зареждания (2 уникални + 1 дубликат + 1 липсващ)
        r1 = loader->loadDeferred('c1');
        r2 = loader->loadDeferred('c2');
        r3 = loader->loadDeferred('c1');
        r4 = loader->loadDeferred('missing');

        // Дотук не е изпълнена нито една заявка към БД
        self::assertCount(0, \$batchCalls);

        // Фаза 2: Резолвираме стойностите -> изпълнява се само 1 batch заявка с 3 уникални ключа
        self::assertSame(['id' => 'c1', 'name' => 'Иван Петров'], \$r1());
        self::assertSame(['id' => 'c2', 'name' => 'Мария Георгиева'], \$r2());
        self::assertSame(['id' => 'c1', 'name' => 'Иван Петров'], \$r3());
        self::assertNull(\$r4());

        self::assertCount(1, \$batchCalls);
        self::assertSame(['c1', 'c2', 'missing'], \$batchCalls[0]);
    }

    public function testQueryProtectionGuardRejectsExcessiveDepthAndComplexity(): void
    {
        \$guard = new QueryProtectionGuard(
            maxDepth: 3,
            maxComplexity: 50,
            fieldWeights: ['orders' => 5, 'customer' => 2],
            listMultipliers: ['orders' => 'first'],
        );

        // 1. Валидна заявка: дълбочина 3, цена = 5 + 5 * (1 + (2 + 1)) = 25 <= 50
        \$validTree = [
            new SelectionNode(
                name: 'orders',
                arguments: ['first' => 5],
                children: [
                    new SelectionNode('id'),
                    new SelectionNode('customer', children: [new SelectionNode('email')]),
                ],
            ),
        ];

        self::assertSame(['depth' => 3, 'complexity' => 25], guard->validate(validTree));

        // 2. Превишена дълбочина (4 > 3)
        \$tooDeep = [
            new SelectionNode(
                name: 'orders',
                children: [
                    new SelectionNode(
                        name: 'customer',
                        children: [
                            new SelectionNode(
                                name: 'orders',
                                children: [new SelectionNode('id')],
                            ),
                        ],
                    ),
                ],
            ),
        ];

        try {
            guard->validate(tooDeep);
            self::fail('Очакваше се QUERY_MAX_DEPTH_EXCEEDED.');
        } catch (GraphQLSecurityException \$e) {
            self::assertSame('QUERY_MAX_DEPTH_EXCEEDED', \$e->errorCode);
        }

        // 3. Превишена сложност: orders(first: 40) -> 5 + 40 * (1 + 2) = 125 > 50
        \$tooExpensive = [
            new SelectionNode(
                name: 'orders',
                arguments: ['first' => 40],
                children: [
                    new SelectionNode('id'),
                    new SelectionNode('customer'),
                ],
            ),
        ];

        try {
            guard->validate(tooExpensive);
            self::fail('Очакваше се QUERY_MAX_COMPLEXITY_EXCEEDED.');
        } catch (GraphQLSecurityException \$e) {
            self::assertSame('QUERY_MAX_COMPLEXITY_EXCEEDED', \$e->errorCode);
        }
    }
}
```

---

[⬅️ Предишна](02-04-GraphQL-Schema-DataLoader-And-Protection-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](03-00-WebSockets-SSE-And-Real-Time-Architecture.md)

© 2026 Dev-Library / Backend Ecosystems — REST API & GraphQL
