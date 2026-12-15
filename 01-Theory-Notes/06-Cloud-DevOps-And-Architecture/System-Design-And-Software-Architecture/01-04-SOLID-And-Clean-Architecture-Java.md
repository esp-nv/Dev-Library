[⬅️ Предишна](01-03-SOLID-And-Clean-Architecture-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-00-Creational-Design-Patterns.md)

---

# ☕ 01-04. SOLID Principles & Clean / Hexagonal Architecture — Java

**Резюме:** Продукционна имплементация на **SOLID принципите** и **Clean / Hexagonal Architecture (Ports & Adapters)** в **Java 21+**. Покрива богат **Domain Layer** с неизменяем **`Money` `record` Value Object** (използващ `BigDecimal` и `Currency` за пълна финансова точност) и **`Order` Entity** с капсулирани бизнес инварианти (**SRP**), отворени за разширение ценови стратегии (**OCP** & **LSP**), изолирани **Driven Ports** чрез ролеви интерфейси (**ISP** & **DIP**), чист **`PlaceOrderUseCase`** без зависимости към външни библиотеки, **Driven Adapters**, продукционни JVM инструменти (**Spring Boot Hexagonal**, **ArchUnit**, **Spring Data JPA Adapters**) и изолирани **JUnit 5** тестове.

---

## 1. Domain Layer: Value Objects, Entities & Business Invariants (SRP)

Най-вътрешният слой не импортира Spring, Jakarta Persistence или външни библиотеки. Бизнес инвариантите са защитени чрез компактни конструктори в Java `record` и капсулирани методи в Entity класа:

```java
package com.devlibrary.architecture.solidclean;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.ArrayList;
import java.util.Currency;
import java.util.List;
import java.util.Map;
import java.util.Objects;
import java.util.Optional;
import java.util.UUID;
import java.util.concurrent.ConcurrentHashMap;

final class DomainException extends RuntimeException {
    public DomainException(String message) {
        super(message);
    }
}

record Money(BigDecimal amount, Currency currency) {
    public Money {
        Objects.requireNonNull(amount, "Паричната сума не може да е null.");
        Objects.requireNonNull(currency, "Валутата не може да е null.");
        if (amount.compareTo(BigDecimal.ZERO) < 0) {
            throw new DomainException("Паричната сума не може да бъде отрицателна.");
        }
        amount = amount.setScale(2, RoundingMode.HALF_UP);
    }

    public static Money of(String amount, String isoCurrencyCode) {
        if (isoCurrencyCode == null || isoCurrencyCode.isBlank()) {
            throw new DomainException("Валутният код не може да е празен.");
        }
        try {
            return new Money(new BigDecimal(amount), Currency.getInstance(isoCurrencyCode.trim().toUpperCase()));
        } catch (IllegalArgumentException ex) {
            throw new DomainException("Невалиден ISO валутен код: " + isoCurrencyCode);
        }
    }

    public static Money zero(Currency currency) {
        return new Money(BigDecimal.ZERO, currency);
    }

    public Money add(Money other) {
        ensureSameCurrency(other);
        return new Money(this.amount.add(other.amount), this.currency);
    }

    public Money multiply(int quantity) {
        if (quantity < 0) {
            throw new DomainException("Множителят не може да е отрицателен.");
        }
        return new Money(this.amount.multiply(BigDecimal.valueOf(quantity)), this.currency);
    }

    public Money subtract(Money other) {
        ensureSameCurrency(other);
        if (other.amount.compareTo(this.amount) > 0) {
            throw new DomainException("Отстъпката не може да надвишава общата сума.");
        }
        return new Money(this.amount.subtract(other.amount), this.currency);
    }

    private void ensureSameCurrency(Money other) {
        if (!this.currency.equals(other.currency)) {
            throw new DomainException("Несъвместими валути: " + this.currency + " и " + other.currency + ".");
        }
    }
}

enum OrderStatus {
    DRAFT,
    PAID,
    CANCELLED
}

record OrderLine(String sku, int quantity, Money unitPrice) {
    public OrderLine {
        if (sku == null || sku.isBlank()) {
            throw new DomainException("SKU кодът на артикула не може да е празен.");
        }
        if (quantity <= 0) {
            throw new DomainException("Количеството трябва да е положително число.");
        }
        Objects.requireNonNull(unitPrice, "unitPrice не може да е null.");
        sku = sku.trim();
    }

    public Money lineTotal() {
        return unitPrice.multiply(quantity);
    }
}

final class Order {
    private final UUID orderId;
    private final String customerId;
    private final List<OrderLine> lines;
    private OrderStatus status;
    private Money discountApplied;

    public Order(String customerId, List<OrderLine> lines) {
        if (customerId == null || customerId.isBlank()) {
            throw new DomainException("Поръчката изисква валиден customerId.");
        }
        if (lines == null || lines.isEmpty()) {
            throw new DomainException("Поръчката не може да бъде празна.");
        }

        this.orderId = UUID.randomUUID();
        this.customerId = customerId.trim();
        this.lines = List.copyOf(lines);
        this.status = OrderStatus.DRAFT;
        this.discountApplied = Money.zero(this.lines.getFirst().unitPrice().currency());
    }

    public UUID orderId() { return orderId; }
    public String customerId() { return customerId; }
    public List<OrderLine> lines() { return lines; }
    public OrderStatus status() { return status; }
    public Money discountApplied() { return discountApplied; }

    public Money subtotal() {
        Currency currency = lines.getFirst().unitPrice().currency();
        return lines.stream()
                .map(OrderLine::lineTotal)
                .reduce(Money.zero(currency), Money::add);
    }

    public Money total() {
        return subtotal().subtract(discountApplied);
    }

    public void applyDiscount(Money discount) {
        if (status != OrderStatus.DRAFT) {
            throw new DomainException("Отстъпка може да се прилага само към поръчки в статус DRAFT.");
        }
        this.discountApplied = discount;
    }

    public void markAsPaid() {
        if (status != OrderStatus.DRAFT) {
            throw new DomainException("Невалиден преход към PAID от статус " + status + ".");
        }
        this.status = OrderStatus.PAID;
    }
}
```

