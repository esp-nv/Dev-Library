[⬅️ Предишна](20-03-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ☕ 20-04. Evolutionary Architecture, Legacy Modernization & Strangler Fig Patterns — Java 21+

**Резюме:** Продукционна имплементация на шаблоните за **еволюционна архитектура (Evolutionary Architecture) и поетапна модернизация на наследени системи (Legacy Modernization)** в **Java 21+**. Покрива **Strangler Fig Router** с детерминистично канари пренасочване (SHA-256 Consistent Bucketing), **Branch by Abstraction**, **Anti-Corruption Layer (ACL)** за изолация на модерния домейн от остарели структури, **Parallel Run / Shadow Experiment Runner** с улавяне на разминавания (*diff*) без риск за клиента, **Architectural Fitness Functions** за контрол на зависимостите между пакети, продукционни Java инструменти (**ArchUnit**, **Spring Cloud Gateway**, **Togglz / FF4J / OpenFeature**, **Debezium**) и изолирани **JUnit 5** тестове.

---

## 1. Anti-Corruption Layer (ACL) & Branch by Abstraction

Изолира чистия домейн модел (`Invoice`) от наследената система (`LegacyBillingSystem`) и предоставя общ интерфейс (`BillingGateway`), позволяващ плавна подмяна на имплементациите по модела **Branch by Abstraction**:

```java
package bg.devlibrary.evolutionary.patterns;

import java.math.BigDecimal;
import java.util.Map;

public final class BillingModernization {

    public enum InvoiceStatus {
        PENDING,
        PAID,
        OVERDUE
    }

    public record Invoice(
        String invoiceId,
        String customerId,
        BigDecimal amount,
        String currency,
        InvoiceStatus status
    ) {}

    public interface BillingGateway {
        Invoice getInvoice(String invoiceId);
    }

    public record LegacyRawInvoice(
        String invNo,
        String custCd,
        String amtStr,
        int ccyId,
        int statFlg
    ) {}

    public static final class LegacyBillingSystem {
        public LegacyRawInvoice fetchRawRecord(String invNum) {
            return new LegacyRawInvoice(
                invNum,
                "C-00981",
                "149.90",
                978, // ISO-4217 числов код за EUR
                2    // 1=Open, 2=Settled, 9=Delinquent
            );
        }
    }

    public static final class LegacyBillingAclAdapter implements BillingGateway {
        private static final Map<Integer, String> CURRENCY_MAP = Map.of(
            978, "EUR",
            840, "USD",
            975, "BGN"
        );

        private static final Map<Integer, InvoiceStatus> STATUS_MAP = Map.of(
            1, InvoiceStatus.PENDING,
            2, InvoiceStatus.PAID,
            9, InvoiceStatus.OVERDUE
        );

        private final LegacyBillingSystem legacy;

        public LegacyBillingAclAdapter(LegacyBillingSystem legacy) {
            this.legacy = legacy;
        }

        @Override
        public Invoice getInvoice(String invoiceId) {
            LegacyRawInvoice raw = legacy.fetchRawRecord(invoiceId);

            String currency = CURRENCY_MAP.get(raw.ccyId());
            if (currency == null) {
                throw new IllegalStateException("Неподдържан Legacy валутен код: " + raw.ccyId());
            }

            InvoiceStatus status = STATUS_MAP.get(raw.statFlg());
            if (status == null) {
                throw new IllegalStateException("Непознат Legacy статус флаг: " + raw.statFlg());
            }

            return new Invoice(
                raw.invNo(),
                raw.custCd(),
                new BigDecimal(raw.amtStr()),
                currency,
                status
            );
        }
    }

    public static final class ModernBillingService implements BillingGateway {
        private final Map<String, Invoice> invoices;

        public ModernBillingService(Map<String, Invoice> invoices) {
            this.invoices = Map.copyOf(invoices);
        }

        @Override
        public Invoice getInvoice(String invoiceId) {
            Invoice found = invoices.get(invoiceId);
            if (found == null) {
                throw new IllegalArgumentException("Фактурата не е намерена: " + invoiceId);
            }
            return found;
        }
    }
}
```

---

## 2. Strangler Fig Router & Parallel Shadow Runner

**StranglerFigRouter** разпределя трафика детерминистично според `routingKey` и `canaryPercentage`, а **ShadowExperimentRunner** изпълнява паралелно контролната (Legacy) и новата имплементация, връщайки сигурния отговор и записвайки всяко разминаване:

```java
package bg.devlibrary.evolutionary.patterns;

import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.ArrayList;
import java.util.List;
import java.util.Objects;
import java.util.function.BiPredicate;
import java.util.function.Function;

public final class StranglerAndShadow {

    public record RouteDecision<TRes>(String target, TRes response) {}

    public static final class StranglerFigRouter<TReq, TRes> {
        private final Function<TReq, TRes> legacyHandler;
        private final Function<TReq, TRes> modernHandler;
        private int canaryPercentage;

        public StranglerFigRouter(
            Function<TReq, TRes> legacyHandler,
            Function<TReq, TRes> modernHandler,
            int canaryPercentage
        ) {
            this.legacyHandler = legacyHandler;
            this.modernHandler = modernHandler;
            setCanaryPercentage(canaryPercentage);
        }

        public int canaryPercentage() {
            return canaryPercentage;
        }

        public void setCanaryPercentage(int canaryPercentage) {
            if (canaryPercentage < 0 || canaryPercentage > 100) {
                throw new IllegalArgumentException("canaryPercentage трябва да е между 0 и 100.");
            }
            this.canaryPercentage = canaryPercentage;
        }

        public RouteDecision<TRes> route(String routingKey, TReq request) {
            if (canaryPercentage == 0) {
                return new RouteDecision<>("legacy", legacyHandler.apply(request));
            }
            if (canaryPercentage == 100) {
                return new RouteDecision<>("modern", modernHandler.apply(request));
            }

            int bucket = computeBucket(routingKey);
            if (bucket < canaryPercentage) {
                return new RouteDecision<>("modern", modernHandler.apply(request));
            }
            return new RouteDecision<>("legacy", legacyHandler.apply(request));
        }

        private static int computeBucket(String routingKey) {
            try {
                MessageDigest digest = MessageDigest.getInstance("SHA-256");
                byte[] hash = digest.digest(routingKey.getBytes(StandardCharsets.UTF_8));
                long unsignedInt = Integer.toUnsignedLong(ByteBuffer.wrap(hash, 0, 4).getInt());
                return (int) (unsignedInt % 100L);
            } catch (NoSuchAlgorithmException e) {
                throw new IllegalStateException("SHA-256 не е наличен в JVM.", e);
            }
        }
    }

    public record ShadowMismatch<TReq, TRes>(
        TReq request,
        TRes controlResult,
        TRes candidateResult,
        String candidateError
    ) {}

    public static final class ShadowExperimentRunner<TReq, TRes> {
        private final Function<TReq, TRes> controlFn;
        private final Function<TReq, TRes> candidateFn;
        private final BiPredicate<TRes, TRes> comparator;
        private final List<ShadowMismatch<TReq, TRes>> mismatches = new ArrayList<>();
        private int totalRuns = 0;

        public ShadowExperimentRunner(Function<TReq, TRes> controlFn, Function<TReq, TRes> candidateFn) {
            this(controlFn, candidateFn, Objects::equals);
        }

        public ShadowExperimentRunner(
            Function<TReq, TRes> controlFn,
            Function<TReq, TRes> candidateFn,
            BiPredicate<TRes, TRes> comparator
        ) {
            this.controlFn = controlFn;
            this.candidateFn = candidateFn;
            this.comparator = comparator;
        }

        public int totalRuns() {
            return totalRuns;
        }

        public List<ShadowMismatch<TReq, TRes>> mismatches() {
            return List.copyOf(mismatches);
        }

        public TRes execute(TReq request) {
            totalRuns++;
            TRes controlValue = controlFn.apply(request);

            try {
                TRes candidateValue = candidateFn.apply(request);
                if (!comparator.test(controlValue, candidateValue)) {
                    mismatches.add(new ShadowMismatch<>(request, controlValue, candidateValue, null));
                }
            } catch (RuntimeException ex) {
                mismatches.add(new ShadowMismatch<>(
                    request,
                    controlValue,
                    null,
                    ex.getClass().getSimpleName() + ": " + ex.getMessage()
                ));
            }

            return controlValue;
        }
    }
}
```

---

## 3. Architectural Fitness Functions

Автоматизирана проверка на архитектурни правила върху Java класове (напр. забрана типове от пакета `domain` да реферират класове от `legacy` или `infrastructure`), изпълнима директно като част от JUnit тестовете:

```java
package bg.devlibrary.evolutionary.patterns;

import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.lang.reflect.RecordComponent;
import java.util.ArrayList;
import java.util.Collection;
import java.util.List;

public final class ArchitectureFitnessChecks {

    public record ArchitectureViolation(String sourceClass, String forbiddenDependency) {}

    public static List<ArchitectureViolation> verifyDomainIsolation(
        Collection<Class<?>> candidateClasses,
        String domainPackagePrefix,
        List<String> forbiddenPackagePrefixes
    ) {
        List<ArchitectureViolation> violations = new ArrayList<>();

        for (Class<?> clazz : candidateClasses) {
            String pkg = clazz.getPackageName();
            if (!pkg.startsWith(domainPackagePrefix)) {
                continue;
            }

            List<Class<?>> dependencies = new ArrayList<>();
            for (Field field : clazz.getDeclaredFields()) {
                dependencies.add(field.getType());
            }
            for (Method method : clazz.getDeclaredMethods()) {
                dependencies.add(method.getReturnType());
                dependencies.addAll(List.of(method.getParameterTypes()));
            }
            if (clazz.isRecord()) {
                for (RecordComponent rc : clazz.getRecordComponents()) {
                    dependencies.add(rc.getType());
                }
            }

            for (Class<?> dep : dependencies) {
                String depPkg = dep.getPackageName();
                boolean isForbidden = forbiddenPackagePrefixes.stream().anyMatch(depPkg::startsWith);
                if (isForbidden) {
                    violations.add(new ArchitectureViolation(clazz.getName(), dep.getName()));
                }
            }
        }

        return violations;
    }
}
```

---

## 4. Продукционни Инструменти в Java Екосистемата

* **ArchUnit (`com.tngtech.archunit`):** Индустриалният стандарт за писане на **Architectural Fitness Functions** в Java — проверява слоеве, циклични зависимости, именуване и анотации като JUnit тестове.
* **Spring Cloud Gateway / Envoy:** API Gateway маршрутизатори с вградена поддръжка за **Strangler Fig** пренасочване (Weighted Routing) и дублиране на заявки (**Request Mirroring / Shadow Traffic**).
* **OpenFeature Java SDK / Togglz:** Стандартизирани Feature Flags за безопасно превключване при **Branch by Abstraction**.
* **Debezium (Embedded / Kafka Connect):** Change Data Capture (CDC) платформа за синхронизация на данни в реално време по време на *Expand & Contract* миграция на бази данни.

---

## 5. Unit Тестове (`JUnit 5`)

```java
package bg.devlibrary.evolutionary.patterns;

import bg.devlibrary.evolutionary.patterns.ArchitectureFitnessChecks.ArchitectureViolation;
import bg.devlibrary.evolutionary.patterns.BillingModernization.BillingGateway;
import bg.devlibrary.evolutionary.patterns.BillingModernization.Invoice;
import bg.devlibrary.evolutionary.patterns.BillingModernization.InvoiceStatus;
import bg.devlibrary.evolutionary.patterns.BillingModernization.LegacyBillingAclAdapter;
import bg.devlibrary.evolutionary.patterns.BillingModernization.LegacyBillingSystem;
import bg.devlibrary.evolutionary.patterns.StranglerAndShadow.RouteDecision;
import bg.devlibrary.evolutionary.patterns.StranglerAndShadow.ShadowExperimentRunner;
import bg.devlibrary.evolutionary.patterns.StranglerAndShadow.StranglerFigRouter;
import org.junit.jupiter.api.Test;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.List;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

class EvolutionaryArchitectureTest {

    @Test
    void aclAdapterTranslatesLegacyRecordToCleanDomainModel() {
        LegacyBillingSystem legacy = new LegacyBillingSystem();
        BillingGateway gateway = new LegacyBillingAclAdapter(legacy);

        Invoice invoice = gateway.getInvoice("INV-2026-01");

        assertEquals(
            new Invoice("INV-2026-01", "C-00981", new BigDecimal("149.90"), "EUR", InvoiceStatus.PAID),
            invoice
        );
    }

    @Test
    void stranglerFigRouterSplitsTrafficDeterministically() {
        StranglerFigRouter<String, String> router = new StranglerFigRouter<>(
            req -> "legacy:" + req,
            req -> "modern:" + req,
            30
        );

        RouteDecision<String> first = router.route("tenant-alpha", "payload");
        RouteDecision<String> second = router.route("tenant-alpha", "payload");
        assertEquals(first, second);

        router.setCanaryPercentage(100);
        RouteDecision<String> cutover = router.route("tenant-any", "payload");
        assertEquals(new RouteDecision<>("modern", "modern:payload"), cutover);
    }

    @Test
    void shadowExperimentRunnerCapturesMismatchesWithoutFailingCaller() {
        ShadowExperimentRunner<BigDecimal, BigDecimal> runner = new ShadowExperimentRunner<>(
            amount -> amount.multiply(new BigDecimal("0.20")).setScale(2, RoundingMode.HALF_UP),
            amount -> {
                if (amount.compareTo(new BigDecimal("1000")) > 0) {
                    throw new IllegalStateException("Грешка при големи суми");
                }
                return amount.multiply(new BigDecimal("0.19")).setScale(2, RoundingMode.HALF_UP);
            }
        );

        assertEquals(new BigDecimal("20.00"), runner.execute(new BigDecimal("100.00")));
        assertEquals(new BigDecimal("400.00"), runner.execute(new BigDecimal("2000.00")));

        assertEquals(2, runner.totalRuns());
        assertEquals(2, runner.mismatches().size());
        assertEquals(new BigDecimal("19.00"), runner.mismatches().get(0).candidateResult());
        assertEquals("IllegalStateException: Грешка при големи суми", runner.mismatches().get(1).candidateError());
    }

    @Test
    void fitnessFunctionVerifiesCleanDomainIsolation() {
        List<ArchitectureViolation> violations = ArchitectureFitnessChecks.verifyDomainIsolation(
            List.of(Invoice.class),
            "bg.devlibrary.evolutionary.patterns",
            List.of("java.sql", "javax.xml")
        );

        assertTrue(violations.isEmpty());
    }
}
```

---

[⬅️ Предишна](20-03-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-JavaScript.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Software Architecture & Design Patterns

public final class ArchitectureFitnessChecks {

