[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md) | [➡️ Следваща: 97. `kubectl` & Kubernetes YAML Cheat Sheet](97-Category-Cheat-Sheet.md)

---

# 📈 96. Автоматично Мащабиране (HPA) & Helm Чатове

> **Резюме:** Как да накараме Kubernetes автоматично да увеличава и намалява броя на Pod-овете според натоварването чрез **Horizontal Pod Autoscaler (HPA)** и как управляваме десетки YAML файлове като един пакет с **Helm**.

---

## 1. Horizontal Pod Autoscaler (HPA — Автоматично Мащабиране)

Когато трафикът към сайта ви скочи рязко, **HPA** следи средното натоварване на CPU или RAM (изисква `resources.requests` в `Deployment` и инсталиран `metrics-server` в клъстера) и автоматично променя `replicas`:

```yaml
# Файл: hpa.yaml
apiVersion: autoscaling/v2
kind: HorizontalPodAutoscaler
metadata:
  name: shop-api-hpa
  namespace: shop-dev
spec:
  scaleTargetRef:
    apiVersion: apps/v1
    kind: Deployment
    name: shop-api-deployment    # Кой Deployment да мащабира
  minReplicas: 2                 # Минимум 2 копия (дори през нощта, когато няма трафик)
  maxReplicas: 10                # Максимум 10 копия при пиков трафик
  metrics:
    - type: Resource
      resource:
        name: cpu
        target:
          type: Utilization
          averageUtilization: 70 # Ако средното CPU мине 70%, пускай нови Pod-ове!
```

---

## 2. Какво е Helm? (Мениджърът на Пакети за Kubernetes)

Когато имате 15 микросървиса, поддържането на 60 отделни YAML файла (за `dev`, `staging`, `prod`) става трудно. **Helm** е като **NuGet** или **npm** за Kubernetes:
* Опакова всички ваши YAML файлове в един шаблон, наречен **Helm Chart**, с общ файл **`values.yaml`** за настройките.
* Позволява с една команда да инсталирате готов софтуер (напр. Prometheus, Grafana, PostgreSQL или NGINX Ingress) в клъстера:

```bash
# Пример: Инсталиране на готов пакет с Helm
helm install my-shop ./shop-chart -f values-prod.yaml -n shop-prod

# Обновяване на конфигурацията или версията
helm upgrade my-shop ./shop-chart -f values-prod.yaml -n shop-prod
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md) | [➡️ Следваща: 97. `kubectl` & Kubernetes YAML Cheat Sheet](97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