---

## 2. Open/Closed Principle (OCP) & Liskov Substitution (LSP): Ценови Политики

Нови правила за отстъпки се добавят чрез нови класове или `sealed` имплементации на `DiscountPolicy`, без промяна в `PlaceOrderUseCase`:

```java
interface DiscountPolicy {
    Money calculateDiscount(Order order);
}

final class NoDiscountPolicy implements DiscountPolicy {
    @Override
    public Money calculateDiscount(Order order) {
        return Money.zero(order.subtotal().currency());
    }
}

final class PercentageDiscountPolicy implements DiscountPolicy {
    private final BigDecimal percent;

    public PercentageDiscountPolicy(BigDecimal percent) {
        if (percent.compareTo(BigDecimal.ZERO) < 0 || percent.compareTo(BigDecimal.valueOf(100)) > 0) {
            throw new DomainException("Процентът отстъпка трябва да е между 0 и 100.");
        }
        this.percent = percent;
    }

    @Override
    public Money calculateDiscount(Order order) {
        Money sub = order.subtotal();
        BigDecimal rawDiscount = sub.amount()
                .multiply(percent)
                .divide(BigDecimal.valueOf(100), 2, RoundingMode.HALF_UP);
        return new Money(rawDiscount, sub.currency());
    }
}

final class ThresholdFixedDiscountPolicy implements DiscountPolicy {
    private final Money minSubtotal;
    private final Money fixedDiscount;

    public ThresholdFixedDiscountPolicy(Money minSubtotal, Money fixedDiscount) {
        this.minSubtotal = minSubtotal;
        this.fixedDiscount = fixedDiscount;
    }

    @Override
    public Money calculateDiscount(Order order) {
        Money sub = order.subtotal();
        if (!sub.currency().equals(minSubtotal.currency())) {
            return Money.zero(sub.currency());
        }
        return sub.amount().compareTo(minSubtotal.amount()) >= 0
                ? fixedDiscount
                : Money.zero(sub.currency());
    }
}
```

