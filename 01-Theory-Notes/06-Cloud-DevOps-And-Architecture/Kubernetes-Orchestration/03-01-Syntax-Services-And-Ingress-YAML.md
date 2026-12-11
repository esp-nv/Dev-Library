[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 03-00. Мрежа в Kubernetes: Services & Ingress](03-00-Kubernetes-Services-And-Ingress.md) | [➡️ Следваща: 04-00. ConfigMaps, Secrets & Storage](04-00-ConfigMaps-Secrets-And-Storage.md)

---

# ☸️ 03-01. `service.yaml` и `ingress.yaml` — Syntax

> **Резюме:** Подробно коментирани YAML манифести за вътрешен **`Service` (`ClusterIP`)**, който свързва 3-те Pod-а на нашето ASP.NET Core API, и **`Ingress`**, който маршрутизира външния уеб трафик към правилните услуги, плюс командата `kubectl port-forward` за локално тестване.

---

## 1. Файл `service.yaml` (Вътрешен Достъп & Load Balancing)

```yaml
# Файл: service.yaml
apiVersion: v1                  # Service е от основната (core) група v1
kind: Service
metadata:
  name: shop-api-service        # DNS името в клъстера! Другите услуги го викат на http://shop-api-service
  namespace: shop-dev
spec:
  type: ClusterIP               # Вътрешен адрес (не се вижда директно от интернет — сигурно!)

  selector:
    app: shop-api               # ВАЖНО: Свързва се с всички Pod-ове от deployment.yaml с етикет 'app: shop-api'

  ports:
    - name: http
      protocol: TCP
      port: 80                  # Портът, на който отговаря самият Service (http://shop-api-service:80)
      targetPort: 8080          # Портът, на който слуша .NET контейнерът вътре в Pod-а!
```

---

## 2. Файл `ingress.yaml` (Външен Достъп по Домейн и Път)

*(Изисква в клъстера да е инсталиран Ingress Controller, напр. `ingress-nginx`)*:

```yaml
# Файл: ingress.yaml
apiVersion: networking.k8s.io/v1
kind: Ingress
metadata:
  name: shop-ingress
  namespace: shop-dev
  annotations:
    # Настройка за NGINX Ingress Controller
    nginx.ingress.kubernetes.io/ssl-redirect: "false"
spec:
  ingressClassName: nginx       # Посочва кой Ingress Controller да обработи правилата

  rules:
    - host: shop.local          # Домейнът, на който отговаря приложението
      http:
        paths:
          # Всички заявки, започващи с /api, отиват към ASP.NET Core бекенда
          - path: /api
            pathType: Prefix
            backend:
              service:
                name: shop-api-service   # Името на нашия Service от горния файл
                port:
                  number: 80             # Портът на Service-а

          # Всички останали заявки (/) отиват към фронтенд услугата
          - path: /
            pathType: Prefix
            backend:
              service:
                name: shop-frontend-service
                port:
                  number: 80
```

---

## 3. Команди за Проверка и Бърз Локален Достъп (`port-forward`)

```bash
# 1. Прилагане на Service и Ingress в клъстера
kubectl apply -f service.yaml
kubectl apply -f ingress.yaml

# 2. Преглед на създадените услуги и техните вътрешни ClusterIP адреси
kubectl get services -n shop-dev

# 3. ВАЖНА ПРОВЕРКА: Вижте дали Service-ът е намерил реалните IP адреси на 3-те Pod-а!
# Ако колоната ENDPOINTS е '<none>', значи етикетът в 'selector' не съвпада с Pod-овете!
kubectl get endpoints shop-api-service -n shop-dev

# 4. СУПЕР ПОЛЕЗЕН ТРИК ЗА РАЗРАБОТЧИЦИ (Port Forwarding):
# Отваря временен тунел от вашия лаптоп (localhost:5000) директно към Service-а в клъстера (порт 80),
# без да ви трябва Ingress или LoadBalancer!
kubectl port-forward service/shop-api-service 5000:80 -n shop-dev

# Сега отворете http://localhost:5000/health в браузъра си!
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 03-00. Мрежа в Kubernetes: Services & Ingress](03-00-Kubernetes-Services-And-Ingress.md) | [➡️ Следваща: 04-00. ConfigMaps, Secrets & Storage](04-00-ConfigMaps-Secrets-And-Storage.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
