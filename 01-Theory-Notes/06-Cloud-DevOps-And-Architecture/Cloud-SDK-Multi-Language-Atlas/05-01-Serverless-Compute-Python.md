[⬅️ Предишна](05-00-Serverless-Compute-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-Serverless-Compute-CSharp.md)

---

# 🐍 Тема 05: Serverless Compute — Python SDK

Практическа имплементация на **AWS Lambda Handler + SDK извикване (Boto3)** и **Azure Functions (Python v2 Programming Model)**.

---

## 1. Инсталация на зависимости (`requirements.txt`)

```text
boto3>=1.34.0
azure-functions>=1.19.0
```

---

## 2. Amazon Web Services — AWS Lambda

### А) Писане на AWS Lambda Handler (`lambda_function.py`)
```python
import json
import logging
import os
import boto3

logger = logging.getLogger()
logger.setLevel(logging.INFO)

# Инициализация ИЗВЪН handler-а за преизползване при Warm Start
s3_client = boto3.client("s3")
TARGET_BUCKET = os.environ.get("TARGET_BUCKET", "default-bucket")


def lambda_handler(event: dict, context) -> dict:
    """Входна точка на AWS Lambda функцията."""
    logger.info("Получено събитие: %s", json.dumps(event))

    try:
        body = json.loads(event.get("body", "{}")) if "body" in event else event
        order_id = body.get("orderId", "UNKNOWN")

        return {
            "statusCode": 200,
            "headers": {"Content-Type": "application/json"},
            "body": json.dumps({"status": "PROCESSED", "orderId": order_id})
        }
    except Exception as exc:
        logger.exception("Грешка при обработка на заявката")
        return {
            "statusCode": 500,
            "body": json.dumps({"error": str(exc)})
        }
```

### Б) Програмно извикване на Lambda чрез Boto3
```python
import json
import boto3


class LambdaInvokerService:
    def __init__(self, region_name: str = "eu-central-1"):
        self.client = boto3.client("lambda", region_name=region_name)

    def invoke_sync(self, function_name: str, payload: dict) -> dict:
        """Синхронно извикване (RequestResponse)."""
        response = self.client.invoke(
            FunctionName=function_name,
            InvocationType="RequestResponse",
            Payload=json.dumps(payload).encode("utf-8")
        )
        raw_payload = response["Payload"].read().decode("utf-8")
        return json.loads(raw_payload)
```

---

## 3. Microsoft Azure — Azure Functions (Python v2 Model)

Моделът v2 използва декоратори (`@app.route`) подобно на FastAPI и Flask.

```python
import json
import logging
import azure.functions as func

app = func.FunctionApp(http_auth_level=func.AuthLevel.FUNCTION)


@app.route(route="orders", methods=["POST"])
def process_order(req: func.HttpRequest) -> func.HttpResponse:
    """HTTP Trigger в Azure Functions."""
    logging.info("Azure Function обработва HTTP заявка.")

    try:
        req_body = req.get_json()
        order_id = req_body.get("orderId")

        if not order_id:
            return func.HttpResponse(
                json.dumps({"error": "Липсва полето 'orderId'"}),
                status_code=400,
                mimetype="application/json"
            )

        result = {"status": "PROCESSED", "orderId": order_id}
        return func.HttpResponse(
            json.dumps(result),
            status_code=200,
            mimetype="application/json"
        )
    except ValueError:
        return func.HttpResponse("Невалиден JSON формат.", status_code=400)
```

---

[⬅️ Предишна](05-00-Serverless-Compute-Theory.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-02-Serverless-Compute-CSharp.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