---

## 3. Application Layer: Ports (ISP & DIP) & `PlaceOrderUseCase`

Дефинираме малки, специализирани интерфейси (**ISP**), от които Use Case-ът зависи (**DIP**). Приложният слой не познава JPA, JDBC или външни HTTP клиенти:

```java
interface OrderRepositoryPort {
    void save(Order order);
    Optional<Order> findById(UUID orderId);
}

interface PaymentGatewayPort {
    String charge(String customerId, Money amount, UUID referenceId);
}

interface OrderNotificationPort {
    void sendOrderConfirmed(String customerId, UUID orderId, Money total);
}

record PlaceOrderItemDto(String sku, int quantity, String unitPrice, String currency) {}
record PlaceOrderCommand(String customerId, List<PlaceOrderItemDto> items) {}
record PlaceOrderResult(UUID orderId, Money totalPaid, String transactionId) {}

final class PlaceOrderUseCase {
    private final OrderRepositoryPort repository;
    private final PaymentGatewayPort paymentGateway;
    private final OrderNotificationPort notifier;
    private final DiscountPolicy discountPolicy;

    public PlaceOrderUseCase(
            OrderRepositoryPort repository,
            PaymentGatewayPort paymentGateway,
            OrderNotificationPort notifier,
            DiscountPolicy discountPolicy
    ) {
        this.repository = Objects.requireNonNull(repository);
        this.paymentGateway = Objects.requireNonNull(paymentGateway);
        this.notifier = Objects.requireNonNull(notifier);
        this.discountPolicy = discountPolicy != null ? discountPolicy : new NoDiscountPolicy();
    }

    public PlaceOrderResult execute(PlaceOrderCommand command) {
        List<OrderLine> lines = command.items().stream()
                .map(i -> new OrderLine(i.sku(), i.quantity(), Money.of(i.unitPrice(), i.currency())))
                .toList();

        Order order = new Order(command.customerId(), lines);

        Money discount = discountPolicy.calculateDiscount(order);
        order.applyDiscount(discount);

        String txId = paymentGateway.charge(order.customerId(), order.total(), order.orderId());
        order.markAsPaid();

        repository.save(order);
        notifier.sendOrderConfirmed(order.customerId(), order.orderId(), order.total());

        return new PlaceOrderResult(order.orderId(), order.total(), txId);
    }
}
```

---

## 4. Driven Adapters & Продукционни Инструменти в Java / JVM

Примери за чисти адаптери и как се свързват в продукционния **Composition Root** (`@Configuration` клас в Spring Boot):

```java
final class InMemoryOrderRepository implements OrderRepositoryPort {
    private final Map<UUID, Order> storage = new ConcurrentHashMap<>();

    @Override
    public void save(Order order) {
        storage.put(order.orderId(), order);
    }

    @Override
    public Optional<Order> findById(UUID orderId) {
        return Optional.ofNullable(storage.get(orderId));
    }
}

final class FakePaymentGateway implements PaymentGatewayPort {
    record ChargeCall(String customerId, Money amount, UUID referenceId) {}

    private final boolean shouldFail;
    final List<ChargeCall> chargedCalls = new ArrayList<>();

    public FakePaymentGateway(boolean shouldFail) {
        this.shouldFail = shouldFail;
    }

    @Override
    public String charge(String customerId, Money amount, UUID referenceId) {
        if (shouldFail) {
            throw new IllegalStateException("Плащането е отказано от външния доставчик.");
        }
        chargedCalls.add(new ChargeCall(customerId, amount, referenceId));
        return "tx_" + referenceId.toString().substring(0, 8);
    }
}

final class SpyNotificationAdapter implements OrderNotificationPort {
    record SentMessage(String customerId, UUID orderId, Money total) {}

    final List<SentMessage> sentMessages = new ArrayList<>();

    @Override
    public void sendOrderConfirmed(String customerId, UUID orderId, Money total) {
        sentMessages.add(new SentMessage(customerId, orderId, total));
    }
}
```

