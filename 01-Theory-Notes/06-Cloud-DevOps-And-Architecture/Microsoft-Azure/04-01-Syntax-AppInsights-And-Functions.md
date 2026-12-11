[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 04-00. Мониторинг, Опашки и Безсървърни Функции](04-00-Azure-Monitoring-And-Messaging.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

---

# ☁️ 04-01. Настройка на Application Insights & Azure Function в .NET — Syntax

> **Резюме:** Как с 2 реда код да включите пълно проследяване на заявките, логовете и SQL командите чрез **Application Insights** в ASP.NET Core, и как изглежда една модерна **Azure Function (.NET Isolated Worker)**, която се стартира по график или при ново съобщение в опашка.

---

## 1. Включване на Application Insights в ASP.NET Core (`Program.cs`)

Инсталирайте официалния пакет:

```bash
dotnet add package Microsoft.ApplicationInsights.AspNetCore
```

Добавете регистрацията в **`Program.cs`** (той автоматично чете `APPLICATIONINSIGHTS_CONNECTION_STRING` от настройките на Azure App Service):

```csharp
var builder = WebApplication.CreateBuilder(args);

// Включва автоматично проследяване на HTTP заявки, EF Core SQL заявки, Exceptions и ILogger!
builder.Services.AddApplicationInsightsTelemetry();

builder.Services.AddControllers();
var app = builder.Build();
app.MapControllers();
app.Run();
```

---

## 2. Пример за Azure Function на C# (.NET Isolated Model)

В модерния .NET използваме модела **Isolated Worker Process** (функцията работи в собствен изолиран процес и поддържа пълен Dependency Injection):

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace ShopApp.Functions;

public class CleanupExpiredOrdersFunction
{
    private readonly ILogger<CleanupExpiredOrdersFunction> _logger;

    public CleanupExpiredOrdersFunction(ILogger<CleanupExpiredOrdersFunction> logger)
    {
        _logger = logger;
    }

    // Стартира се автоматично на всеки 30 минути (NCRONTAB израз: секунди минути часове дни месеци дни-от-седмицата)
    [Function("CleanupExpiredOrders")]
    public async Task RunAsync([TimerTrigger("0 */30 * * * *")] TimerInfo timerInfo)
    {
        _logger.LogInformation("Starting cleanup of unpaid orders at: {Time}", DateTime.UtcNow);

        // Тук извиквате вашия бизнес сървис за изчистване на изтекли колички...
        await Task.Delay(100);

        _logger.LogInformation("Cleanup completed successfully.");
    }
}
```

### Пример за Azure Function, задействана от Service Bus опашка:
```csharp
    [Function("SendOrderConfirmationEmail")]
    public async Task ProcessOrderMessageAsync(
        [ServiceBusTrigger("orders-queue", Connection = "ServiceBusConnection")] string messageBody)
    {
        _logger.LogInformation("Received order message from queue: {Body}", messageBody);
        // Изпращане на имейл до клиента...
        await Task.CompletedTask;
    }
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 04-00. Мониторинг, Опашки и Безсървърни Функции](04-00-Azure-Monitoring-And-Messaging.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
