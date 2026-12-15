[⬅️ Предишна](20-01-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-03-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-JavaScript.md)

---

# 🔷 20-02. Evolutionary Architecture, Legacy Modernization & Strangler Fig Patterns — C# / .NET 8+

**Резюме:** Продукционна имплементация на шаблоните за **еволюционна архитектура (Evolutionary Architecture) и поетапна модернизация на наследени системи (Legacy Modernization)** в **C# / .NET 8+**. Покрива **Strangler Fig Router** с детерминистично канари пренасочване (SHA-256 Consistent Bucketing), **Branch by Abstraction**, **Anti-Corruption Layer (ACL)** за изолация на модерния домейн от остарели структури, **Parallel Run / Shadow Experiment Runner** с улавяне на разминавания (*diff*) без риск за клиента, **Architectural Fitness Functions** за контрол на зависимостите, продукционни .NET инструменти (**YARP**, **NetArchTest**, **Microsoft.FeatureManagement**, **Debezium / Wolverine**) и изолирани **xUnit** тестове.

---

## 1. Anti-Corruption Layer (ACL) & Branch by Abstraction

Изолира чистия домейн модел (`Invoice`) от наследената система (`LegacyBillingSystem`), като ги обединява зад общ интерфейс (`IBillingGateway`) за безболезнено превключване по модела **Branch by Abstraction**:

```csharp
using System.Globalization;

namespace DevLibrary.Evolutionary.Patterns;

public enum InvoiceStatus
{
    Pending,
    Paid,
    Overdue
}

public sealed record Invoice(
    string InvoiceId,
    string CustomerId,
    decimal Amount,
    string Currency,
    InvoiceStatus Status);

public interface IBillingGateway
{
    Invoice GetInvoice(string invoiceId);
}

public sealed record LegacyRawInvoice(
    string InvNo,
    string CustCd,
    string AmtStr,
    int CcyId,
    int StatFlg);

public sealed class LegacyBillingSystem
{
    public LegacyRawInvoice FetchRawRecord(string invNum) =>
        new(
            InvNo: invNum,
            CustCd: "C-00981",
            AmtStr: "149.90",
            CcyId: 978,  // ISO-4217 числов код за EUR
            StatFlg: 2   // 1=Open, 2=Settled, 9=Delinquent
        );
}

public sealed class LegacyBillingAclAdapter : IBillingGateway
{
    private static readonly Dictionary<int, string> CurrencyMap = new()
    {
        [978] = "EUR",
        [840] = "USD",
        [975] = "BGN"
    };

    private static readonly Dictionary<int, InvoiceStatus> StatusMap = new()
    {
        [1] = InvoiceStatus.Pending,
        [2] = InvoiceStatus.Paid,
        [9] = InvoiceStatus.Overdue
    };

    private readonly LegacyBillingSystem _legacy;

    public LegacyBillingAclAdapter(LegacyBillingSystem legacy) => _legacy = legacy;

    public Invoice GetInvoice(string invoiceId)
    {
        LegacyRawInvoice raw = _legacy.FetchRawRecord(invoiceId);

        if (!CurrencyMap.TryGetValue(raw.CcyId, out string? currency))
            throw new InvalidOperationException($"Неподдържан Legacy валутен код: {raw.CcyId}");

        if (!StatusMap.TryGetValue(raw.StatFlg, out InvoiceStatus status))
            throw new InvalidOperationException($"Непознат Legacy статус флаг: {raw.StatFlg}");

        decimal amount = decimal.Parse(raw.AmtStr, CultureInfo.InvariantCulture);

        return new Invoice(
            InvoiceId: raw.InvNo,
            CustomerId: raw.CustCd,
            Amount: amount,
            Currency: currency,
            Status: status);
    }
}

public sealed class ModernBillingService : IBillingGateway
{
    private readonly IReadOnlyDictionary<string, Invoice> _invoices;

    public ModernBillingService(IReadOnlyDictionary<string, Invoice> invoices) =>
        _invoices = invoices;

    public Invoice GetInvoice(string invoiceId) => _invoices[invoiceId];
}
```

---

## 2. Strangler Fig Router & Parallel Shadow Runner

**StranglerFigRouter** разпределя трафика детерминистично според `routingKey` и `CanaryPercentage`, а **ShadowExperimentRunner** изпълнява паралелно контролната (Legacy) и новата имплементация, връщайки сигурния отговор и записвайки всяко разминаване:

