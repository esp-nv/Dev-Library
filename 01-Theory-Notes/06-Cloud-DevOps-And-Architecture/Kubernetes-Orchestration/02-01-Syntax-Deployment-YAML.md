[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 02-00. Pods, ReplicaSets & Deployments](02-00-Pods-And-Deployments.md) | [➡️ Следваща: 03-00. Kubernetes Services & Ingress](03-00-Kubernetes-Services-And-Ingress.md)

---

# ☸️ 02-01. Пълен `deployment.yaml` за ASP.NET Core — Syntax

> **Резюме:** Пълен, подробно коментиран YAML манифест за стартиране на **ASP.NET Core Web API** в Kubernetes с 3 копия (`replicas`), лимити на паметта, здравни проверки (`Probes`) и командите за управление на версиите (`rollout`).

---

## 1. Подготовка на Health Checks в ASP.NET Core (`Program.cs`)

Преди да пуснете приложението в Kubernetes, добавете в `Program.cs` стандартния вграден Health Check на .NET:

```csharp
// В Program.cs:
builder.Services.AddHealthChecks();

var app = builder.Build();
app.MapHealthChecks("/health"); // Kubernetes ще вика този адрес на всеки няколко секунди
app.Run();
```

---

## 2. Файл `deployment.yaml` с Обяснение на Всеки Ред

```yaml
# Файл: deployment.yaml
# В YAML отстъпите (2 интервала) са строго задължителни! Никога не използвайте Tab!

apiVersion: apps/v1             # Версия на Kubernetes API за Deployment ресурси
kind: Deployment                # Видът на обекта, който създаваме
metadata:
  name: shop-api-deployment     # Уникалното име на този Deployment в клъстера
  namespace: shop-dev           # В коя виртуална папка (namespace) да се създаде
  labels:
    app: shop-api               # Етикет за лесно филтриране

spec:
  replicas: 3                   # Желан брой работещи копия (Pod-ове) по всяко време

  selector:
    matchLabels:
      app: shop-api             # Deployment-ът ще управлява всички Pod-ове с този етикет

  strategy:
    type: RollingUpdate         # Обновяване без прекъсване (Zero-Downtime)
    rollingUpdate:
      maxSurge: 1               # Може да създаде максимум 1 допълнителен нов Pod над 3-те
      maxUnavailable: 0         # Нито 1 стар Pod не се спира, преди новият да е напълно готов!

  # ============================================================================
  # ШАБЛОН НА POD-А (Как изглежда всяко едно от 3-те копия)
  # ============================================================================
  template:
    metadata:
      labels:
        app: shop-api           # ТРЯБВА да съвпада с matchLabels по-горе!
    spec:
      containers:
        - name: shop-api-container
          image: ghcr.io/myuser/myshop-api:1.0.0   # Вашият Docker Image от регистъра
          imagePullPolicy: IfNotPresent            # Тегли образа само ако го няма локално

          ports:
            - containerPort: 8080                  # Портът, на който слуша .NET вътре

          # Променливи на средата (Environment Variables)
          env:
            - name: ASPNETCORE_ENVIRONMENT
              value: "Production"

          # Ресурсни гаранции и тавани (Задължителни за стабилен клъстер!)
          resources:
            requests:
              memory: "128Mi"   # Гарантирани 128 MB RAM при стартиране
              cpu: "100m"       # Гарантирани 0.1 CPU ядра (100 millicores)
            limits:
              memory: "256Mi"   # Максимум 256 MB RAM (над това контейнерът се рестартира)
              cpu: "500m"       # Максимум 0.5 CPU ядра

          # 1. Readiness Probe: Кога Pod-ът е готов да приема потребителски заявки?
          readinessProbe:
            httpGet:
              path: /health
              port: 8080
            initialDelaySeconds: 5   # Изчакай 5 сек след старта преди първата проверка
            periodSeconds: 10        # Проверявай на всеки 10 секунди

          # 2. Liveness Probe: Забило ли е приложението (нуждае ли се от рестарт)?
          livenessProbe:
            httpGet:
              path: /health
              port: 8080
            initialDelaySeconds: 15  # Дай му 15 сек да зареди напълно при старт
            periodSeconds: 20        # Проверявай на всеки 20 секунди
```

---

## 3. Ежедневни Команди за Работа с Deployments

```bash
# 1. Създаване или обновяване на Deployment-а от YAML файла
kubectl apply -f deployment.yaml

# 2. Проверка на статуса на Deployment-а (трябва да видите READY 3/3)
kubectl get deployments -n shop-dev

# 3. Преглед на 3-те създадени Pod-а и на кой сървър (NODE) върви всеки от тях
kubectl get pods -n shop-dev -o wide

# 4. Тест за самовъзстановяване (Self-Healing): Изтрийте ръчно един от Pod-овете!
kubectl delete pod <име-на-един-от-pod-овете> -n shop-dev
# Веднага пуснете 'kubectl get pods -n shop-dev' — ще видите, че нов Pod вече стартира!

# 5. Ръчно мащабиране до 5 копия за 1 секунда
kubectl scale deployment shop-api-deployment --replicas=5 -n shop-dev

# 6. Обновяване на версията на образа (Zero-Downtime Rolling Update)
kubectl set image deployment/shop-api-deployment shop-api-container=ghcr.io/myuser/myshop-api:2.0.0 -n shop-dev

# 7. Следене на процеса на обновяване на живо
kubectl rollout status deployment/shop-api-deployment -n shop-dev

# 8. АВАРИЕН ОТКАТ (Rollback): Ако v2.0.0 има грешка, връщаме старата версия веднага!
kubectl rollout undo deployment/shop-api-deployment -n shop-dev
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 02-00. Pods, ReplicaSets & Deployments](02-00-Pods-And-Deployments.md) | [➡️ Следваща: 03-00. Kubernetes Services & Ingress](03-00-Kubernetes-Services-And-Ingress.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
