[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 04-01. `configmap.yaml`, `secret.yaml` и `pvc.yaml` — Syntax](04-01-Syntax-Config-Secrets-Storage-YAML.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

---

# ✅ 94. Етапи на Разработка и Чеклист за Kubernetes (Step-by-Step)

> **Резюме:** Практически наръчник стъпка по стъпка: в какъв точен ред да подготвите, качите и проверите приложението си в Kubernetes клъстер (локално в Docker Desktop или в облака — Azure AKS / AWS EKS).

---

## 1. Шестте Етапа на Пускане в Kubernetes

### Етап 1: Готов Docker Image в Container Registry
1. Компилирайте и тествайте приложението с Multi-stage `Dockerfile`.
2. Качете образа в публичен или частен регистър (`docker push ghcr.io/user/myshop-api:1.0.0`) — Kubernetes клъстерът тегли образите от регистъра, а не директно от вашата папка!
3. Уверете се, че приложението има лек `/health` ендпойнт.

### Етап 2: Изолация на Средата (`Namespace`)
1. Създайте отделен `Namespace` за приложението (`kubectl create namespace shop-dev`).
2. Задайте го като активен по подразбиране (`kubectl config set-context --current --namespace=shop-dev`).

### Етап 3: Настройки, Пароли и Постоянен Диск
1. Приложете `configmap.yaml` за обикновените настройки (`ASPNETCORE_ENVIRONMENT`).
2. Приложете `secret.yaml` за пароли и Connection Strings (никога не качвайте сурови пароли в публичен Git!).
3. Ако имате база данни или файлово хранилище, създайте `pvc.yaml` и проверете дали статусът му е `Bound` (`kubectl get pvc`).

### Етап 4: Стартиране на Приложението (`Deployment`)
1. Напишете `deployment.yaml` с поне `replicas: 2` (за висока наличност).
2. Задайте задължително `resources` (`requests` и `limits`), `readinessProbe` и `livenessProbe`.
3. Приложете файла (`kubectl apply -f deployment.yaml`) и проверете дали всички Pod-ове стават `Running` и `READY 1/1`.

### Етап 5: Мрежова Свързаност (`Service` & `Ingress`)
1. Създайте `service.yaml` (`type: ClusterIP`), като се уверите, че `selector` съвпада 1:1 с `labels` на Pod-овете.
2. Проверете `kubectl get endpoints <service-name>` — трябва да виждате IP адресите на Pod-овете.
3. Тествайте локално с `kubectl port-forward service/<service-name> 5000:80`, а за външен достъп настройте `ingress.yaml`.

### Етап 6: Наблюдение и Автоматично Мащабиране
1. Настройте **HPA (Horizontal Pod Autoscaler)** за автоматично добавяне на копия при високо CPU/RAM натоварване.
2. Свържете логовете и метриките (Prometheus + Grafana или Azure Monitor).

---

## 2. Финален Чеклист Преди Production Deployment

- [ ] **Фиксиран таг на образа:** Използва ли `deployment.yaml` конкретна версия (напр. `:1.0.0`), а не `:latest`?
- [ ] **High Availability:** Зададени ли са поне `replicas: 2` (или повече) за критичните услуги?
- [ ] **Resource Limits:** Има ли всеки контейнер дефинирани `requests` и `limits` за CPU и RAM?
- [ ] **Health Probes:** Настроени ли са `readinessProbe` и `livenessProbe`?
- [ ] **Без тайни в YAML:** Всички пароли и ключове изнесени ли са в `Secret` (извън публичния Git)?
- [ ] **Съвпадащи етикети:** Съвпада ли `spec.selector` в `Service` и `Deployment` с `metadata.labels` на Pod шаблона?

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 04-01. `configmap.yaml`, `secret.yaml` и `pvc.yaml` — Syntax](04-01-Syntax-Config-Secrets-Storage-YAML.md) | [➡️ Следваща: 95. Блок Схеми и Архитектурни Диаграми](95-Architecture-Diagrams-And-Flowcharts.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
