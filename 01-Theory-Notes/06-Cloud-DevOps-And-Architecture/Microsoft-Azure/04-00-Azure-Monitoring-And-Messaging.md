[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 03-01. Интеграция на Azure Key Vault в ASP.NET Core — Syntax](03-01-Syntax-CSharp-KeyVault.md) | [➡️ Следваща: 04-01. Настройка на Application Insights & Azure Function в .NET — Syntax](04-01-Syntax-AppInsights-And-Functions.md)

---

# ☁️ 04-00. Мониторинг, Опашки и Безсървърни Функции (Теория)

> **Резюме:** Когато приложението ви работи в облака пред реални потребители, трябва да виждате в реално време защо дадена страница зарежда бавно (**Application Insights**), да отделяте тежките задачи (като изпращане на имейли или генериране на PDF) чрез опашки (**Azure Service Bus**) и да изпълнявате кратки фонови задачи без да поддържате сървър (**Azure Functions**).

---

## 1. Наблюдение на Живо: Azure Application Insights

**Application Insights** е „черната кутия“ и рентгенът на вашето .NET приложение в облака:
* **End-to-End Transaction Tracing:** Когато потребител се оплаче, че поръчката му се е бавила 5 секунди, виждате точна разбивка: `20 ms в ASP.NET Controller` → `4800 ms бавна SQL заявка` → `180 ms извикване към външно API`.
* **Live Metrics:** Следите на живо броя заявки в секунда, натоварването на CPU/RAM и възникналите Exceptions в момента, в който се случват.
* **Application Map:** Автоматично чертае визуална карта на всички ваши микросървиси, бази данни и външни API-та и показва къде има грешки.

---

## 2. Асинхронна Комуникация: Azure Service Bus срещу Storage Queues

| Характеристика | Azure Storage Queues | Azure Service Bus (Индустриален стандарт) |
| :--- | :--- | :--- |
| **За какво е?** | Прости списъци със задачи (FIFO) | Сложна корпоративна комуникация между микросървиси |
| **Publish / Subscribe (Topics)** | Не (1 съобщение → 1 получател) | **Да (Topics & Subscriptions)** — 1 събитие „Нова поръчка“ се чете едновременно от Billing, Warehouse и Email сървисите! |
| **Dead-Letter Queue (DLQ)** | Не | **Да (вградено)** — ако съобщение се провали 5 пъти, отива в специална „карантинна“ опашка за преглед, без да спира системата |
| **Цена** | Изключително евтино (стотинки) | Basic ниво (~0.05\$/ден) или Standard за Topics |

---

## 3. Azure Functions (Serverless — Код Без Сървър)

**Azure Functions** ви позволява да напишете само един C# метод, който се стартира автоматично при дадено събитие (**Trigger**), свършва си работата за 2 секунди и изчезва:

```text
  [ Събитие / Trigger ]                      [ Azure Function (C# метод) ]
  • Timer: "Всеки ден в 02:00"      ───┐
  • Blob: "Качена е нова снимка"    ───┼───► Събужда се ──► Преоразмерява снимката ──► Заспива!
  • Service Bus: "Ново съобщение"   ───┘     (Плащате само за тези 2 секунди изпълнение!)
```

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 03-01. Интеграция на Azure Key Vault в ASP.NET Core — Syntax](03-01-Syntax-CSharp-KeyVault.md) | [➡️ Следваща: 04-01. Настройка на Application Insights & Azure Function в .NET — Syntax](04-01-Syntax-AppInsights-And-Functions.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
