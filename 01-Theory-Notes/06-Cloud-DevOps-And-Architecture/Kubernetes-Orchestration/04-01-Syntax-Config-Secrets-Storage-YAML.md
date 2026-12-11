[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 04-00. ConfigMaps, Secrets & Persistent Volumes](04-00-ConfigMaps-Secrets-And-Storage.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

---

# ☸️ 04-01. `configmap.yaml`, `secret.yaml` и `pvc.yaml` — Syntax

> **Резюме:** Подробно коментирани YAML манифести за създаване на **`ConfigMap`**, **`Secret`** (с удобното поле `stringData`, което автоматично превръща текста в Base64) и **`PersistentVolumeClaim`**, както и как да ги свържете с вашия `Deployment`.

---

## 1. Файл `configmap.yaml` (Обикновени Настройки)

```yaml
# Файл: configmap.yaml
apiVersion: v1
kind: ConfigMap
metadata:
  name: shop-api-config
  namespace: shop-dev
data:
  # В ASP.NET Core двойното долно тире '__' заменя ':' от appsettings.json!
  ASPNETCORE_ENVIRONMENT: "Production"
  Logging__LogLevel__Default: "Information"
  FeatureFlags__EnableSwagger: "true"
```

---

## 2. Файл `secret.yaml` (Пароли и Ключове)

```yaml
# Файл: secret.yaml
apiVersion: v1
kind: Secret
metadata:
  name: shop-api-secrets
  namespace: shop-dev
type: Opaque                    # Стандартен тип за потребителски тайни (ключ-стойност)

# С 'stringData' пишете обикновен четим текст — Kubernetes сам го кодира в Base64!
stringData:
  ConnectionStrings__DefaultConnection: "Host=postgres-service;Port=5432;Database=ShopDb;Username=admin;Password=SuperSecretPassword123!"
  JwtSettings__SecretKey: "MyUltraLongAndSecureJwtSigningKeyForProduction2026!"
```

---

## 3. Как Ги Зареждаме в `deployment.yaml`? (`envFrom`)

Вместо да изброявате 20 променливи една по една, с **`envFrom`** зареждате всички ключове от `ConfigMap` и `Secret` наведнъж:

```yaml
# Откъс от deployment.yaml -> spec.template.spec.containers:
        - name: shop-api-container
          image: ghcr.io/myuser/myshop-api:1.0.0
          ports:
            - containerPort: 8080
          envFrom:
            # Зарежда всички настройки от ConfigMap-а
            - configMapRef:
                name: shop-api-config
            # Зарежда всички пароли и ключове от Secret-а
            - secretRef:
                name: shop-api-secrets
```

---

## 4. Файл `pvc.yaml` (Заявка за Постоянен Диск)

```yaml
# Файл: pvc.yaml
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: postgres-data-pvc
  namespace: shop-dev
spec:
  accessModes:
    - ReadWriteOnce             # Дискът може да се монтира за четене/писане от 1 сървър (стандарт за бази данни)
  resources:
    requests:
      storage: 10Gi             # Размер на искания диск (10 Gigabytes)
```

### Как се прикача PVC-то към Pod-а на базата данни?
```yaml
# Откъс от Pod / Deployment шаблона на PostgreSQL:
    spec:
      containers:
        - name: postgres
          image: postgres:17-alpine
          volumeMounts:
            # Папката вътре в контейнера, която искаме да запазим
            - name: postgres-storage
              mountPath: /var/lib/postgresql/data
      volumes:
        # Свързваме горното име 'postgres-storage' с нашия PVC от стъпка 4
        - name: postgres-storage
          persistentVolumeClaim:
            claimName: postgres-data-pvc
```

---

## 5. Полезни Команди за Проверка

```bash
# Прилагане на ConfigMap, Secret и PVC
kubectl apply -f configmap.yaml
kubectl apply -f secret.yaml
kubectl apply -f pvc.yaml

# Проверка дали PVC-то е успешно свързано с диск (трябва статусът да е 'Bound'!)
kubectl get pvc -n shop-dev

# Преглед на ConfigMap-а
kubectl describe configmap shop-api-config -n shop-dev
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 04-00. ConfigMaps, Secrets & Persistent Volumes](04-00-ConfigMaps-Secrets-And-Storage.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
