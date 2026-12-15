[⬅️ Предишна](20-00-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-02-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-CSharp.md)

---

# 🐍 20-01. Evolutionary Architecture, Legacy Modernization & Strangler Fig Patterns — Python

**Резюме:** Продукционна имплементация на шаблоните за **еволюционна архитектура (Evolutionary Architecture) и поетапна модернизация на наследени системи (Legacy Modernization)** в **Python 3.11+**. Покрива **Strangler Fig Router** с детерминистично канари пренасочване (Consistent Canary Bucketing), **Branch by Abstraction**, **Anti-Corruption Layer (ACL)** за изолация на модерния домейн от остарели схеми, **Parallel Run / Shadow Traffic Runner** с автоматично откриване на разминавания (*diff*), **Architectural Fitness Functions** за статична и runtime проверка на архитектурни правила, продукционни Python инструменти (**`import-linter`**, **`scientist` / `unleash-client`**, **`pydantic`**, **`debezium` + `kafka`**) и изолирани **`pytest`** тестове.

---

## 1. Anti-Corruption Layer (ACL) & Branch by Abstraction

Изолира чистия домейн модел (`Invoice`) от наследената система с неясни типове, кодове за статус и неконсистентно именуване (`LegacyBillingSoapClient`), като позволява безопасно превключване чрез обща абстракция (`BillingGateway`):

```python
from __future__ import annotations

from dataclasses import dataclass
from decimal import Decimal
from enum import Enum
from typing import Protocol


class InvoiceStatus(str, Enum):
    PENDING = "PENDING"
    PAID = "PAID"
    OVERDUE = "OVERDUE"


@dataclass(frozen=True)
class Invoice:
    """Чист домейн модел в модерната система (без следи от Legacy схемата)."""

    invoice_id: str
    customer_id: str
    amount: Decimal
    currency: str
    status: InvoiceStatus


class BillingGateway(Protocol):
    """Абстракция за Branch by Abstraction — позволява безболезнена смяна на имплементацията."""

    def get_invoice(self, invoice_id: str) -> Invoice: ...


class LegacyBillingSystem:
    """Симулация на стара система с остарели ключове, низови числа и числови статус кодове."""

    def fetch_raw_record(self, inv_num: str) -> dict[str, object]:
        return {
            "INV_NO": inv_num,
            "CUST_CD": "C-00981",
            "AMT_STR": "149.90",
            "CCY_ID": 978,  # ISO-4217 числов код за EUR
            "STAT_FLG": 2,  # 1=Open, 2=Settled, 9=Delinquent
        }


class LegacyBillingAclAdapter:
    """Anti-Corruption Layer (ACL): превежда Legacy структурите и грешките към чистия домейн."""

    _CURRENCY_MAP: dict[int, str] = {978: "EUR", 840: "USD", 975: "BGN"}
    _STATUS_MAP: dict[int, InvoiceStatus] = {
        1: InvoiceStatus.PENDING,
        2: InvoiceStatus.PAID,
        9: InvoiceStatus.OVERDUE,
    }

    def __init__(self, legacy_client: LegacyBillingSystem) -> None:
        self._legacy = legacy_client

    def get_invoice(self, invoice_id: str) -> Invoice:
        raw = self._legacy.fetch_raw_record(invoice_id)

        raw_currency = int(str(raw["CCY_ID"]))
        raw_status = int(str(raw["STAT_FLG"]))

        if raw_currency not in self._CURRENCY_MAP:
            raise ValueError(f"Неподдържан Legacy валутен код: {raw_currency}")
        if raw_status not in self._STATUS_MAP:
            raise ValueError(f"Непознат Legacy статус флаг: {raw_status}")

        return Invoice(
            invoice_id=str(raw["INV_NO"]),
            customer_id=str(raw["CUST_CD"]),
            amount=Decimal(str(raw["AMT_STR"])),
            currency=self._CURRENCY_MAP[raw_currency],
            status=self._STATUS_MAP[raw_status],
        )


class ModernBillingService:
    """Новата микроуслуга, която работи директно с чистия домейн модел."""

    def __init__(self, invoices: dict[str, Invoice]) -> None:
        self._invoices = invoices

    def get_invoice(self, invoice_id: str) -> Invoice:
        return self._invoices[invoice_id]
```

---

