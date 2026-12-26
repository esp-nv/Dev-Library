[⬅️ Предишна](05-04-00-Symfony-Security-Authenticators-Firewalls-And-Voters.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-05-00-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails.md)

---

# 🐘 05-04-01. Symfony Security: Authenticators, Firewalls & Voters — Syntax & Cheat Sheet

**Резюме:** Stateless Bearer authenticator (`AbstractAuthenticator` + `SelfValidatingPassport`), ресурсен `InvoiceVoter` с проверка за собственост, статус и роля `ROLE_FINANCE_ADMIN`, както и **PHPUnit** тестове за всички решения (`ACCESS_GRANTED`, `ACCESS_DENIED`, `ACCESS_ABSTAIN`).

---

## 1. Stateless `BearerTokenAuthenticator` и `InvoiceVoter`

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonySecurity;

use Symfony\Component\HttpFoundation\JsonResponse;
use Symfony\Component\HttpFoundation\Request;
use Symfony\Component\HttpFoundation\Response;
use Symfony\Component\Security\Core\Authentication\Token\TokenInterface;
use Symfony\Component\Security\Core\Authorization\Voter\Voter;
use Symfony\Component\Security\Core\Exception\AuthenticationException;
use Symfony\Component\Security\Core\Exception\CustomUserMessageAuthenticationException;
use Symfony\Component\Security\Core\User\UserInterface;
use Symfony\Component\Security\Http\Authenticator\AbstractAuthenticator;
use Symfony\Component\Security\Http\Authenticator\Passport\Badge\UserBadge;
use Symfony\Component\Security\Http\Authenticator\Passport\Passport;
use Symfony\Component\Security\Http\Authenticator\Passport\SelfValidatingPassport;

interface ApiTokenLookupInterface
{
    public function findUserIdentifierByTokenHash(string \$sha256Hex): ?string;
}

final readonly class AppUser implements UserInterface
{
    /**
     * @param list<string> \$roles
     */
    public function __construct(
        public string \$id,
        public array \$roles = ['ROLE_USER'],
    ) {}

    public function getRoles(): array
    {
        return array_values(array_unique([...\$this->roles, 'ROLE_USER']));
    }

    public function eraseCredentials(): void {}

    public function getUserIdentifier(): string
    {
        return \$this->id;
    }
}

final readonly class InvoiceResource
{
    public function __construct(
        public int \$id,
        public string \$ownerId,
        public bool \$isFinalized,
    ) {}
}

final class BearerTokenAuthenticator extends AbstractAuthenticator
{
    public function __construct(
        private readonly ApiTokenLookupInterface \$tokens,
    ) {}

    public function supports(Request \$request): ?bool
    {
        return str_starts_with(\$request->headers->get('Authorization', ''), 'Bearer ');
    }

    public function authenticate(Request \$request): Passport
    {
        header = request->headers->get('Authorization', '');
        plainToken = trim(substr(header, 7));

        if (\$plainToken === '') {
            throw new CustomUserMessageAuthenticationException('Липсва Bearer токен.');
        }

        \$tokenHash = hash('sha256', \(plainToken);\)userIdentifier = this->tokens->findUserIdentifierByTokenHash(tokenHash);

        if (\$userIdentifier === null) {
            throw new CustomUserMessageAuthenticationException('Невалиден или изтекъл токен.');
        }

        return new SelfValidatingPassport(new UserBadge(\$userIdentifier));
    }

    public function onAuthenticationSuccess(
        Request \$request,
        TokenInterface \$token,
        string \$firewallName,
    ): ?Response {
        return null;
    }

    public function onAuthenticationFailure(
        Request \$request,
        AuthenticationException \$exception,
    ): ?Response {
        return new JsonResponse(
            [
                'type' => 'https://example.com',
                'title' => 'Неуспешна автентикация',
                'status' => Response::HTTP_UNAUTHORIZED,
            ],
            Response::HTTP_UNAUTHORIZED,
            [
                'Content-Type' => 'application/problem+json',
                'WWW-Authenticate' => 'Bearer',
            ],
        );
    }
}

/**
 * @extends Voter<string, InvoiceResource>
 */
final class InvoiceVoter extends Voter
{
    public const string EDIT = 'INVOICE_EDIT';

    protected function supports(string attribute, mixed subject): bool
    {
        return \(attribute === self::EDIT &&\)subject instanceof InvoiceResource;
    }

    protected function voteOnAttribute(string \$attribute, mixed subject, TokenInterface token): bool
    {
        user = token->getUser();
        if (!\$user instanceof AppUser) {
            return false;
        }

        if (\$subject->isFinalized) {
            return false;
        }

        return subject->ownerId === user->id
            || in_array('ROLE_FINANCE_ADMIN', \$user->getRoles(), true);
    }
}
```

---

## 2. Unit тестове (`PHPUnit`)

```php
<?php

declare(strict_types=1);

namespace DevLibrary\SymfonySecurity\Tests;

use DevLibrary\SymfonySecurity\AppUser;
use DevLibrary\SymfonySecurity\InvoiceResource;
use DevLibrary\SymfonySecurity\InvoiceVoter;
use PHPUnit\Framework\TestCase;
use Symfony\Component\Security\Core\Authentication\Token\UsernamePasswordToken;
use Symfony\Component\Security\Core\Authorization\Voter\VoterInterface;

final class SecurityVoterTest extends TestCase
{
    public function testEnforcesOwnershipRoleAndFinalizedLockInInvoiceVoter(): void
    {
        \$voter = new InvoiceVoter();
        \(draft = new InvoiceResource(id: 10, ownerId: 'user-1', isFinalized: false);\)finalized = new InvoiceResource(id: 11, ownerId: 'user-1', isFinalized: true);

        \$ownerToken = new UsernamePasswordToken(new AppUser('user-1'), 'api', ['ROLE_USER']);
        \(strangerToken = new UsernamePasswordToken(new AppUser('user-2'), 'api', ['ROLE_USER']);\)adminToken = new UsernamePasswordToken(new AppUser('admin-1', ['ROLE_FINANCE_ADMIN']), 'api', ['ROLE_FINANCE_ADMIN']);

        self::assertSame(VoterInterface::ACCESS_GRANTED, \$voter->vote(ownerToken, draft, [InvoiceVoter::EDIT]));
        self::assertSame(VoterInterface::ACCESS_DENIED, \$voter->vote(strangerToken, draft, [InvoiceVoter::EDIT]));
        self::assertSame(VoterInterface::ACCESS_GRANTED, \$voter->vote(adminToken, draft, [InvoiceVoter::EDIT]));
        self::assertSame(VoterInterface::ACCESS_DENIED, \$voter->vote(ownerToken, finalized, [InvoiceVoter::EDIT]));
        self::assertSame(VoterInterface::ACCESS_ABSTAIN, \$voter->vote(ownerToken, draft, ['OTHER_ATTR']));
    }
}
```

---

[⬅️ Предишна](05-04-00-Symfony-Security-Authenticators-Firewalls-And-Voters.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-05-00-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
