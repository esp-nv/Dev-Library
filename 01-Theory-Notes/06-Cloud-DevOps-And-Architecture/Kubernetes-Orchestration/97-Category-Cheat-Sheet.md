[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 96. Автоматично Мащабиране (HPA) & Helm](96-Autoscaling-HPA-And-Helm.md) | [➡️ Следваща: 98. Common Errors, CrashLoopBackOff & Fixes](98-Common-Errors-And-Fixes.md)

---

# 📋 97. `kubectl` & Kubernetes YAML — Cheat Sheet

> **Резюме:** Бърз справочник с най-важните `kubectl` команди за преглед, дебъгване, мащабиране и управление на ресурси.

---

## 1. Преглед на Ресурси (`get` & `describe`)

| Задача | Команда |
| :--- | :--- |
| Всички основни ресурси в текущия namespace | `kubectl get all` |
| Списък с Pod-ове + IP адреси и сървъри | `kubectl get pods -o wide` |
| Следене на промените по Pod-овете на живо | `kubectl get pods -w` |
| Детайлна информация и събития за конкретен Pod | `kubectl describe pod <pod-name>` |
| Проверка дали Service е свързан с Pod-ове | `kubectl get endpoints <service-name>` |

---

## 2. Дебъгване на Проблеми (`logs` & `exec`)

| Задача | Команда |
| :--- | :--- |
| Преглед на конзолния изход (логовете) на Pod | `kubectl logs <pod-name>` |
| Следене на логовете в реално време | `kubectl logs -f <pod-name>` |
| Логове на **предишния** рестартиран контейнер (при срив!) | `kubectl logs <pod-name> --previous` |
| Влизане с терминал вътре в работещ контейнер | `kubectl exec -it <pod-name> -- sh` |
| Временен тунел от лаптопа към Service в клъстера | `kubectl port-forward svc/<service-name> 5000:80` |

---

## 3. Прилагане, Мащабиране и Откат

| Задача | Команда |
| :--- | :--- |
| Създаване или обновяване от YAML файл (или цяла папка) | `kubectl apply -f deployment.yaml` / `kubectl apply -f ./k8s/` |
| Изтриване на ресурси от YAML файл | `kubectl delete -f deployment.yaml` |
| Ръчна промяна на броя копия | `kubectl scale deployment <name> --replicas=4` |
| Рестартиране на всички Pod-ове без прекъсване | `kubectl rollout restart deployment/<name>` |
| Връщане на предишната версия при неуспешен ъпдейт | `kubectl rollout undo deployment/<name>` |

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 96. Автоматично Мащабиране (HPA) & Helm](96-Autoscaling-HPA-And-Helm.md) | [➡️ Следваща: 98. Common Errors, CrashLoopBackOff & Fixes](98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