## 2. Strangler Fig Router & Parallel Shadow Runner

**Strangler Fig Router** насочва детерминистичен процент от потребителите/ключовете към новата услуга (чрез SHA-256 хеширане за консистентност), а **Shadow Runner** изпълнява и двете системи паралелно в режим *Dark Launch*, връщайки резултата от контролната (Legacy) система и записвайки всяко разминаване:

```python
import hashlib
from dataclasses import dataclass, field
from typing import Callable, Generic, TypeVar

TReq = TypeVar("TReq")
TRes = TypeVar("TRes")


class StranglerFigRouter(Generic[TReq, TRes]):
    """Постепенно пренасочва трафика от Legacy към Modern система с детерминистичен канари процент."""

    def __init__(
        self,
        legacy_handler: Callable[[TReq], TRes],
        modern_handler: Callable[[TReq], TRes],
        canary_percentage: int = 0,
    ) -> None:
        if not 0 <= canary_percentage <= 100:
            raise ValueError("canary_percentage трябва да е между 0 и 100.")
        self._legacy = legacy_handler
        self._modern = modern_handler
        self.canary_percentage = canary_percentage

    def _bucket_for_key(self, routing_key: str) -> int:
        digest = hashlib.sha256(routing_key.encode("utf-8")).digest()
        value = int.from_bytes(digest[:4], byteorder="big")
        return value % 100  # Детерминистична кофа в [0, 99]

    def route(self, routing_key: str, request: TReq) -> tuple[str, TRes]:
        if self.canary_percentage == 0:
            return ("legacy", self._legacy(request))
        if self.canary_percentage == 100:
            return ("modern", self._modern(request))

        bucket = self._bucket_for_key(routing_key)
        if bucket < self.canary_percentage:
            return ("modern", self._modern(request))
        return ("legacy", self._legacy(request))


@dataclass(frozen=True)
class ShadowMismatch(Generic[TReq, TRes]):
    request: TReq
    control_result: TRes
    candidate_result: TRes | None
    candidate_error: str | None = None


@dataclass
class ShadowExperimentRunner(Generic[TReq, TRes]):
    """Parallel Run (GitHub Scientist стил): връща control, но верифицира candidate в сянка."""

    control_fn: Callable[[TReq], TRes]
    candidate_fn: Callable[[TReq], TRes]
    comparator: Callable[[TRes, TRes], bool] = lambda a, b: a == b
    mismatches: list[ShadowMismatch[TReq, TRes]] = field(default_factory=list)
    total_runs: int = 0

    def execute(self, request: TReq) -> TRes:
        self.total_runs += 1
        control_value = self.control_fn(request)

        try:
            candidate_value = self.candidate_fn(request)
            if not self.comparator(control_value, candidate_value):
                self.mismatches.append(
                    ShadowMismatch(
                        request=request,
                        control_result=control_value,
                        candidate_result=candidate_value,
                    )
                )
        except Exception as exc:  # Новата система не бива да чупи продукционния отговор
            self.mismatches.append(
                ShadowMismatch(
                    request=request,
                    control_result=control_value,
                    candidate_result=None,
                    candidate_error=f"{type(exc).__name__}: {exc}",
                )
            )

        return control_value
```

---

## 3. Architectural Fitness Functions

Автоматизирани проверки на архитектурни правила (напр. забрана слоят `domain` да зависи директно от модули в `legacy` или `infrastructure`), които се изпълняват като част от тестовия пакет в CI/CD:

```python
import ast
from dataclasses import dataclass


@dataclass(frozen=True)
class DependencyViolation:
    source_module: str
    forbidden_import: str


def verify_layer_isolation(
    module_sources: dict[str, str],
    domain_prefix: str,
    forbidden_prefixes: tuple[str, ...],
) -> list[DependencyViolation]:
    """
    Fitness Function: анализира AST дървото на Python модулите и гарантира,
    че домейновият слой не съдържа забранени импорти към Legacy/Infrastructure.
    """
    violations: list[DependencyViolation] = []

    for module_name, source_code in module_sources.items():
        if not module_name.startswith(domain_prefix):
            continue

        tree = ast.parse(source_code, filename=module_name)
        for node in ast.walk(tree):
            imported_names: list[str] = []
            if isinstance(node, ast.Import):
                imported_names.extend(alias.name for alias in node.names)
            elif isinstance(node, ast.ImportFrom) and node.module is not None:
                imported_names.append(node.module)

            for imp in imported_names:
                if imp.startswith(forbidden_prefixes):
                    violations.append(DependencyViolation(source_module=module_name, forbidden_import=imp))

    return violations
```

