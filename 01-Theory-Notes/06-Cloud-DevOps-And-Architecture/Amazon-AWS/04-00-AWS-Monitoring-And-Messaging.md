[⬅️ Предишна: 03-01. Синтаксис: IAM Policies & C# AWS Secrets Manager](03-01-Syntax-IAM-Policies-And-Secrets.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 04-01. Синтаксис: Опашки в C# с Amazon SQS (AWSSDK.SQS)](04-01-Syntax-CSharp-SQS-Messaging.md)

---

# 🟠 04-00. Мониторинг и Опашки: CloudWatch, SQS & SNS

> **Резюме:** В разпределените микросървисни системи приложенията не трябва да чакат тежки операции (генериране на PDF, изпращане на имейли) в реално време. **Amazon SQS** и **Amazon SNS** осигуряват асинхронна комуникация без загуба на съобщения, а **Amazon CloudWatch** събира всички логове, метрики и аларми на едно място.

---

## 1. Amazon CloudWatch — Очите и Ушите на AWS

**CloudWatch** е централната система за наблюдение (Observability) в AWS:
* **CloudWatch Logs:** Всички конзолни логове (`Console.WriteLine` / `ILogger` в .NET) от ECS контейнери и Lambda функции се изпращат автоматично в **Log Groups** и **Log Streams**.
* **CloudWatch Metrics:** Следи натоварването в реално време — `CPUUtilization`, `MemoryUtilization`, брой HTTP 5xx грешки или брой чакащи съобщения в опашка.
* **CloudWatch Alarms:** Изпраща известие (по имейл, Slack или стартира Auto Scaling), когато метрика премине праг (напр. *„CPU > 80% за 5 минути“* или *„Бюджетът надхвърли \$50“*).

---

## 2. Amazon SQS срещу Amazon SNS (Асинхронни Съобщения)

```text
   Pub/Sub (1 към Много)                     Queue (1 към 1 / Worker Pool)
┌─────────────────────────┐               ┌───────────────────────────────────┐
│       Amazon SNS        │               │            Amazon SQS             │
│ (Simple Notification)   │               │      (Simple Queue Service)       │
├─────────────────────────┤               ├───────────────────────────────────┤
│  Publisher изпраща веднъж│               │  Producer пуска съобщение в опашка │
│            │            │               │                 │                 │
│     ┌──────┴──────┐     │               │                 ▼                 │
│     ▼             ▼     │               │        [ msg3 | msg2 | msg1 ]     │
│  Email         SQS #1   │               │                 │                 │
│  Lambda        SQS #2   │               │                 ▼                 │
│                         │               │      Consumer (Worker) го взима,  │
│  • Push модел           │               │      обработва и ИЗТРИВА!         │
└─────────────────────────┘               └───────────────────────────────────┘
```

### Ключови концепции при Amazon SQS
1. **Standard Queue срещу FIFO Queue:**
   * **Standard:** Почти неограничена пропускателна способност, гарантира доставка **поне веднъж (At-Least-Once)** и приблизителна подредба.
   * **FIFO (`.fifo`):** Гарантира стриктна подредба **First-In-First-Out** и обработка **точно веднъж (Exactly-Once)** (за финансови транзакции).
2. **Visibility Timeout:** Когато Worker прочете съобщение от SQS, то не се изтрива веднага, а става „невидимо“ за другите Worker-и за определен период (напр. 30 секунди). Ако Worker-ът се срине преди да извика `DeleteMessage`, съобщението се появява отново в опашката и никога не се губи!
3. **Dead-Letter Queue (DLQ):** Резервна опашка, в която SQS автоматично премества „отровни“ съобщения, които са се провалили 3 или 5 пъти подред, за да не блокират основната опашка.

---

[⬅️ Предишна: 03-01. Синтаксис: IAM Policies & C# AWS Secrets Manager](03-01-Syntax-IAM-Policies-And-Secrets.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟠 Amazon Web Services](README.md) | [➡️ Следваща: 04-01. Синтаксис: Опашки в C# с Amazon SQS (AWSSDK.SQS)](04-01-Syntax-CSharp-SQS-Messaging.md)

© 2026 Dev-Library / 🟠 Amazon Web Services

