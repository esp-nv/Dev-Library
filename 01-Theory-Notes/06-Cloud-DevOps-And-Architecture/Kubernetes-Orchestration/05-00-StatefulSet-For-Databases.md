[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 04-01. `configmap.yaml`, `secret.yaml` и `pvc.yaml` — Syntax](04-01-Syntax-Config-Secrets-Storage-YAML.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

---

# ☸️ 05-00. `StatefulSet` — Реален Пример за Бази Данни в Kubernetes

> **Резюме:** Докато **`Deployment`** е идеален за уеб приложения (Stateless), при които всички копия са еднакви и споделят един диск, базите данни (PostgreSQL, MongoDB, Kafka, Redis Cluster) са **Stateful** — всяко копие има нужда от **собствено, отделно дисково пространство (PVC)**, **постоянно мрежово име** и **строг ред на стартиране**. Точно затова в Kubernetes използваме **`StatefulSet`**.

---

## 1. Защо `Deployment` Не Става за База Данни с Няколко Копия? (Схема)

Ако пуснете `Deployment` с `replicas: 2` и един общ `PVC` за PostgreSQL, двата контейнера ще се опитат да пишат едновременно върху едни и същи файлове на диска и **ще повредят базата данни**:

```text
❌ ГРЕШНО (Deployment с общ PVC — риск от повреда на данните!):
   [Pod 1 (random-x8a)] ──┐
                          ├──► [ Един общ PVC / Диск ]  <-- Конфликт при писане!
   [Pod 2 (random-k9p)] ──┘

✅ ПРАВИЛНО (StatefulSet — всеки Pod има собствено име и собствен диск!):
   [Pod: postgres-0 (Primary)] ──► [ PVC: data-postgres-0 ] (Отделен диск 10 GB)
   [Pod: postgres-1 (Replica)] ──► [ PVC: data-postgres-1 ] (Отделен диск 10 GB)
```

---

## 2. Четирите Суперсили на `StatefulSet`

1. **Постоянни и предвидими имена:** Вместо случайни имена като `api-7f9b4c-x2p`, Pod-овете получават поредни номера: **`postgres-0`**, **`postgres-1`**, **`postgres-2`**.
2. **Автоматично създаване на отделен диск (`volumeClaimTemplates`):** За всеки нов Pod (`postgres-0`, `postgres-1`), Kubernetes автоматично създава отделен `PersistentVolumeClaim`. Ако `postgres-0` се срине и бъде преместен на друг сървър, той **отново се закача към своя собствен диск `data-postgres-0`**!
3. **Строг ред при стартиране и спиране:** `postgres-1` никога няма да стартира, преди `postgres-0` да е напълно `Running` и `Ready`. При изтриване се спират в обратен ред (`postgres-1` $\rightarrow$ `postgres-0`).
4. **Стабилен вътрешен DNS чрез `Headless Service` (`clusterIP: None`):** Всеки Pod получава собствен директен DNS адрес в клъстера:
   * `postgres-0.postgres-headless.shop-dev.svc.cluster.local`
   * `postgres-1.postgres-headless.shop-dev.svc.cluster.local`

---

## 3. Пълен Реален Пример: `postgres-statefulset.yaml`

Запазете този файл като **`postgres-statefulset.yaml`**. Той съдържа две части (разделени с `---`):
1. **Headless Service** (за стабилни мрежови имена на всеки възел от базата).
2. **StatefulSet** (за самия PostgreSQL сървър с постоянен диск).

```yaml
# ==============================================================================
# ЧАСТ 1: HEADLESS SERVICE (Осигурява директни DNS имена за postgres-0, postgres-1...)
# ==============================================================================
apiVersion: v1
kind: Service
metadata:
  name: postgres-headless       # Име на Headless Service-а
  namespace: shop-dev
  labels:
    app: postgres
spec:
  clusterIP: None               # ТОВА ГО ПРАВИ "HEADLESS" (без общо IP — сочи директно към Pod-овете!)
  selector:
    app: postgres               # Свързва се с Pod-овете по-долу с етикет 'app: postgres'
  ports:
    - name: postgres
      port: 5432                # Стандартен порт за PostgreSQL
      targetPort: 5432

---
# ==============================================================================
# ЧАСТ 2: STATEFULSET ЗА POSTGRESQL БАЗА ДАННИ
# ==============================================================================
apiVersion: apps/v1
kind: StatefulSet
metadata:
  name: postgres                # Всички Pod-ове ще се казват postgres-0, postgres-1 и т.н.
  namespace: shop-dev
spec:
  serviceName: "postgres-headless"  # Задължителна връзка с Headless Service-а от Част 1!
  replicas: 1                       # 1 възел за разработка (или 2+ при конфигурирана Primary/Replica репликация)

  selector:
    matchLabels:
      app: postgres                 # Трябва да съвпада с labels на Pod шаблона по-долу

  template:
    metadata:
      labels:
        app: postgres
    spec:
      containers:
        - name: postgres
          image: postgres:17-alpine
          ports:
            - containerPort: 5432
              name: postgres

          # Зареждаме паролата и името на базата от нашия Secret (създаден в лекция 04-01)
          env:
            - name: POSTGRES_USER
              value: "admin"
            - name: POSTGRES_DB
              value: "ShopDb"
            - name: POSTGRES_PASSWORD
              valueFrom:
                secretKeyRef:
                  name: shop-api-secrets     # Името на Secret обекта
                  key: POSTGRES_PASSWORD     # Ключът вътре в Secret-а
            # ВАЖНО ЗА POSTGRES В KUBERNETES:
            # Слагаме данните в подпапка 'pgdata', защото дискът има системна папка 'lost+found',
            # която иначе пречи на PostgreSQL да инициализира базата при първи старт!
            - name: PGDATA
              value: "/var/lib/postgresql/data/pgdata"

          # Ресурсни лимити за базата данни
          resources:
            requests:
              memory: "256Mi"
              cpu: "250m"
            limits:
              memory: "512Mi"
              cpu: "500m"

          # Здравна проверка чрез вградената команда 'pg_isready'
          readinessProbe:
            exec:
              command: ["pg_isready", "-U", "admin", "-d", "ShopDb"]
            initialDelaySeconds: 5
            periodSeconds: 10

          livenessProbe:
            exec:
              command: ["pg_isready", "-U", "admin", "-d", "ShopDb"]
            initialDelaySeconds: 15
            periodSeconds: 20

          # Монтираме постоянния диск вътре в контейнера
          volumeMounts:
            - name: postgres-data            # Съвпада с името в volumeClaimTemplates долу
              mountPath: /var/lib/postgresql/data

  # ============================================================================
  # АВТОМАТИЧЕН ШАБЛОН ЗА ДИСКОВЕ (Създава отделен PVC за всеки Pod!)
  # ============================================================================
  volumeClaimTemplates:
    - metadata:
        name: postgres-data                  # За postgres-0 ще създаде PVC: 'postgres-data-postgres-0'
      spec:
        accessModes: [ "ReadWriteOnce" ]
        resources:
          requests:
            storage: 10Gi                    # Размер на диска за всеки възел (10 GB)
```

---

## 4. Команди за Стартиране, Проверка и Тест за Устойчивост

```bash
# 1. Прилагаме StatefulSet-а в клъстера
kubectl apply -f postgres-statefulset.yaml

# 2. Следим създаването на Pod-а — забележете името му: 'postgres-0' (а не произволен код!)
kubectl get pods -n shop-dev -w

# 3. Проверяваме автоматично създадения PersistentVolumeClaim ('postgres-data-postgres-0')
kubectl get pvc -n shop-dev

# 4. Влизаме вътре в базата данни и създаваме тестова таблица:
kubectl exec -it postgres-0 -n shop-dev -- psql -U admin -d ShopDb -c "CREATE TABLE test_orders (id SERIAL PRIMARY KEY, item TEXT); INSERT INTO test_orders (item) VALUES ('Laptop');"

# 5. ТЕСТ ЗА УСТОЙЧИВОСТ: Изтриваме Pod-а 'postgres-0' насила!
kubectl delete pod postgres-0 -n shop-dev

# 6. Kubernetes веднага вдига нов 'postgres-0' и го закача към СТАРИЯ диск!
# Проверяваме дали записът 'Laptop' е още там:
kubectl exec -it postgres-0 -n shop-dev -- psql -U admin -d ShopDb -c "SELECT * FROM test_orders;"
```

---

## 5. Важен Инженерен Съвет за Продукция (Cloud vs. In-Cluster DB)

* **Кога да ползвате `StatefulSet` за база данни?** За локална разработка, тестови среди (`dev` / `staging`), или когато управлявате собствена инфраструктура (On-Premise) и имате опитен DBA / DevOps екип за бекъпи и репликация.
* **Кога да ползвате Managed Database (Azure Database for PostgreSQL / AWS RDS)?** В реални облачни проекти (Production) най-често приложението (API-то) върви в Kubernetes, а базата данни е външна управлявана услуга в облака — така доставчикът се грижи автоматично за бекъпите, обновяванията и възстановяването при авария.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 04-01. `configmap.yaml`, `secret.yaml` и `pvc.yaml` — Syntax](04-01-Syntax-Config-Secrets-Storage-YAML.md) | [➡️ Следваща: 94. Етапи на Разработка и Чеклист](94-Development-Stages-And-Checklist.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