---

## 4. Продукционни Инструменти в Python Екосистемата

* **`import-linter`:** Индустриален инструмент за дефиниране на архитектурни договори (*Contracts* — Layers, Independence, Forbidden Modules) като Fitness Functions в CI/CD.
* **`unleash-client-python` / `openfeature-sdk`:** Стандартизирано управление на Feature Flags за **Branch by Abstraction** и процентно канари превключване в **Strangler Fig**.
* **`pydantic` (v2):** Строга валидация и трансформация на схеми на границата на **Anti-Corruption Layer (ACL)**.
* **`debezium` + `kafka-python` / `faststream`:** Change Data Capture (CDC) за синхронизация без престой по време на *Expand & Contract* миграция на бази данни.

---

## 5. Unit Тестове (`pytest`)

```python
from decimal import Decimal
import pytest


def test_acl_translates_legacy_payload_to_clean_domain_model() -> None:
    legacy_system = LegacyBillingSystem()
    gateway: BillingGateway = LegacyBillingAclAdapter(legacy_system)

    invoice = gateway.get_invoice("INV-2026-01")

    assert invoice == Invoice(
        invoice_id="INV-2026-01",
        customer_id="C-00981",
        amount=Decimal("149.90"),
        currency="EUR",
        status=InvoiceStatus.PAID,
    )


def test_strangler_fig_router_splits_traffic_deterministically() -> None:
    router = StranglerFigRouter(
        legacy_handler=lambda req: f"legacy:{req}",
        modern_handler=lambda req: f"modern:{req}",
        canary_percentage=30,
    )

    # Един и същ routing_key винаги попада в един и същ клон (Sticky Routing)
    first_call = router.route("tenant-alpha", "payload")
    second_call = router.route("tenant-alpha", "payload")
    assert first_call == second_call

    # При 100% канари трафик всички заявки отиват към модерната услуга
    router.canary_percentage = 100
    target, response = router.route("tenant-any", "payload")
    assert target == "modern"
    assert response == "modern:payload"


def test_shadow_experiment_runner_captures_mismatches_without_failing_caller() -> None:
    def legacy_tax(amount: Decimal) -> Decimal:
        return (amount * Decimal("0.20")).quantize(Decimal("0.01"))

    def buggy_modern_tax(amount: Decimal) -> Decimal:
        if amount > Decimal("1000"):
            raise RuntimeError("Грешка при големи суми в новата услуга")
        return (amount * Decimal("0.19")).quantize(Decimal("0.01"))  # Бъг: 19% вместо 20%

    runner = ShadowExperimentRunner(control_fn=legacy_tax, candidate_fn=buggy_modern_tax)

    # Потребителят винаги получава верния отговор от Legacy системата
    assert runner.execute(Decimal("100.00")) == Decimal("20.00")
    assert runner.execute(Decimal("2000.00")) == Decimal("400.00")

    assert runner.total_runs == 2
    assert len(runner.mismatches) == 2
    assert runner.mismatches[0].candidate_result == Decimal("19.00")
    assert runner.mismatches[1].candidate_error == "RuntimeError: Грешка при големи суми в новата услуга"


def test_architectural_fitness_function_blocks_legacy_imports_in_domain() -> None:
    codebase = {
        "app.domain.invoice": "from decimal import Decimal\nfrom app.domain.status import Status\n",
        "app.domain.bad_service": "from app.legacy.soap_client import LegacyClient\n",
        "app.acl.adapter": "from app.legacy.soap_client import LegacyClient\n",  # Позволено извън domain
    }

    violations = verify_layer_isolation(
        module_sources=codebase,
        domain_prefix="app.domain",
        forbidden_prefixes=("app.legacy", "app.infrastructure"),
    )

    assert violations == [
        DependencyViolation(
            source_module="app.domain.bad_service",
            forbidden_import="app.legacy.soap_client",
        )
    ]
```

---

[⬅️ Предишна](20-00-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-02-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-CSharp.md)

© 2026 Dev-Library / Software Architecture & Design Patterns


