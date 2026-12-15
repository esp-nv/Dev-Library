[⬅️ Предишна](03-03-Clean-And-Hexagonal-Architecture-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 03-04. Clean & Hexagonal Architecture — Java (17+)

**Резюме:** Пълна практическа имплементация на **Clean & Hexagonal Architecture** в **Java 17+**. Разглежда организирането на пакети и многомодулни проекти (Maven/Gradle), използването на **Java `record`** за неизменяеми Value Objects и Commands, чист **Domain слой** без Spring/JPA анотации, **Inbound & Outbound Ports**, **Spring Boot REST & Persistence Adapters** и бързи **JUnit 5** тестове.

---

## 1. Структура на проекта (Hexagonal Package / Module Layout)

В Java спазването на **The Dependency Rule** може да се проверява автоматично чрез **ArchUnit** тестове или чрез отделни Maven/Gradle модули:

```text
orders-service/
└── src/main/java/com/devlibrary/orders/
    ├── domain/                      # 1. ЯДРО: 0 външни импорти (без Spring, без JPA!)
    │   ├── DomainException.java
    │   ├── Money.java               # Java record (Value Object)
    │   └── Order.java               # Domain Entity с бизнес инварианти
    ├── application/                 # 2. USE CASES & PORTS: Зависи само от domain
    │   ├── port/
    │   │   ├── in/
    │   │   │   └── PlaceOrderUseCase.java
    │   │   └── out/
    │   │       ├── OrderRepository.java
    │   │       └── PaymentGateway.java
    │   └── service/
    │       └── PlaceOrderService.java
    ├── adapter/                     # 3. АДАПТЕРИ: Зависи от application и domain
    │   ├── in/web/
    │   │   └── OrderController.java # Driving Adapter (Spring REST)
    │   └── out/
    │       ├── PostgresOrderAdapter.java # Driven Adapter (DB)
    │       └── StripePaymentAdapter.java # Driven Adapter (Payment API)
    └── config/
        └── BeanConfiguration.java   # 4. COMPOSITION ROOT: Свързва чистите класове в Spring
```

---

## 2. Domain Layer (`domain/`)

Домейн моделите са напълно чисти Java класове без `@Entity` или `@JsonProperty` анотации, което ги защитава от инфраструктурни промени:

```java
// domain/DomainException.java
package com.devlibrary.orders.domain;

public class DomainException extends RuntimeException {
    public DomainException(String message) {
        super(message);
    }
}


// domain/Money.java
package com.devlibrary.orders.domain;

import java.math.BigDecimal;
import java.util.Objects;

public record Money(BigDecimal amount, String currency) {
    public Money {
        Objects.requireNonNull(amount, "Сумата е задължителна.");
        Objects.requireNonNull(currency, "Валутата е задължителна.");
        if (amount.compareTo(BigDecimal.ZERO) <= 0) {
            throw new DomainException("Сумата трябва да бъде по-голяма от нула.");
        }
        currency = currency.toUpperCase();
    }
}


// domain/Order.java
package com.devlibrary.orders.domain;

import java.util.UUID;

public final class Order {
    public enum Status { PENDING, PAID }

    private final String id;
    private final String customerEmail;
    private final Money total;
    private Status status;

    public Order(String customerEmail, Money total) {
        if (customerEmail == null || !customerEmail.contains("@")) {
            throw new DomainException("Невалиден имейл адрес.");
        }
        this.id = "ORD-" + UUID.randomUUID().toString().substring(0, 8).toUpperCase();
        this.customerEmail = customerEmail;
        this.total = total;
        this.status = Status.PENDING;
    }

    public void markAsPaid() {
        if (this.status == Status.PAID) {
            throw new DomainException("Поръчка " + id + " вече е платена.");
        }
        this.status = Status.PAID;
    }

    public String getId() { return id; }
    public String getCustomerEmail() { return customerEmail; }
    public Money getTotal() { return total; }
    public Status getStatus() { return status; }
}
```

---

## 3. Application Layer: Ports & Use Case (`application/`)

### 3.1. Inbound & Outbound Ports
```java
// application/port/out/OrderRepository.java
package com.devlibrary.orders.application.port.out;

import com.devlibrary.orders.domain.Order;
import java.util.Optional;

public interface OrderRepository {
    void save(Order order);
    Optional<Order> findById(String orderId);
}


// application/port/out/PaymentGateway.java
package com.devlibrary.orders.application.port.out;

import com.devlibrary.orders.domain.Money;

public interface PaymentGateway {
    boolean charge(String orderId, Money amount);
}


// application/port/in/PlaceOrderUseCase.java
package com.devlibrary.orders.application.port.in;

import java.math.BigDecimal;

public interface PlaceOrderUseCase {
    record Command(String customerEmail, BigDecimal amount, String currency) {}
    record Result(String orderId, String status) {}

    Result execute(Command command);
}
```

### 3.2. Use Case Implementation (`application/service/PlaceOrderService.java`)
Забележете, че класът **няма** `@Service` или `@Autowired` анотации — той остава 100% независим от Spring:

```java
package com.devlibrary.orders.application.service;

import com.devlibrary.orders.application.port.in.PlaceOrderUseCase;
import com.devlibrary.orders.application.port.out.OrderRepository;
import com.devlibrary.orders.application.port.out.PaymentGateway;
import com.devlibrary.orders.domain.DomainException;
import com.devlibrary.orders.domain.Money;
import com.devlibrary.orders.domain.Order;

public final class PlaceOrderService implements PlaceOrderUseCase {
    private final OrderRepository orderRepository;
    private final PaymentGateway paymentGateway;

    public PlaceOrderService(OrderRepository orderRepository, PaymentGateway paymentGateway) {
        this.orderRepository = orderRepository;
        this.paymentGateway = paymentGateway;
    }

    @Override
    public Result execute(Command command) {
        String currency = (command.currency() == null) ? "EUR" : command.currency();
        Order order = new Order(command.customerEmail(), new Money(command.amount(), currency));

        boolean charged = paymentGateway.charge(order.getId(), order.getTotal());
        if (!charged) {
            throw new DomainException("Плащането беше отказано от доставчика.");
        }

        order.markAsPaid();
        orderRepository.save(order);

        return new Result(order.getId(), order.getStatus().name());
    }
}
```

---

## 4. Adapters & Composition Root (`adapter/` & `config/`)

```java
// adapter/out/PostgresOrderAdapter.java
package com.devlibrary.orders.adapter.out;

import com.devlibrary.orders.application.port.out.OrderRepository;
import com.devlibrary.orders.domain.Order;
import org.springframework.stereotype.Repository;
import java.util.Optional;

@Repository
public class PostgresOrderAdapter implements OrderRepository {
    @Override
    public void save(Order order) {
        System.out.printf("[Postgres] Запис на поръчка %s (%s)%n", order.getId(), order.getStatus());
    }

    @Override
    public Optional<Order> findById(String orderId) {
        return Optional.empty();
    }
}


// adapter/out/StripePaymentAdapter.java
package com.devlibrary.orders.adapter.out;

import com.devlibrary.orders.application.port.out.PaymentGateway;
import com.devlibrary.orders.domain.Money;
import org.springframework.stereotype.Component;

@Component
public class StripePaymentAdapter implements PaymentGateway {
    @Override
    public boolean charge(String orderId, Money amount) {
        System.out.printf("[Stripe] Таксуване на %s %s за %s%n", amount.amount(), amount.currency(), orderId);
        return true;
    }
}


// adapter/in/web/OrderController.java (Driving Adapter)
package com.devlibrary.orders.adapter.in.web;

import com.devlibrary.orders.application.port.in.PlaceOrderUseCase;
import com.devlibrary.orders.domain.DomainException;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;
import java.math.BigDecimal;
import java.util.Map;

@RestController
@RequestMapping("/orders")
public class OrderController {
    private final PlaceOrderUseCase placeOrderUseCase;

    public OrderController(PlaceOrderUseCase placeOrderUseCase) {
        this.placeOrderUseCase = placeOrderUseCase;
    }

    public record HttpOrderRequest(String customerEmail, BigDecimal amount, String currency) {}

    @PostMapping
    public ResponseEntity<?> createOrder(@RequestBody HttpOrderRequest req) {
        try {
            var cmd = new PlaceOrderUseCase.Command(req.customerEmail(), req.amount(), req.currency());
            var result = placeOrderUseCase.execute(cmd);
            return ResponseEntity.status(HttpStatus.CREATED).body(result);
        } catch (DomainException ex) {
            return ResponseEntity.badRequest().body(Map.of("error", ex.getMessage()));
        }
    }
}


// config/BeanConfiguration.java (Composition Root)
package com.devlibrary.orders.config;

import com.devlibrary.orders.application.port.in.PlaceOrderUseCase;
import com.devlibrary.orders.application.port.out.OrderRepository;
import com.devlibrary.orders.application.port.out.PaymentGateway;
import com.devlibrary.orders.application.service.PlaceOrderService;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;

@Configuration
public class BeanConfiguration {
    @Bean
    public PlaceOrderUseCase placeOrderUseCase(OrderRepository repo, PaymentGateway gateway) {
        return new PlaceOrderService(repo, gateway);
    }
}
```

---

## 5. Изолиран Unit Тест с JUnit 5 (Без `@SpringBootTest`)

```java
package com.devlibrary.orders.application.service;

import com.devlibrary.orders.application.port.in.PlaceOrderUseCase.Command;
import com.devlibrary.orders.application.port.out.OrderRepository;
import com.devlibrary.orders.domain.DomainException;
import com.devlibrary.orders.domain.Order;
import org.junit.jupiter.api.Test;
import java.math.BigDecimal;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;
import static org.junit.jupiter.api.Assertions.*;

class PlaceOrderServiceTest {

    static class InMemoryOrderRepo implements OrderRepository {
        final Map<String, Order> store = new HashMap<>();

        @Override
        public void save(Order order) {
            store.put(order.getId(), order);
        }

        @Override
        public Optional<Order> findById(String orderId) {
            return Optional.ofNullable(store.get(orderId));
        }
    }

    @Test
    void execute_successfulPayment_savesPaidOrder() {
        var repo = new InMemoryOrderRepo();
        var service = new PlaceOrderService(repo, (id, amount) -> true);

        var result = service.execute(new Command("dev@test.bg", new BigDecimal("99.90"), "EUR"));

        assertEquals("PAID", result.status());
        assertTrue(repo.findById(result.orderId()).isPresent());
    }

    @Test
    void execute_declinedPayment_throwsDomainException() {
        var repo = new InMemoryOrderRepo();
        var service = new PlaceOrderService(repo, (id, amount) -> false);

        var cmd = new Command("dev@test.bg", new BigDecimal("99.90"), "EUR");
        assertThrows(DomainException.class, () -> service.execute(cmd));
    }
}
```

---

[⬅️ Предишна](03-03-Clean-And-Hexagonal-Architecture-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
