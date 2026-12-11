[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 01-01. Създаване и Deploy с Azure CLI — Syntax](01-01-Syntax-Azure-CLI-AppService.md) | [➡️ Следваща: 02-01. Качване и Четене на Файлове от C# (`Azure.Storage.Blobs`) — Syntax](02-01-Syntax-CSharp-Blob-Storage.md)

---

# ☁️ 02-00. Данни и Файлове: Azure Blob Storage & Azure SQL (Теория)

> **Резюме:** В облака уеб сървърите (App Service / Container Apps) са **временни (Stateless)** — ако качите снимка в локална папка `wwwroot/images`, при следващия Deploy или мащабиране до 3 сървъра тя ще изчезне! Затова в Azure съхраняваме файловете в **Azure Blob Storage**, а релационните данни — в управлявана база като **Azure SQL Database** или **Azure Database for PostgreSQL**.

---

## 1. Как Работи Azure Blob Storage? (Йерархия за Файлове)

**Blob Storage** (*Binary Large Object*) е изключително евтино и практически безкрайно облачно хранилище за снимки, PDF фактури, видеа и бекъпи (еквивалент на Amazon S3):

```text
┌─────────────────────────────────────────────────────────────────────────────┐
│ 1. STORAGE ACCOUNT ("stmyshop2026" — Глобално уникално име, само малки букви)│
│                                                                             │
│  ┌───────────────────────────────────┐  ┌────────────────────────────────┐  │
│  │ 2. CONTAINER: "product-images"    │  │ 2. CONTAINER: "invoices-pdf"   │  │
│  │    (Public Read — видим в уеб)    │  │    (Private — само с токен)    │  │
│  │                                   │  │                                │  │
│  │    • 3. Blob: laptop-01.webp      │  │    • 3. Blob: 2026/inv-99.pdf  │  │
│  │    • 3. Blob: phone-02.webp       │  │    • 3. Blob: 2026/inv-100.pdf │  │
│  └───────────────────────────────────┘  └────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────────────────┘
```

### Важни понятия и нива на достъп в Blob Storage:
1. **Access Tiers (Ценови класове на съхранение):**
   * **`Hot`:** За файлове, които се отварят често (снимки в онлайн магазин).
   * **`Cool`:** За файлове, които се отварят рядко (стари отчети над 30 дни — по-евтино съхранение).
   * **`Archive`:** За дългосрочни архиви (много евтино, но извличането отнема часове).
2. **SAS Token (Shared Access Signature):** Временен подписан линк (напр. валиден 15 минути), който давате на потребителя, за да изтегли частната си PDF фактура директно от Azure, без да правите целия контейнер публичен!

---

## 2. Бази Данни в Azure (Managed PaaS Databases)

Вместо да инсталирате SQL Server или PostgreSQL на виртуална машина и да се грижите за бекъпи и ъпдейти, ползвате управлявана услуга:

| Услуга в Azure | За каква база данни е? | Ключови предимства |
| :--- | :--- | :--- |
| **Azure SQL Database** | Microsoft SQL Server | Вградени автоматични бекъпи (Point-in-Time Restore), Serverless режим (спира при неактивност!) |
| **Azure Database for PostgreSQL** | PostgreSQL (Flexible Server) | Пълна съвместимост с EF Core (`Npgsql`), висока производителност и ниска цена |
| **Azure Cosmos DB** | NoSQL (JSON документи) | Милисекундна бързина по целия свят (има безплатно ниво 1000 RU/s) |
| **Azure Cache for Redis** | In-Memory Кеш | Ускорява бавните SQL заявки и пази сесии |

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Microsoft Azure](README.md) | [⬅️ Предишна: 01-01. Създаване и Deploy с Azure CLI — Syntax](01-01-Syntax-Azure-CLI-AppService.md) | [➡️ Следваща: 02-01. Качване и Четене на Файлове от C# (`Azure.Storage.Blobs`) — Syntax](02-01-Syntax-CSharp-Blob-Storage.md)

© 2026 Dev-Library / ☁️ Microsoft Azure
