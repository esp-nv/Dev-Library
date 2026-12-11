[⬅️ Предишна](09-04-Caching-InMemory-Stores-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-01-Relational-Databases-IAM-Auth-Python.md)

---

# 🗃️ Тема 10: Relational Databases & IAM Auth (Теория и Архитектура)

Управляваните релационни бази данни (**Amazon RDS / Aurora** и **Azure SQL / Azure Database for PostgreSQL**) автоматизират архивирането, пачването, репликацията и възстановяването при срив (*Failover*). В съвременните облачни системи традиционната автентикация със статично потребителско име и парола се заменя с **IAM / Entra ID Token Authentication** — приложението генерира временен криптографски токен чрез облачния SDK и го подава като парола при отваряне на връзката.

---

## 1. Фундаментални концепции

* **Passwordless Database Authentication:** Вместо статична парола, базата данни е конфигурирана да се доверява на облачния доставчик на идентичности (**AWS IAM** или **Microsoft Entra ID**). Приложението изисква временен токен (валиден **15 минути** в AWS RDS и **5–60 минути** в Azure) и се свързва по шифрован TLS канал.
* **Connection Pooling vs. Serverless Scaling:** Релационните бази данни имат строг лимит на едновременните TCP връзки (`max_connections`). При сървърлес архитектури (Lambda / Azure Functions) се използват управлявани проксита (**Amazon RDS Proxy** или **PgBouncer** в Azure), които мултиплексират хиляди краткотрайни заявки върху малък брой постоянни връзки към базата.
* **Read Replicas & Read/Write Splitting:** За четене-интензивни натоварвания (*Read-Heavy*) трафикът се разделя: `INSERT/UPDATE/DELETE` заявките отиват към **Primary (Writer) Endpoint**, а `SELECT` заявките — към **Reader Endpoint**.
* **TLS / SSL Certificate Verification:** Комуникацията с облачна релационна база данни изисква задължително TLS криптиране (`sslmode=require` или `verify-full`) с официалния публичен CA сертификат на облачния доставчик.

---

## 2. Архитектурно сравнение: Amazon RDS / Aurora vs. Azure SQL & PostgreSQL

| Характеристика | Amazon Web Services (RDS & Aurora) | Microsoft Azure (Azure SQL & Flexible Server) |
| :--- | :--- | :--- |
| **Поддържани двигатели** | PostgreSQL, MySQL, MariaDB, SQL Server, Oracle, **Amazon Aurora** | **Azure SQL Database**, Azure Database for PostgreSQL, MySQL |
| **Безпаролна автентикация** | **IAM Database Authentication** (`GenerateDbAuthToken` през RDS SDK) | **Microsoft Entra ID Authentication** (`DefaultAzureCredential` токен) |
| **Живот на токена** | Фиксиран на **15 минути** (генерира се локално чрез SigV4 подпис) | Обикновено **5 до 60 минути** (издава се от Entra ID OAuth 2.0 endpoint) |
| **Connection Pooling** | **Amazon RDS Proxy** (поддържа и IAM Auth + Secrets Manager) | Вграден **PgBouncer** (PostgreSQL) или ADO.NET / HikariCP pooling |
| **Serverless опция** | **Aurora Serverless v2** (моментално скалиране на ACUs) | **Azure SQL Serverless** (автоматично паузиране при липса на трафик) |

---

## 3. Добри практики (Best Practices) в продукционна среда

1. **Генерирайте нов токен при всяка нова връзка:** Тъй като IAM/Entra токените изтичат бързо, конфигурирайте Connection Pool-а (напр. HikariCP, SQLAlchemy, ADO.NET) да извиква генератора на токен при отваряне на нова физическа връзка, а не да кешира стар токен завинаги.
2. **Винаги активирайте TLS (`sslmode=require`):** IAM автентикацията в RDS и Entra ID в Azure отказват некриптирани връзки по дизайн.
3. **Задайте разумни таймаути на заявките:** Използвайте `statement_timeout` (PostgreSQL) или `CommandTimeout` (SQL Server), за да не позволите на бавна заявка да заключи всички връзки в пула.
4. **Използвайте Parameterized Queries:** Винаги подавайте параметрите отделно от SQL низа, за да елиминирате напълно риска от *SQL Injection*.

---

[⬅️ Предишна](09-04-Caching-InMemory-Stores-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](10-01-Relational-Databases-IAM-Auth-Python.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