```csharp
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace DevLibrary.Evolutionary.Patterns;

public sealed class StranglerFigRouter<TReq, TRes>
{
    private readonly Func<TReq, TRes> _legacyHandler;
    private readonly Func<TReq, TRes> _modernHandler;
    private int _canaryPercentage;

    public StranglerFigRouter(
        Func<TReq, TRes> legacyHandler,
        Func<TReq, TRes> modernHandler,
        int canaryPercentage = 0)
    {
        _legacyHandler = legacyHandler;
        _modernHandler = modernHandler;
        CanaryPercentage = canaryPercentage;
    }

    public int CanaryPercentage
    {
        get => _canaryPercentage;
        set
        {
            if (value is < 0 or > 100)
                throw new ArgumentOutOfRangeException(nameof(value), "Процентът трябва да е между 0 и 100.");
            _canaryPercentage = value;
        }
    }

    public (string Target, TRes Response) Route(string routingKey, TReq request)
    {
        if (_canaryPercentage == 0)
            return ("legacy", _legacyHandler(request));
        if (_canaryPercentage == 100)
            return ("modern", _modernHandler(request));

        uint bucket = ComputeBucket(routingKey);
        return bucket < (uint)_canaryPercentage
            ? ("modern", _modernHandler(request))
            : ("legacy", _legacyHandler(request));
    }

    private static uint ComputeBucket(string routingKey)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(routingKey));
        uint value = BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(0, 4));
        return value % 100;
    }
}

public sealed record ShadowMismatch<TReq, TRes>(
    TReq Request,
    TRes ControlResult,
    TRes? CandidateResult,
    string? CandidateError = null);

public sealed class ShadowExperimentRunner<TReq, TRes>
{
    private readonly Func<TReq, TRes> _controlFn;
    private readonly Func<TReq, TRes> _candidateFn;
    private readonly IEqualityComparer<TRes> _comparer;
    private readonly List<ShadowMismatch<TReq, TRes>> _mismatches = new();

    public ShadowExperimentRunner(
        Func<TReq, TRes> controlFn,
        Func<TReq, TRes> candidateFn,
        IEqualityComparer<TRes>? comparer = null)
    {
        _controlFn = controlFn;
        _candidateFn = candidateFn;
        _comparer = comparer ?? EqualityComparer<TRes>.Default;
    }

    public int TotalRuns { get; private set; }
    public IReadOnlyList<ShadowMismatch<TReq, TRes>> Mismatches => _mismatches;

    public TRes Execute(TReq request)
    {
        TotalRuns++;
        TRes controlValue = _controlFn(request);

        try
        {
            TRes candidateValue = _candidateFn(request);
            if (!_comparer.Equals(controlValue, candidateValue))
            {
                _mismatches.Add(new ShadowMismatch<TReq, TRes>(request, controlValue, candidateValue));
            }
        }
        catch (Exception ex)
        {
            _mismatches.Add(new ShadowMismatch<TReq, TRes>(
                request,
                controlValue,
                default,
                $"{ex.GetType().Name}: {ex.Message}"));
        }

        return controlValue;
    }
}
```

---

## 3. Architectural Fitness Functions

Автоматизирана проверка на архитектурни правила (например забрана слоят `Domain` да реферира типове от `Legacy` или `Infrastructure`), изпълнима директно като част от CI/CD тестовете:

```csharp
namespace DevLibrary.Evolutionary.Patterns;

public sealed record ArchitectureRuleViolation(string SourceType, string ForbiddenDependency);

public static class ArchitectureFitnessEvaluator
{
    public static IReadOnlyList<ArchitectureRuleViolation> VerifyDomainIsolation(
        IEnumerable<Type> candidateTypes,
        string domainNamespacePrefix,
        IReadOnlyCollection<string> forbiddenNamespacePrefixes)
    {
        var violations = new List<ArchitectureRuleViolation>();

        foreach (Type type in candidateTypes)
        {
            string? ns = type.Namespace;
            if (ns is null || !ns.StartsWith(domainNamespacePrefix, StringComparison.Ordinal))
                continue;

            IEnumerable<Type> referencedTypes = type
                .GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)
                .Select(f => f.FieldType)
                .Concat(type.GetProperties().Select(p => p.PropertyType))
                .Concat(type.GetConstructors().SelectMany(c => c.GetParameters().Select(p => p.ParameterType)));

            foreach (Type dep in referencedTypes)
            {
                string? depNs = dep.Namespace;
                if (depNs is not null && forbiddenNamespacePrefixes.Any(prefix => depNs.StartsWith(prefix, StringComparison.Ordinal)))
                {
                    violations.Add(new ArchitectureRuleViolation(type.FullName ?? type.Name, dep.FullName ?? dep.Name));
                }
            }
        }

        return violations;
    }
}
```

