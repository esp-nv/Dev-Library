[⬅️ Предишна](08-04-Observability-Telemetry-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-01-Caching-InMemory-Stores-Python.md)

---

# ⚡ Тема 09: Caching & In-Memory Stores (Теория и Архитектура)

**In-Memory Caching** съхранява често четени данни директно в оперативната памет (RAM), намалявайки времето за отговор от десетки милисекунди (дискови бази данни) до **под 1 милисекунда** и предпазвайки основната база данни от претоварване при пиков трафик.

---

## 1. Фундаментални концепции и шаблони (Caching Patterns)

* **Cache-Aside (Lazy Loading):** Най-разпространеният шаблон. Приложението първо проверява в кеша (*Cache Hit*). При липса (*Cache Miss*), чете данните от основната база данни, записва ги в кеша с определен **TTL** (*Time-to-Live*) и ги връща на клиента.
* **Write-Through:** При всеки запис данните се обновяват едновременно в кеша и в основната база данни. Гарантира актуални данни, но добавя латентност при запис.
* **Eviction Policies (Политики за изчистване):** Когато паметта се запълни, двигателят премахва стари записи по правила като **LRU** (*Least Recently Used*), **LFU** (*Least Frequently Used*) или изтичащ TTL (`volatile-lru`).
* **Cache Stampede (Thundering Herd):** Ситуация, при която популярен ключ изтече и стотици паралелни заявки едновременно ударят базата данни. Решава се чрез *TTL Jitter* (случайно отклонение в TTL) или *Distributed Locking* (`SET NX`).
* **Distributed Sessions & Rate Limiting:** Освен за кеш, Redis/Valkey се използва за споделени потребителски сесии между множество контейнери и за броячи при ограничаване на трафика (*Sliding Window Rate Limiter*).

---

## 2. Архитектурно сравнение: Amazon ElastiCache vs. Azure Cache for Redis

| Характеристика | Amazon ElastiCache | Azure Cache for Redis / Azure Managed Redis |
| :--- | :--- | :--- |
| **Поддържани двигатели** | **Valkey**, **Redis OSS** и **Memcached** | **Redis** (Community & Enterprise tiers) |
| **Serverless опция** | **ElastiCache Serverless** (автоматично скалиране на памет и ECPU) | **Azure Managed Redis** (Balanced, Memory & Compute Optimized) |
| **Автентикация** | **IAM Authentication** (временни токени), Redis ACLs (v6+) или AUTH token | **Microsoft Entra ID** (RBAC токени) или Access Keys |
| **Висока наличност (HA)** | Multi-AZ с автоматичен *Failover* (под 10–15 сек.) | Zone-Redundant репликация с 99.99% – 99.999% SLA |
| **Криптиране** | TLS 1.2+ (*In-Transit*) и AWS KMS (*At-Rest*) | Задължителен TLS 1.2+ (порт `6380`) и Azure Managed Keys |

---

## 3. Добри практики (Best Practices) в продукционна среда

1. **Винаги задавайте TTL:** Никога не записвайте кеш ключове без срок на валидност, освен ако не използвате Redis като основно хранилище за сесии.
2. **Използвайте Connection Pooling (Singleton клиент):** Създаването на нова TCP + TLS връзка при всяка заявка убива производителността. Инициализирайте Redis клиента веднъж при стартиране на приложението.
3. **Избягвайте тежки блокиращи команди:** Никога не изпълнявайте `KEYS *` в продукция (блокира единствената нишка на Redis). Използвайте `SCAN` за обхождане на ключове.
4. **Именуване на ключове с префикси:** Използвайте структурирани имена с двоеточие, напр. `orders:v1:user:1042`, за лесно групиране и инвалидиране.

---

[⬅️ Предишна](08-04-Observability-Telemetry-Java.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](09-01-Caching-InMemory-Stores-Python.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
