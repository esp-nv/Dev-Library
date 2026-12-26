[⬅️ Предишна](05-03-01-Symfony-Console-Commands-IO-Signals-And-Exit-Codes-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-01-Symfony-Security-Authenticators-Firewalls-And-Voters-CheatSheet.md)

---

# 🐘 05-04-00. Symfony Security: Authenticators, Firewalls & Voters — Теория & Капани

**Резюме:** Как да разделите **автентикацията** (*кой е потребителят* през `stateless: true` firewall и `AbstractAuthenticator` / `SelfValidatingPassport`) от **оторизацията** (*какво има право да направи върху конкретен ресурс* през `Voter`) в **Symfony 7**.

---

## 1. Поток на проверката в Symfony Security

```text
HTTP Request ─► Firewall (pattern: ^/api, stateless: true)
                    │
                    ▼
          Authenticator::supports(request) ──► authenticate(request): Passport
                    │
         ┌──────────┴──────────┐
    AuthenticationException    Валиден TokenInterface
         ▼                         ▼
    401 Unauthorized         Controller / #[IsGranted] ─► AccessDecisionManager ─► Voter
                                                                   │
                                                        ┌──────────┴──────────┐
                                                      false                 true
                                                        ▼                     ▼
                                                  403 Forbidden        Бизнес операция
```

---

## 2. Роли срещу ресурсни `Voter` класове

| Механизъм | Какво решава | Кога е достатъчен |
| :--- | :--- | :--- |
| **Роля (`ROLE_ADMIN`, `ROLE_USER`)** | Груба принадлежност към група | Достъп до цял раздел (напр. админ панел) |
| **`Voter` (`INVOICE_EDIT`, `INVOICE_VOID`)** | Контекстно правило върху конкретен обект (`$subject`) и статус | Проверка за собственост (`$invoice->ownerId === $user->id`) и състояние (`draft`) |

По подразбиране стратегията на `AccessDecisionManager` е **`affirmative`** — достатъчно е **един** `Voter` да гласува `true` (`ACCESS_GRANTED`), за да мине достъпът. В `supports()` винаги проверявайте едновременно името на атрибута **и** точния клас на `$subject`.

---

## 3. Чести капани при Symfony Security

* **Забравено `stateless: true` на API firewall:** Без него Symfony създава PHP сесия и `PHPSESSID` бисквитка при всяка Bearer/API-key заявка, което отваря CSRF повърхност и натоварва session storage.
* **Връщане на `true` от `Authenticator::supports()` за всички заявки:** Когато хедърът `Authorization: Bearer ...` липсва, `supports()` трябва да върне `false` (не да хвърля изключение), за да може публичен ендпойнт или друг authenticator да обработи заявката.
* **Размазване на проверки за собственост из контролерите:** Условия като `if ($invoice->ownerId !== $user->id && !$this->isGranted('ROLE_ADMIN'))` се дублират и лесно се пропускат в нов ендпойнт. Централизирайте ги в `Voter` и ги извиквайте с `#[IsGranted('INVOICE_EDIT', subject: 'invoice')]` или `$this->denyAccessUnlessGranted(...)`.

---

[⬅️ Предишна](05-03-01-Symfony-Console-Commands-IO-Signals-And-Exit-Codes-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-01-Symfony-Security-Authenticators-Firewalls-And-Voters-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
