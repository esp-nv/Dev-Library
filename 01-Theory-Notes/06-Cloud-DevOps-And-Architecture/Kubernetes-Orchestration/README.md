[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Kubernetes?](00-Intro-Kubernetes-Basics.md)

---

# ☸️ Kubernetes Оркестрация (`Kubernetes-Orchestration/`)

> **Резюме на модула:** Пълно ръководство за начинаещи по **Kubernetes (K8s)** — индустриалният стандарт за автоматично стартиране, мащабиране и самовъзстановяване на контейнеризирани приложения върху множество сървъри. Обяснява с визуални схеми и подробно коментирани **YAML** манифести как работят `Pod`, `Deployment`, `Service`, `Ingress`, `ConfigMap` и `Secret`.

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Какво е Kubernetes? Защо ни Трябва след Docker?](00-Intro-Kubernetes-Basics.md)** — Житейската аналогия с товарния кораб, как Kubernetes решава сривовете на сървъри и визуална схема на клъстера.

### Лекции (Теория + Подробно Коментиран YAML & `kubectl` Синтаксис)
1. **Архитектура на Kubernetes Клъстера & `kubectl` CLI**
   * [01-00. Теория: Control Plane (Мозъкът) и Worker Nodes (Мускулите)](01-00-Kubernetes-Cluster-Architecture.md)
   * [01-01. Синтаксис: Първи `kubectl` Команди и Namespaces](01-01-Syntax-Kubectl-Basics.md)
2. **Pods, ReplicaSets & Deployments (Стартиране и Обновяване на Приложения)**
   * [02-00. Теория: Защо Не Пускаме Голи Pods & Как Работи Rolling Update](02-00-Pods-And-Deployments.md)
   * [02-01. Синтаксис: Пълен `deployment.yaml` за ASP.NET Core с Probes и Limits](02-01-Syntax-Deployment-YAML.md)
3. **Мрежа в Kubernetes: Services & Ingress (Достъп от Външния Свят)**
   * [03-00. Теория: ClusterIP, NodePort, LoadBalancer и Ingress Controller](03-00-Kubernetes-Services-And-Ingress.md)
   * [03-01. Синтаксис: `service.yaml` и `ingress.yaml` с Подробни Коментари](03-01-Syntax-Services-And-Ingress-YAML.md)
4. **Конфигурации, Тайни и Постоянни Данни (ConfigMaps, Secrets & PVC)**
   * [04-00. Теория: Отделяне на Настройките от Образа & Persistent Volumes](04-00-ConfigMaps-Secrets-And-Storage.md)
   * [04-01. Синтаксис: `configmap.yaml`, `secret.yaml` и `pvc.yaml`](04-01-Syntax-Config-Secrets-Storage-YAML.md)

### Инженерни Справочници (94–99)
* **[94. Етапи на Разработка и Чеклист за Пускане в Kubernetes](94-Development-Stages-And-Checklist.md)** — Стъпка по стъпка от Docker Image до работещ клъстер.
* **[95. Блок Схеми и Архитектурни Диаграми (Kubernetes)](95-Architecture-Diagrams-And-Flowcharts.md)** — Пътят на заявката през Ingress $\rightarrow$ Service $\rightarrow$ Pod.
* **[96. Мащабиране (HPA) & Helm Чатове (Управление на Пакети)](96-Autoscaling-HPA-And-Helm.md)** — Автоматично добавяне на копия при голям трафик.
* **[97. `kubectl` & Kubernetes YAML Cheat Sheet](97-Category-Cheat-Sheet.md)** — Бърз справочник за ежедневна работа.
* **[98. Common Errors, CrashLoopBackOff & Fixes](98-Common-Errors-And-Fixes.md)** — Най-честите статуси на грешки (`CrashLoopBackOff`, `ImagePullBackOff`, `Pending`) и как да ги оправим.
* **[99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)** — Въпроси за DevOps и Cloud интервюта.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Kubernetes?](00-Intro-Kubernetes-Basics.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