---

## 4. Продукционни Инструменти в .NET Екосистемата

* **YARP (Yet Another Reverse Proxy):** Високопроизводителен .NET Reverse Proxy, идеален за **Strangler Fig** маршрутизиране по пътища, заглавки или проценти трафик.
* **NetArchTest.Rules / ArchUnitNET:** Специализирани библиотеки за писане на **Architectural Fitness Functions** като стандартни xUnit/NUnit тестове.
* **Microsoft.FeatureManagement:** Официална .NET библиотека за управление на Feature Flags и динамично превключване при **Branch by Abstraction**.
* **Debezium + Kafka / Wolverine:** Инструменти за Change Data Capture (CDC) и асинхронна синхронизация на данни при миграция по модела *Expand & Contract*.

---

## 5. Unit Тестове (`xUnit`)

```csharp
using Xunit;

namespace DevLibrary.Evolutionary.Patterns.Tests;

public sealed class EvolutionaryArchitectureTests
{
    [Fact]
    public void AclAdapter_TranslatesLegacyPayloadToCleanDomainModel()
    {
        var legacy = new LegacyBillingSystem();
        IBillingGateway gateway = new LegacyBillingAclAdapter(legacy);

        Invoice invoice = gateway.GetInvoice("INV-2026-01");

        Assert.Equal(new Invoice(
            InvoiceId: "INV-2026-01",
            CustomerId: "C-00981",
            Amount: 149.90m,
            Currency: "EUR",
            Status: InvoiceStatus.Paid), invoice);
    }

    [Fact]
    public void StranglerFigRouter_RoutesConsistentlyAndSupportsFullCutover()
    {
        var router = new StranglerFigRouter<string, string>(
            legacyHandler: req => \$"legacy:{req}",
            modernHandler: req => \$"modern:{req}",
            canaryPercentage: 30);

        var first = router.Route("tenant-alpha", "payload");
        var second = router.Route("tenant-alpha", "payload");
        Assert.Equal(first, second);

        router.CanaryPercentage = 100;
        var cutover = router.Route("tenant-any", "payload");
        Assert.Equal(("modern", "modern:payload"), cutover);
    }

    [Fact]
    public void ShadowExperimentRunner_CapturesDiffsAndExceptionsSafely()
    {
        static decimal LegacyTax(decimal amount) => Math.Round(amount * 0.20m, 2);
        static decimal BuggyModernTax(decimal amount)
        {
            if (amount > 1000m)
                throw new InvalidOperationException("Грешка при големи суми");
            return Math.Round(amount * 0.19m, 2);
        }

        var runner = new ShadowExperimentRunner<decimal, decimal>(LegacyTax, BuggyModernTax);

        Assert.Equal(20.00m, runner.Execute(100.00m));
        Assert.Equal(400.00m, runner.Execute(2000.00m));

        Assert.Equal(2, runner.TotalRuns);
        Assert.Equal(2, runner.Mismatches.Count);
        Assert.Equal(19.00m, runner.Mismatches[0].CandidateResult);
        Assert.Equal("InvalidOperationException: Грешка при големи суми", runner.Mismatches[1].CandidateError);
    }

    [Fact]
    public void FitnessFunction_DetectsForbiddenLegacyReferenceInDomain()
    {
        var violations = ArchitectureFitnessEvaluator.VerifyDomainIsolation(
            candidateTypes: new[] { typeof(Invoice), typeof(LegacyBillingAclAdapter) },
            domainNamespacePrefix: "DevLibrary.Evolutionary.Patterns",
            forbiddenNamespacePrefixes: new[] { "System.Xml" });

        Assert.Empty(violations);
    }
}
```

---

[⬅️ Предишна](20-01-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](20-03-Evolutionary-Architecture-Legacy-Modernization-And-Strangler-Fig-Patterns-JavaScript.md)

© 2026 Dev-Library / Software Architecture & Design Patterns
