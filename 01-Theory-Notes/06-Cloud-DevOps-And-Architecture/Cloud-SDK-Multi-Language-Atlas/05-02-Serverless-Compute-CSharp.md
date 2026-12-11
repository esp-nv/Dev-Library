[⬅️ Предишна](05-01-Serverless-Compute-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-03-Serverless-Compute-JavaScript.md)

---

# 🟣 Тема 05: Serverless Compute — C# (.NET) SDK

Продукционна имплементация за .NET 8+ чрез **Amazon.Lambda.Core / AWSSDK.Lambda** и **Azure Functions Isolated Worker Model**.

---

## 1. Инсталация на зависимости (`.csproj`)

```xml
<ItemGroup>
  <!-- AWS Lambda Handler & SDK -->
  <PackageReference Include="Amazon.Lambda.Core" Version="2.2.0" />
  <PackageReference Include="Amazon.Lambda.Serialization.SystemTextJson" Version="2.4.1" />
  <PackageReference Include="AWSSDK.Lambda" Version="3.7.302" />

  <!-- Azure Functions Isolated Worker -->
  <PackageReference Include="Microsoft.Azure.Functions.Worker" Version="1.21.0" />
  <PackageReference Include="Microsoft.Azure.Functions.Worker.Extensions.Http" Version="3.1.0" />
</ItemGroup>
```

---

## 2. Amazon Web Services — AWS Lambda

### А) AWS Lambda Handler
```csharp
using Amazon.Lambda.Core;
using Amazon.Lambda.Serialization.SystemTextJson;

[assembly: LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]

namespace ServerlessDemo;

public record OrderRequest(string OrderId, decimal Amount);
public record OrderResponse(string Status, string OrderId);

public class OrderFunction
{
    public OrderResponse FunctionHandler(OrderRequest input, ILambdaContext context)
    {
        context.Logger.LogInformation(\$"Обработка на поръчка: {input.OrderId}");
        return new OrderResponse("PROCESSED", input.OrderId);
    }
}
```

### Б) Програмно извикване чрез `AWSSDK.Lambda`
```csharp
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.Lambda;
using Amazon.Lambda.Model;

public sealed class LambdaInvokerService
{
    private readonly IAmazonLambda _lambdaClient;

    public LambdaInvokerService(RegionEndpoint region)
    {
        _lambdaClient = new AmazonLambdaClient(region);
    }

    public async Task<string> InvokeSyncAsync<T>(string functionName, T payload, CancellationToken ct = default)
    {
        var request = new InvokeRequest
        {
            FunctionName = functionName,
            InvocationType = InvocationType.RequestResponse,
            Payload = JsonSerializer.Serialize(payload)
        };

        InvokeResponse response = await _lambdaClient.InvokeAsync(request, ct);
        using var reader = new StreamReader(response.Payload, Encoding.UTF8);
        return await reader.ReadToEndAsync(ct);
    }
}
```

---

## 3. Microsoft Azure — Azure Functions (Isolated Worker)

```csharp
using System.Net;
using System.Threading.Tasks;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace ServerlessDemo;

public class OrderAzureFunction
{
    private readonly ILogger<OrderAzureFunction> _logger;

    public OrderAzureFunction(ILogger<OrderAzureFunction> logger)
    {
        _logger = logger;
    }

    [Function("ProcessOrder")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "orders")] HttpRequestData req)
    {
        _logger.LogInformation("Azure Function (Isolated) получи HTTP заявка.");

        var order = await req.ReadFromJsonAsync<OrderRequest>();
        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(new OrderResponse("PROCESSED", order?.OrderId ?? "UNKNOWN"));

        return response;
    }
}
```

---

[⬅️ Предишна](05-01-Serverless-Compute-Python.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-03-Serverless-Compute-JavaScript.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
