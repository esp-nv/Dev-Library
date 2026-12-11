[⬅️ Предишна](98-Local-Emulators-And-Testing-Guide.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

---

# ✅ 99: Multi-Cloud SDK Architecture Checklist

Финален инженерен чеклист за преглед на код (*Code Review*) и готовност за продукция (*Production Readiness*) при работа с AWS и Azure SDK.

---

## 1. Сигурност и идентичност (Security & IAM)
- [ ] **Нула статични ключове в кода и Git:** Използват се единствено IAM Roles, Managed Identities или Workload Identity Federation.
- [ ] **Принцип на най-малките привилегии:** Всяка микроуслуга има собствена роля с права само върху конкретните ресурси (конкретен S3 bucket, конкретна таблица или опашка).
- [ ] **Шифроване при пренос (In-Transit):** Всички връзки към бази данни, кешове и API крайни точки изискват TLS 1.2+.
- [ ] **Безпаролен достъп до бази данни и кешове:** Използват се временни IAM / Entra ID токени вместо пароли в Connection Strings.

## 2. Производителност и мащабиране (Performance)
- [ ] **Singleton SDK клиенти:** Всички клиенти са инициализирани веднъж при стартиране (или извън Lambda/Function handler-а) и се преизползват.
- [ ] **Асинхронно I/O:** Използват се `async/await` (Python `aioboto3`/Azure async, C# `Task`, JS `Promise`, Java `AsyncClient`) при високо натоварени уеб услуги.
- [ ] **Batch операции:** При работа с опашки, събития и NoSQL записи се използват групови заявки (`SendMessageBatch`, `BatchWriteItem`).
- [ ] **Без `Scan` заявки:** Всички заявки към NoSQL бази данни използват Partition Key или вторичен индекс (GSI).

## 3. Устойчивост и наблюдаемост (Resilience & Observability)
- [ ] **Изрични таймаути:** Зададени са `ConnectTimeout` и `ReadTimeout`, за да не блокират нишките при мрежови проблеми.
- [ ] **Dead-Letter Queues (DLQ):** Всяка опашка (SQS / Service Bus) и Event Router имат конфигуриран DLQ и аларма при поява на съобщения в него.
- [ ] **Идемпотентност:** Потребителите на събития и опашки обработват безопасно дублирани съобщения чрез уникални идентификатори.
- [ ] **Структурирани JSON логове и Tracing:** Всички логове съдържат `TraceId` (W3C `traceparent`), без да записват чувствителни данни или токени.

---

[⬅️ Предишна](98-Local-Emulators-And-Testing-Guide.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](README.md)

© 2026 Dev-Library / Cloud-SDK-Multi-Language-Atlas
