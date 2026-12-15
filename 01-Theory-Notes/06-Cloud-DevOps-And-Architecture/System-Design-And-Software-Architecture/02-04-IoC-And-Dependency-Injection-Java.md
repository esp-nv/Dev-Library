[⬅️ Предишна](02-03-IoC-And-Dependency-Injection-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 02-04. IoC & Dependency Injection — Java (17+)

**Резюме:** Практически наръчник за **Inversion of Control** и **Dependency Injection** в **Java 17+**. Разглежда класическия **Pure DI** с неизменяеми (`final`) полета, конфигурирането на **Spring Framework / Spring Boot** без замърсяване на домейн слоя с анотации, Bean Scopes, `@Qualifier` при множество имплементации и Unit тестване с **JUnit 5**.

---

## 1. Чиста Java: `interface` и `final` Constructor Injection

В Java златният стандарт е бизнес класовете да бъдат **напълно независими от конкретен DI Framework** (без `@Autowired` върху полета), като зависимостите се подават през конструктора и се пазят в `private final` полета:

```java
package com.devlibrary.architecture.di;

// 1. Абстракции (Интерфейси)
public interface OrderRepository {
    void save(String orderId, double amount);
}

public interface Notifier {
    void notify(String recipient, String message);
}

// 2. Инфраструктурни имплементации
public final class PostgresOrderRepository implements OrderRepository {
    private final String jdbcUrl;

    public PostgresOrderRepository(String jdbcUrl) {
        this.jdbcUrl = jdbcUrl;
    }

    @Override
    public void save(String orderId, double amount) {
        System.out.printf("[DB:%s] Записана поръчка %s: %.2f лв.%n", jdbcUrl, orderId, amount);
    }
}

public final class EmailNotifier implements Notifier {
    @Override
    public void notify(String recipient, String message) {
        System.out.printf("[Email -> %s] %s%n", recipient, message);
    }
}

// 3. Бизнес сървис (100% чиста Java, без framework анотации)
public final class CheckoutService {
    private final OrderRepository repo;
    private final Notifier notifier;

    public CheckoutService(OrderRepository repo, Notifier notifier) {
        this.repo = java.util.Objects.requireNonNull(repo, "repo не може да е null");
        this.notifier = java.util.Objects.requireNonNull(notifier, "notifier не може да е null");
    }

    public void processCheckout(String orderId, double amount, String email) {
        if (amount <= 0) {
            throw new IllegalArgumentException("Сумата трябва да е положителна.");
        }
        repo.save(orderId, amount);
        notifier.notify(email, "Поръчка " + orderId + " е потвърдена.");
    }
}
```

---

## 2. Pure DI в `Main` (Composition Root)

```java
package com.devlibrary.architecture.di;

public class Main {
    public static void main(String[] args) {
        // Composition Root — сглобяване на обектите на едно място
        OrderRepository repo = new PostgresOrderRepository("jdbc:postgresql://localhost:5432/orders");
        Notifier notifier = new EmailNotifier();
        CheckoutService checkoutService = new CheckoutService(repo, notifier);

        checkoutService.processCheckout("ORD-501", 220.00, "client@example.com");
    }
}
```

---

## 3. Spring Framework / Spring Boot (`@Configuration` + `@Bean`)

В корпоративната Java екосистема **Spring IoC Container** (`ApplicationContext`) е стандартът. Най-добрата практика в Clean / Hexagonal архитектура е домейн класовете да останат без Spring анотации, а свързването да се описва в `@Configuration` клас:

```java
package com.devlibrary.architecture.di.config;

import com.devlibrary.architecture.di.*;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.beans.factory.config.ConfigurableBeanFactory;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.context.annotation.Scope;
import org.springframework.web.context.annotation.RequestScope;

@Configuration
public class ApplicationConfig {

    // 1. Singleton (По подразбиране в Spring всеки @Bean е Singleton)
    @Bean
    public Notifier emailNotifier() {
        return new EmailNotifier();
    }

    // 2. Prototype (Еквивалент на Transient — нова инстанция при всяко поискване)
    @Bean
    @Scope(ConfigurableBeanFactory.SCOPE_PROTOTYPE)
    public OrderRepository orderRepository(@Value("\${app.db.url}") String jdbcUrl) {
        return new PostgresOrderRepository(jdbcUrl);
    }

    // 3. Автоматично внедряване на параметрите по тип от Spring контейнера
    @Bean
    public CheckoutService checkoutService(OrderRepository repo, Notifier notifier) {
        return new CheckoutService(repo, notifier);
    }
}
```

### Сравнение на Spring Bean Scopes:

| Spring Scope | Еквивалент в .NET | Поведение |
| :--- | :--- | :--- |
| `singleton` *(по подразбиране)* | `Singleton` | Една инстанция на Spring `ApplicationContext`. |
| `prototype` | `Transient` | Нова инстанция при всяко внедряване или `getBean()`. |
| `request` (`@RequestScope`) | `Scoped` | Една инстанция за една уеб HTTP заявка. |

---

## 4. Множество имплементации (`@Qualifier` и `@Primary`)

Когато имаме две имплементации на `Notifier` (напр. `EmailNotifier` и `SmsNotifier`), Spring изисква уточняване коя точно да бъде подадена:

```java
import org.springframework.beans.factory.annotation.Qualifier;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.context.annotation.Primary;

@Configuration
public class NotificationConfig {

    @Bean("emailNotifier")
    @Primary // Използва се по подразбиране, ако не е посочен @Qualifier
    public Notifier emailNotifier() {
        return new EmailNotifier();
    }

    @Bean("smsNotifier")
    public Notifier smsNotifier() {
        return (recipient, message) ->
            System.out.printf("[SMS -> %s] %s%n", recipient, message);
    }

    @Bean
    public CheckoutService urgentCheckoutService(
            OrderRepository repo,
            @Qualifier("smsNotifier") Notifier smsNotifier) {
        return new CheckoutService(repo, smsNotifier);
    }
}
```

---

## 5. Unit тестване в Java (JUnit 5 — Без стартиране на Spring)

Тъй като `CheckoutService` използва Constructor Injection и няма `@Autowired` полета, го тестваме за милисекунди с чист **JUnit 5**, без тежкия `@SpringBootTest`:

```java
package com.devlibrary.architecture.di;

import org.junit.jupiter.api.Test;
import java.util.ArrayList;
import java.util.List;
import static org.junit.jupiter.api.Assertions.*;

class CheckoutServiceTest {

    static class FakeOrderRepository implements OrderRepository {
        final List<String> savedOrders = new ArrayList<>();

        @Override
        public void save(String orderId, double amount) {
            savedOrders.add(orderId + ":" + amount);
        }
    }

    static class SpyNotifier implements Notifier {
        final List<String> messages = new ArrayList<>();

        @Override
        public void notify(String recipient, String message) {
            messages.add(recipient + " -> " + message);
        }
    }

    @Test
    void processCheckout_validOrder_savesAndNotifies() {
        var fakeRepo = new FakeOrderRepository();
        var spyNotifier = new SpyNotifier();
        var service = new CheckoutService(fakeRepo, spyNotifier);

        service.processCheckout("ORD-900", 350.00, "test@example.com");

        assertEquals(List.of("ORD-900:350.0"), fakeRepo.savedOrders);
        assertEquals(1, spyNotifier.messages.size());
        assertTrue(spyNotifier.messages.get(0).contains("ORD-900"));
    }

    @Test
    void processCheckout_nonPositiveAmount_throwsException() {
        var service = new CheckoutService(new FakeOrderRepository(), new SpyNotifier());

        assertThrows(IllegalArgumentException.class,
            () -> service.processCheckout("ORD-901", 0.0, "test@example.com"));
    }
}
```

---

## 6. Капани в Java / Spring при работа с DI
* **Field Injection (`@Autowired private OrderRepository repo;`):** Силно нежелателен анти-шаблон в модерната Java. Крие зависимостите, не позволява полетата да са `final` и прави невъзможно инстанцирането на класа в обикновен Unit тест без Reflection. Винаги използвайте **Constructor Injection**.
* **Кръгови зависимости (`BeanCurrentlyInCreationException`):** Когато `BeanA` изисква `BeanB` в конструктора си, а `BeanB` изисква `BeanA`. Това е архитектурен дефект — изнесете споделената логика в трети компонент или използвайте събития (`ApplicationEventPublisher`).

---

[⬅️ Предишна](02-03-IoC-And-Dependency-Injection-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
