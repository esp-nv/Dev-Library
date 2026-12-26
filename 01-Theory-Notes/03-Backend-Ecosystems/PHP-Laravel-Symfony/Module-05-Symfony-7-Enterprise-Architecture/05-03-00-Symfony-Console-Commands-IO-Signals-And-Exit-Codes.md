[⬅️ Предишна](05-03-00-Symfony-Console-Commands-IO-Signals-And-Exit-Codes.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-00-Symfony-Security-Authenticators-Firewalls-And-Voters.md)

---

# 🐘 05-03-01. Symfony Console: Commands, IO, Signals & Exit Codes — Syntax & Cheat Sheet

**Резюме:** Продукционна команда `PruneExpiredTokensCommand` в **Symfony 7** (`PHP 8.3+`) с `#[AsCommand]`, валидация на `--batch-size` (`Command::INVALID`), `--dry-run`, `SignalableCommandInterface` за `SIGTERM`/`SIGINT` и **PHPUnit** тестове чрез `CommandTester`.

---

## 1. Команда с `--batch-size`, `--dry-run` и `SignalableCommandInterface`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyConsole;

use Symfony\Component\Console\Attribute\AsCommand;
use Symfony\Component\Console\Command\Command;
use Symfony\Component\Console\Command\SignalableCommandInterface;
use Symfony\Component\Console\Input\InputInterface;
use Symfony\Component\Console\Input\InputOption;
use Symfony\Component\Console\Output\OutputInterface;
use Symfony\Component\Console\Style\SymfonyStyle;

interface ExpiredTokenStoreInterface
{
    public function countExpired(): int;

    public function deleteExpiredBatch(int \$limit): int;
}

#[AsCommand(
    name: 'app:tokens:prune',
    description: 'Изтрива изтекли API токени на партиди с поддръжка на --dry-run и SIGTERM.',
)]
final class PruneExpiredTokensCommand extends Command implements SignalableCommandInterface
{
    private bool \$shouldStop = false;

    public function __construct(
        private readonly ExpiredTokenStoreInterface \$store,
    ) {
        parent::__construct();
    }

    protected function configure(): void
    {
        \$this
            ->addOption('batch-size', 'b', InputOption::VALUE_REQUIRED, 'Размер на партидата (1..1000)', '100')
            ->addOption('dry-run', null, InputOption::VALUE_NONE, 'Само отчита без да изтрива записи');
    }

    /**
     * @return list<int>
     */
    public function getSubscribedSignals(): array
    {
        return defined('SIGTERM') && defined('SIGINT') ? [\SIGTERM, \SIGINT] :;
    }

    public function handleSignal(int \$signal, int|false \$previousExitCode = 0): int|false
    {
        \$this->shouldStop = true;

        return false;
    }

    protected function execute(InputInterface \$input, OutputInterface \$output): int
    {
        \$io = new SymfonyStyle(\$input, \$output);
        \$rawBatchSize = \$input->getOption('batch-size');

        if (!is_string(\$rawBatchSize) || preg_match('/^\d{1,4}\$/', \$rawBatchSize) !== 1) {
            \$io->getErrorStyle()->error('Опцията --batch-size трябва да е цяло число между 1 и 1000.');

            return Command::INVALID;
        }

        \$batchSize = (int) \$rawBatchSize;
        if (\$batchSize < 1 || \$batchSize > 1000) {
            \$io->getErrorStyle()->error('Опцията --batch-size трябва да е между 1 и 1000.');

            return Command::INVALID;
        }

        if ((bool) \$input->getOption('dry-run')) {
            \$pending = \$this->store->countExpired();
            \$io->note(sprintf('Dry-run: открити %d изтекли токена.', \$pending));

            return Command::SUCCESS;
        }

        \$totalDeleted = 0;
        while (!\$this->shouldStop) {
            \$deleted = \$this->store->deleteExpiredBatch(\$batchSize);
            \$totalDeleted += \$deleted;

            if (\$deleted < \$batchSize) {
                break;
            }
        }

        \$io->success(sprintf('Изтрити токени: %d.', \$totalDeleted));

        return Command::SUCCESS;
    }
}
```

---

## 2. Unit тестове (`PHPUnit` + `CommandTester`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonyConsole\Tests;

use DevLibrary\SymfonyConsole\ExpiredTokenStoreInterface;
use DevLibrary\SymfonyConsole\PruneExpiredTokensCommand;
use PHPUnit\Framework\TestCase;
use Symfony\Component\Console\Command\Command;
use Symfony\Component\Console\Tester\CommandTester;

final class PruneExpiredTokensCommandTest extends TestCase
{
    public function testValidatesBatchSizeAndSupportsDryRunWithoutDeleting(): void
    {
        \$store = new class implements ExpiredTokenStoreInterface {
            public int \$remaining = 250;

            public function countExpired(): int
            {
                return \$this->remaining;
            }

            public function deleteExpiredBatch(int \$limit): int
            {
                \$removed = min(\$limit, \$this->remaining);
                \$this->remaining -= \$removed;

                return \$removed;
            }
        };

        \$tester = new CommandTester(new PruneExpiredTokensCommand(\$store));

        self::assertSame(Command::INVALID, \$tester->execute(['--batch-size' => '0']));
        self::assertSame(250, \$store->remaining);

        self::assertSame(Command::SUCCESS, \$tester->execute(['--dry-run' => true]));
        self::assertSame(250, \$store->remaining);
        self::assertStringContainsString('250', \$tester->getDisplay());

        self::assertSame(Command::SUCCESS, \$tester->execute(['--batch-size' => '100']));
        self::assertSame(0, \$store->remaining);
    }
}
```

---

[⬅️ Предишна](05-03-00-Symfony-Console-Commands-IO-Signals-And-Exit-Codes.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-00-Symfony-Security-Authenticators-Firewalls-And-Voters.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
