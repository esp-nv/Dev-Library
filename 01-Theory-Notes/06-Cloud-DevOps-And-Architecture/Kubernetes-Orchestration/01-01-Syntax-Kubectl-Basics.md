[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 01-00. Архитектура на Kubernetes Клъстера](01-00-Kubernetes-Cluster-Architecture.md) | [➡️ Следваща: 02-00. Pods, ReplicaSets & Deployments](02-00-Pods-And-Deployments.md)

---

# ☸️ 01-01. Първи `kubectl` Команди и Namespaces — Syntax

> **Резюме:** **`kubectl`** (произнася се *„кюб-контрол“* или *„кюб-си-ти-ел“*) е основният инструмент в терминала, чрез който разговаряте с Kubernetes клъстера. За да тренирате безплатно на вашия компютър, е достатъчно да включите **Kubernetes** в настройките на **Docker Desktop** (или да инсталирате `minikube` / `kind`).

---

## 1. Проверка на Връзката с Клъстера

```bash
# 1. Проверка на версията на клиента (kubectl) и сървъра (Kubernetes клъстера)
kubectl version

# 2. Кратка информация за адреса на Control Plane и системните услуги
kubectl cluster-info

# 3. Списък с всички сървъри (Worker Nodes) в клъстера, техния статус (Ready) и версия
kubectl get nodes

# 4. Показва допълнителна информация за сървърите (IP адреси, операционна система, версия на ядрото)
kubectl get nodes -o wide
```

---

## 2. Работа с Namespaces (Виртуални Среди)

```bash
# 1. Показва всички съществуващи namespaces в клъстера
kubectl get namespaces
# Съкратено изписване (работи за почти всички команди!):
kubectl get ns

# 2. Създаване на нов namespace за нашия магазин
kubectl create namespace shop-dev

# 3. Задаване на 'shop-dev' като активен namespace по подразбиране за текущата сесия,
# за да не се налага да пишем '-n shop-dev' след всяка следваща команда!
kubectl config set-context --current --namespace=shop-dev

# 4. Проверка в кой клъстер и кой namespace се намирате в момента
kubectl config view --minify | grep namespace
```

---

## 3. Универсалната Граматика на `kubectl` (Запомнете Тези 4 Глагола!)

Почти 90% от ежедневната работа в Kubernetes следва формулата:
**`kubectl <глагол> <вид_ресурс> <име_на_ресурса> -n <namespace>`**

```bash
# 1. GET — Извежда списък с ресурси (pods, deployments, services, nodes)
kubectl get pods -n shop-dev

# Показва ВСИЧКИ ресурси от всички namespaces наведнъж (-A = --all-namespaces)
kubectl get pods -A

# 2. DESCRIBE — Показва детайлен паспорт на ресурса + събитията (Events) най-отдолу!
# (Това е команда №1, когато нещо не тръгва и търсите причината!)
kubectl describe pod <име-на-pod> -n shop-dev

# 3. APPLY — Прилага YAML файл към клъстера (създава ресурса или обновява промените)
kubectl apply -f deployment.yaml

# 4. DELETE — Изтрива ресурс (директно по име или по YAML файла, от който е създаден)
kubectl delete -f deployment.yaml
```

---

## 4. Как да Управлявате Няколко Клъстера? (`kubeconfig`)

В реалната работа имате достъп до локален клъстер (`docker-desktop`), тестов клъстер и продукционен клъстер в Azure/AWS. Настройките за достъп се пазят във файла **`~/.kube/config`**:

```bash
# 1. Показва списък с всички конфигурирани клъстери (Contexts)
kubectl config get-contexts

# 2. Превключване към локалния Docker Desktop Kubernetes клъстер (за безопасни тестове)
kubectl config use-context docker-desktop
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 01-00. Архитектура на Kubernetes Клъстера](01-00-Kubernetes-Cluster-Architecture.md) | [➡️ Следваща: 02-00. Pods, ReplicaSets & Deployments](02-00-Pods-And-Deployments.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
