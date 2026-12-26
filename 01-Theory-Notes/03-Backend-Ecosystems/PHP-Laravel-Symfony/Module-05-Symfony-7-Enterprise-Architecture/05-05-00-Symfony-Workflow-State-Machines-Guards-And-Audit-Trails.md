[⬅️ Предишна](05-04-01-Symfony-Security-Authenticators-Firewalls-And-Voters-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-05-01-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails-CheatSheet.md)

---

# 🐘 05-05-00. Symfony Workflow: State Machines, Guards & Audit Trails — Теория & Капани

**Резюме:** Как да замените разпръснатите `if ($order->status === ...)` проверки със **Symfony 7 Workflow** (`type: state_machine`), как да блокирате невалидни преходи чрез `#[AsGuardListener]` и как да записвате надежден одит дневник при всеки завършен преход (`#[AsCompletedListener]`).

---

## 1. `state_machine` срещу `workflow`

| Режим | Брой активни състояния (`places`) едновременно | Типична употреба |
| :--- | :--- | :--- |
| **`state_machine`** | Точно **1** (единично поле `status` в базата данни) | Поръчки, фактури, заявки за одобрение, абонаменти |
| **`workflow`** (Petri net) | **1 или повече** паралелни места (масив/карта) | Паралелни процеси (напр. едновременно опаковане и проверка на плащане) |

```text
draft ──(submit)──► pending_review ──(approve)──► approved ──(pay)──► paid
                          │
                     (reject)
                          ▼
                      rejected
```

---

## 2. Жизнен цикъл на един преход (`apply()`)

1. **`guard`:** Проверява дали текущото място позволява прехода и дали бизнес условията са изпълнени (напр. сумата е `> 0`, има поне един ред). При блокиране `$event->setBlocked(true, 'причина')`.
2. **`leave` / `transition`:** Изпълнява се преди промяната на полето за състояние.
3. **Запис на новото място** през конфигурирания `marking_store` (`method` върху свойството `status`).
4. **`enter` / `entered` / `completed`:** Подходящо място за запис на одит запис (`from`, `to`, `transition`, `occurred_at`) и изпращане на домейн събитие след `commit`.

---

## 3. Чести капани при Symfony Workflow

* **Директно извикване на `$order->setStatus('paid')` извън Workflow:** Заобикаля всички guard правила и одит listener-и. Дръжте сетъра видим само за `marking_store` (или минавайте единствено през домейн метод / `WorkflowInterface::apply()`).
* **Тежки странични ефекти (HTTP/имейл) вътре в `#[AsGuardListener]`:** Guard listener-ите се извикват и при `can()` (напр. за да реши UI кои бутони да покаже). Пазете guard проверките бързи, чисти и без странични ефекти.
* **Липса на оптимистично или песимистично заключване при паралелни преходи:** Ако две заявки прочетат поръчката в `pending_review` и едновременно извикат `approve` и `reject`, последната презаписва първата. Заключвайте реда (`FOR UPDATE`) или ползвайте `#[ORM\Version]` върху entity класа.

---

[⬅️ Предишна](05-04-01-Symfony-Security-Authenticators-Firewalls-And-Voters-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](05-05-01-Symfony-Workflow-State-Machines-Guards-And-Audit-Trails-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
