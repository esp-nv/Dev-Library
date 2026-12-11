[⬅️ Предишна](05-02-Serverless-Compute-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-Serverless-Compute-Java.md)

---

# 🟨 Тема 05: Serverless Compute — JavaScript (Node.js) SDK

Модулна ES6+ имплементация за **AWS Lambda (Node.js 20+)** и **Azure Functions (Node.js v4 Programming Model)**.

---

## 1. Инсталация на зависимости (`package.json`)

```json
{
  "type": "module",
  "dependencies": {
    "@aws-sdk/client-lambda": "^3.550.0",
    "@azure/functions": "^4.5.0"
  }
}
```

---

## 2. Amazon Web Services — AWS Lambda

### А) AWS Lambda Handler (`index.mjs`)
```javascript
export const handler = async (event, context) => {
    console.log("AWS Request ID:", context.awsRequestId);

    const body = event.body ? JSON.parse(event.body) : event;
    const orderId = body.orderId ?? "UNKNOWN";

    return {
        statusCode: 200,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({
            status: "PROCESSED",
            orderId
        })
    };
};
```

### Б) Програмно извикване чрез `@aws-sdk/client-lambda`
```javascript
import { LambdaClient, InvokeCommand } from "@aws-sdk/client-lambda";

export class LambdaInvokerService {
    constructor(region = "eu-central-1") {
        this.client = new LambdaClient({ region });
    }

    async invokeSync(functionName, payload) {
        const command = new InvokeCommand({
            FunctionName: functionName,
            InvocationType: "RequestResponse",
            Payload: Buffer.from(JSON.stringify(payload))
        });

        const response = await this.client.send(command);
        const decoded = new TextDecoder("utf-8").decode(response.Payload);
        return JSON.parse(decoded);
    }
}
```

---

## 3. Microsoft Azure — Azure Functions (Node.js v4 Model)

```javascript
import { app } from "@azure/functions";

app.http("processOrder", {
    methods: ["POST"],
    authLevel: "function",
    route: "orders",
    handler: async (request, context) => {
        context.log(`Обработка на заявка: ${request.url}`);

        const body = await request.json();
        const orderId = body?.orderId;

        if (!orderId) {
            return {
                status: 400,
                jsonBody: { error: "Липсва полето 'orderId'" }
            };
        }

        return {
            status: 200,
            jsonBody: { status: "PROCESSED", orderId }
        };
    }
});
```

---

[⬅️ Предишна](05-02-Serverless-Compute-CSharp.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-04-Serverless-Compute-Java.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
