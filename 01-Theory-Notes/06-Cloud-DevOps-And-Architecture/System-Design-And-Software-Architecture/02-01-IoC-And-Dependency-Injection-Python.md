[⬅️ Предишна](02-00-Inversion-Of-Control-And-Dependency-Injection.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-IoC-And-Dependency-Injection-CSharp.md)

---

# 🐍 02-01. IoC & Dependency Injection — Python

**Резюме:** Практически наръчник за прилагане на **Inversion of Control** и **Dependency Injection** в **Python 3.11+**. Разглежда структурно типизиране с `typing.Protocol`, номинални интерфейси с `abc.ABC`, **Pure DI**, вградено DI в **FastAPI (`Depends`)**, контейнера **`dependency-injector`** и писане на бързи **Unit тестове** без monkey-patching.

---

## 1. Дефиниране на абстракции в Python (`Protocol` срещу `ABC`)

В Python има два основни начина за дефиниране на договори (интерфейси):

| Подход | Механизъм | Кога да го изберем |
| :--- | :--- | :--- |
| **`typing.Protocol`** *(Structural Subtyping)* | Имплементацията **не наследява** интерфейса. Достатъчно е да има същите методи и типове (статичен Duck Typing). | **Препоръчителен в модерен Python** — позволява лесно адаптиране на външни библиотеки и чисти тестови двойници. |
| **`abc.ABC` + `@abstractmethod`** *(Nominal Subtyping)* | Имплементацията **изрично наследява** базовия клас и хвърля `TypeError` при инстанциране, ако липсва метод. | Когато искаме строга йерархия и споделена базова логика между наследниците. |

```python
from typing import Protocol

class OrderRepository(Protocol):
    def save(self, order_id: str, amount: float) -> None: ...

class Notifier(Protocol):
    def notify(self, recipient: str, message: str) -> None: ...
```

---

## 2. Pure DI (Ръчна композиция в `Composition Root`)

За повечето Python приложения, CLI инструменти и AWS Lambda / Azure Functions функции, **Pure DI** е най-чистият и бърз подход без външни зависимости.

```python
from dataclasses import dataclass

# --- Инфраструктурни имплементации ---
class PostgresOrderRepository:
    def __init__(self, dsn: str) -> None:
        self._dsn = dsn

    def save(self, order_id: str, amount: float) -> None:
        print(f"[DB:{self._dsn}] Записана поръчка {order_id}: {amount:.2f} лв.")

class EmailNotifier:
    def notify(self, recipient: str, message: str) -> None:
        print(f"[Email -> {recipient}] {message}")

# --- Бизнес слой (зависи само от Protocol абстракциите) ---
@dataclass(frozen=True)
class CheckoutResult:
    order_id: str
    status: str

class CheckoutService:
    def __init__(self, repo: OrderRepository, notifier: Notifier) -> None:
        self._repo = repo
        self._notifier = notifier

    def process_checkout(self, order_id: str, amount: float, email: str) -> CheckoutResult:
        if amount <= 0:
            raise ValueError("Сумата трябва да е положителна.")

        self._repo.save(order_id, amount)
        self._notifier.notify(email, f"Поръчка {order_id} за {amount:.2f} лв. е потвърдена.")
        return CheckoutResult(order_id=order_id, status="CONFIRMED")

# --- Composition Root (Входна точка на приложението) ---
def build_application() -> CheckoutService:
    repo = PostgresOrderRepository(dsn="postgresql://prod-db:5432/orders")
    notifier = EmailNotifier()
    return CheckoutService(repo=repo, notifier=notifier)

if __name__ == "__main__":
    service = build_application()
    service.process_checkout("ORD-101", 199.90, "client@example.com")
```

---

## 3. Вградено DI в FastAPI (`Depends` и Lifetimes)

**FastAPI** притежава мощна вградена DI система чрез `Depends()`, която автоматично управлява графа от зависимости и жизнения им цикъл на ниво HTTP заявка:

```python
from functools import lru_cache
from typing import Annotated, Generator
from fastapi import Depends, FastAPI

app = FastAPI()

# 1. Singleton Lifetime (чрез @lru_cache — създава се веднъж за целия процес)
@lru_cache(maxsize=1)
def get_notifier() -> Notifier:
    return EmailNotifier()

# 2. Scoped Lifetime (чрез yield — създава се за една HTTP заявка и се затваря след нея)
class DbSession:
    def save(self, order_id: str, amount: float) -> None:
        print(f"[Scoped DB Session] Запис на {order_id}: {amount}")

    def close(self) -> None:
        print("[Scoped DB Session] Затваряне на връзката")

def get_db_session() -> Generator[OrderRepository, None, None]:
    session = DbSession()
    try:
        yield session
    finally:
        session.close()

# 3. Transient Service (създава се за всяка заявка с инжектирани зависимости)
def get_checkout_service(
    repo: Annotated[OrderRepository, Depends(get_db_session)],
    notifier: Annotated[Notifier, Depends(get_notifier)],
) -> CheckoutService:
    return CheckoutService(repo=repo, notifier=notifier)

@app.post("/orders/{order_id}")
def create_order(
    order_id: str,
    amount: float,
    email: str,
    service: Annotated[CheckoutService, Depends(get_checkout_service)],
):
    return service.process_checkout(order_id, amount, email)
```

---

## 4. Декларативен DI контейнер (`dependency-injector`)

За големи корпоративни системи извън уеб рамки (напр. фонови workers, Kafka consumers) библиотеката `dependency-injector` предоставя пълноценен IoC контейнер:

```python
from dependency_injector import containers, providers

class AppContainer(containers.DeclarativeContainer):
    config = providers.Configuration()

    # Singleton
    notifier = providers.Singleton(EmailNotifier)

    # Factory (Transient — нова инстанция при всяко извикване)
    order_repo = providers.Factory(
        PostgresOrderRepository,
        dsn=config.db.dsn,
    )

    checkout_service = providers.Factory(
        CheckoutService,
        repo=order_repo,
        notifier=notifier,
    )

# Composition Root
container = AppContainer()
container.config.db.dsn.from_env("DATABASE_URL", default="sqlite:///local.db")

service = container.checkout_service()
service.process_checkout("ORD-202", 75.00, "user@example.com")
```

---

## 5. Unit тестване (Без `unittest.mock.patch`)

Една от най-големите ползи от DI в Python е пълното елиминиране на крехкото `monkeypatch` / `@patch("module.Class")`. В тестовете просто подаваме леки **Fake** и **Spy** класове, които отговарят на `Protocol`:

```python
import pytest

class FakeOrderRepository:
    def __init__(self) -> None:
        self.saved: list[tuple[str, float]] = []

    def save(self, order_id: str, amount: float) -> None:
        self.saved.append((order_id, amount))

class SpyNotifier:
    def __init__(self) -> None:
        self.sent_messages: list[tuple[str, str]] = []

    def notify(self, recipient: str, message: str) -> None:
        self.sent_messages.append((recipient, message))

def test_checkout_service_saves_and_notifies() -> None:
    fake_repo = FakeOrderRepository()
    spy_notifier = SpyNotifier()
    service = CheckoutService(repo=fake_repo, notifier=spy_notifier)

    result = service.process_checkout("ORD-999", 120.00, "test@example.com")

    assert result.status == "CONFIRMED"
    assert fake_repo.saved == [("ORD-999", 120.00)]
    assert len(spy_notifier.sent_messages) == 1
    assert spy_notifier.sent_messages[0][0] == "test@example.com"

def test_checkout_service_rejects_negative_amount() -> None:
    service = CheckoutService(repo=FakeOrderRepository(), notifier=SpyNotifier())

    with pytest.raises(ValueError, match="положителна"):
        service.process_checkout("ORD-000", -10.00, "test@example.com")
```

---

## 6. Капани в Python при работа с DI
* **Използване на модулни сингълтони (`db = PostgresClient()` на ниво модул):** Кодът се изпълнява още при `import`, което блокира тестовете и създава скрити глобални зависимости. Винаги създавайте клиентите в `Composition Root` или във фабрична функция.
* **Mutable Default Arguments в `__init__`:** Никога не пишете `def __init__(self, repo: OrderRepository = PostgresOrderRepository()):` — това създава **твърда обвързаност** и споделя една и съща инстанция между всички обекти.

---

[⬅️ Предишна](02-00-Inversion-Of-Control-And-Dependency-Injection.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-02-IoC-And-Dependency-Injection-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
