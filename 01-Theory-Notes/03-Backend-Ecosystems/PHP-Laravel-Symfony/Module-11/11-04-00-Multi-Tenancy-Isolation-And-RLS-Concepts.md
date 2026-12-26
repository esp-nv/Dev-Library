[⬅️ 11-03-01. Еволюция на Event Схеми и Tolerant Reader CheatSheet](11-03-01-Event-Schema-Evolution-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-04-01. Multi-Tenancy Изолация и PostgreSQL RLS CheatSheet](11-04-01-Multi-Tenancy-Isolation-And-RLS-CheatSheet.md)

---

# 11-04-00. Multi-Tenancy Изолация и PostgreSQL RLS: Концепции

**Цел:** Избор на подходящ модел за изолация на наематели (*tenants*) в B2B SaaS приложения и налагане на твърда защита в споделена **PostgreSQL** база чрез **Row-Level Security (RLS)** и транзакционен `SET LOCAL`.

## 1. Сравнение на трите модела за Multi-Tenancy

| Модел | Изолация | Оперативна цена (миграции и пулове) | Кога е най-подходящ |
| :--- | :--- | :--- | :--- |
| **Споделена схема + RLS (`tenant_id` колона)** | Логическа, наложена от ядрото на PostgreSQL | Ниска (една схема, един connection pool) | Десетки до хиляди стандартни SaaS клиенти |
| **Schema-per-tenant** | Отделна PostgreSQL схема на клиент | Средна (миграциите минават през N схеми) | До ~100–200 клиента с умерени изисквания |
| **Database-per-tenant** | Пълна физическа/логическа изолация и отделен бекъп | Висока (отделни пулове, ключове и мониторинг) | Регулирани enterprise клиенти и локални региони |

## 2. Защо `SET LOCAL` е критичен при connection pooling (PgBouncer)

```text
❌ SET app.tenant_id = 'tenant-A' (на ниво сесия):
   Връзката се връща в PgBouncer transaction pool със запазено 'tenant-A'
   ──► следващата заявка на tenant-B рискува да прочете данни на tenant-A!

✅ BEGIN;
   SET LOCAL app.tenant_id = 'tenant-A';
   SELECT * FROM orders;   -- PostgreSQL добавя автоматично tenant_id = current_setting(...)
   COMMIT;                 -- настройката изчезва автоматично в края на транзакцията!
```

## 3. Задължителни правила за PostgreSQL RLS
1. Приложната роля **не бива** да е собственик на таблицата или да има `BYPASSRLS` (освен отделен контролиран миграционен потребител).
2. Активирай и `FORCE ROW LEVEL SECURITY`, за да важи политиката дори при промяна на собствеността.
3. Всеки съставен индекс започва с `tenant_id` (напр. `(tenant_id, created_at DESC, id DESC)`), за да останат заявките бързи при растеж на таблицата.

---

[⬅️ 11-03-01. Еволюция на Event Схеми и Tolerant Reader CheatSheet](11-03-01-Event-Schema-Evolution-CheatSheet.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ 11-04-01. Multi-Tenancy Изолация и PostgreSQL RLS CheatSheet](11-04-01-Multi-Tenancy-Isolation-And-RLS-CheatSheet.md)

© 2026 Dev-Library / 11-04-00. Multi-Tenancy Изолация и PostgreSQL RLS: Концепции