* **ArchUnit (Автоматизирана проверка на Dependency Rule):** С библиотека като `ArchUnit` в CI/CD теста се гарантира `noClasses().that().resideInAPackage("..domain..").should().dependOnClassesThat().resideInAnyPackage("..adapter..", "..springframework..", "..jakarta..")`.
* **Spring Data JPA Adapter (Driven Adapter):** Отделен `@Entity class OrderJpaEntity` в инфраструктурния слой се мапва към и от чистия `Order` домейн модел вътре в `JpaOrderRepositoryAdapter`.
* **Spring `@Configuration` (Composition Root):** Единствен конфигурационен клас инстанцира `PlaceOrderUseCase` като `@Bean`, без самите класове в `domain` и `application` да съдържат `@Service` или `@Component` анотации.

---

## 5. Unit Тестове (JUnit 5)

```java
package com.devlibrary.architecture.solidclean;

import org.junit.jupiter.api.Test;

import java.math.BigDecimal;
import java.util.List;
import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class SolidAndCleanArchitectureTest {

    @Test
    void moneyAndOrder_EnforceDomainInvariants() {
        assertThrows(DomainException.class, () -> Money.of("-10.00", "EUR"));
        assertThrows(DomainException.class, () -> Money.of("10.00", "EUR").add(Money.of("5.00", "USD")));
        assertThrows(DomainException.class, () -> new Order("cust-1", List.of()));
    }

    @Test
    void placeOrderUseCase_AppliesOcpDiscountAndOrchestratesPorts() {
        InMemoryOrderRepository repo = new InMemoryOrderRepository();
        FakePaymentGateway payments = new FakePaymentGateway(false);
        SpyNotificationAdapter notifier = new SpyNotificationAdapter();
        DiscountPolicy discount = new PercentageDiscountPolicy(new BigDecimal("10")); // 10% отстъпка

        PlaceOrderUseCase useCase = new PlaceOrderUseCase(repo, payments, notifier, discount);
        PlaceOrderCommand command = new PlaceOrderCommand(
                "cust-42",
                List.of(
                        new PlaceOrderItemDto("LAPTOP-PRO", 1, "1000.00", "EUR"),
                        new PlaceOrderItemDto("MOUSE-WL", 2, "50.00", "EUR")
                )
        );

        PlaceOrderResult result = useCase.execute(command);

        // Общо: 1100.00 EUR - 10% (110.00 EUR) = 990.00 EUR
        assertEquals(Money.of("990.00", "EUR"), result.totalPaid());
        assertTrue(result.transactionId().startsWith("tx_"));

        Optional<Order> savedOrder = repo.findById(result.orderId());
        assertTrue(savedOrder.isPresent());
        assertEquals(OrderStatus.PAID, savedOrder.get().status());
        assertEquals(1, payments.chargedCalls.size());
        assertEquals(1, notifier.sentMessages.size());
    }

    @Test
    void placeOrderUseCase_DoesNotPersistOrNotify_WhenPaymentFails() {
        InMemoryOrderRepository repo = new InMemoryOrderRepository();
        FakePaymentGateway payments = new FakePaymentGateway(true);
        SpyNotificationAdapter notifier = new SpyNotificationAdapter();

        PlaceOrderUseCase useCase = new PlaceOrderUseCase(repo, payments, notifier, null);
        PlaceOrderCommand command = new PlaceOrderCommand(
                "cust-99",
                List.of(new PlaceOrderItemDto("BOOK-ARCH", 1, "45.00", "EUR"))
        );

        assertThrows(IllegalStateException.class, () -> useCase.execute(command));
        assertTrue(notifier.sentMessages.isEmpty());
    }
}
```

---

[⬅️ Предишна](01-03-SOLID-And-Clean-Architecture-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](02-00-Creational-Design-Patterns.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
