[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 97. `kubectl` & Kubernetes YAML Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

---

# 🚫 98. Common Errors, CrashLoopBackOff & Fixes (Kubernetes)

> **Резюме:** Какво означават най-честите статуси на грешки, които ще видите в колоната `STATUS` при командата `kubectl get pods`, и как точно да ги диагностицирате и поправите.

---

## 1. `ImagePullBackOff` или `ErrImagePull`

* **Какво означава?** Kubernetes се опитва да изтегли вашия Docker Image от регистъра, но не успява.
* **Най-чести причини:**
  1. Правописна грешка в името на образа или несъществуващ таг (напр. `myshop-api:9.9.9`).
  2. Образът е в **частен** регистър (Private Registry), а не сте задали `imagePullSecrets` в `Deployment`-а.
* **Диагностика:** Изпълнете `kubectl describe pod <pod-name>` и прочетете секцията `Events:` най-отдолу.

---

## 2. `CrashLoopBackOff`

* **Какво означава?** Контейнерът стартира, но приложението вътре гърми след няколко секунди; Kubernetes го рестартира, то пак гърми, и клъстерът започва да чака все по-дълго (10 сек, 20 сек, 40 сек...) между опитите.
* **Най-чести причини:**
  1. Липсващ или грешен `ConnectionString` / Environment Variable (напр. API-то не може да се свърже с базата данни при старт и хвърля необработено изключение).
  2. Грешка в кода при стартиране (`Program.cs`).
* **Диагностика:** Изпълнете **`kubectl logs <pod-name> --previous`**, за да видите точното C# / Node.js изключение преди срива!

---

## 3. `Pending` (Pod-ът Стои в Изчакване и Не Стартира)

* **Какво означава?** `Scheduler`-ът не може да намери нито един подходящ Worker Node, на който да пусне този Pod.
* **Най-чести причини:**
  1. Поискали сте твърде много RAM или CPU в `resources.requests` (напр. `memory: "16Gi"`), а сървърите в клъстера нямат толкова свободна памет.
  2. Pod-ът чака `PersistentVolumeClaim (PVC)`, който все още не е създаден (`Pending`).
* **Диагностика:** `kubectl describe pod <pod-name>` $\rightarrow$ вижте съобщението `FailedScheduling` в `Events:`.

---

## 4. `OOMKilled` (Exit Code 137)

* **Какво означава?** *Out Of Memory Killed* — приложението ви е използвало повече RAM памет от разрешения таван в `resources.limits.memory`, и Linux ядрото го е убило мигновено.
* **Решение:** Проверете за изтичане на памет (Memory Leak) в кода или увеличете `limits.memory` в `deployment.yaml`.

---

## 5. `Service` Връща Connection Refused или Timeout

* **Причина:** `Service`-ът не намира нито един Pod, защото етикетите не съвпадат, или `targetPort` в `service.yaml` не отговаря на реалния порт в `Dockerfile` (`8080`).
* **Решение:** Пуснете `kubectl get endpoints <service-name>`. Ако списъкът е празен (`<none>`), сравнете `spec.selector` в `service.yaml` с `spec.template.metadata.labels` в `deployment.yaml`.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☸️ Kubernetes Оркестрация](README.md) | [⬅️ Предишна: 97. `kubectl` & Kubernetes YAML Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / ☸️ Kubernetes Оркестрация
