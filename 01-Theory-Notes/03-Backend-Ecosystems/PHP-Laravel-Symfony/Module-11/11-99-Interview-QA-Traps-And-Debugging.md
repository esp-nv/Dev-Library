[⬅️ 11-98. Distributed Systems, EDA & Multi-Tenancy Common Errors & Fixes](11-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ Module 12: Capstone Production Reference Architecture](../Module-12/README.md)

---

# 11-99. Distributed Systems, EDA & Multi-Tenancy Interview Q&A, Скрити Капани & Debugging Techniques

**Цел:** Senior въпроси по разпределена консистентност, идемпотентност, Saga процеси и multi-tenancy в PostgreSQL, плюс директни SQL проверки при инцидент.

## 🧭 Съдържание на темата
* [1. Интервю въпросник (Top 6 въпроса с точни Senior отговори)](#1-интервю-въпросник-top-6-въпроса-с-точни-senior-отговори)
* [2. Скрити капани](#2-скрити-капани)
* [3. Команди за диагностика и проверка](#3-команди-за-диагностика-и-проверка)

---

## 1. ИНТЕРВЮ ВЪПРОСНИК (TOP 6 ВЪПРОСА С ТОЧНИ SENIOR ОТГОВОРИ)

1. **Въпрос:** *„Защо при `Idempotency-Key` проверяваш и хеша на тялото на заявката?“*
   * **Отговор:** Защото повторното изпращане на същия ключ с различна сума или получател е клиентски бъг или конфликт; връщането на стария отговор би скрило проблема, затова се връща `422 Unprocessable Entity`.

2. **Въпрос:** *„Каква е разликата между rollback в SQL транзакция и компенсация в Saga?“*
   * **Отговор:** SQL rollback връща незавършени промени преди `COMMIT` с пълна изолация; Saga компенсацията е нова бизнес операция (напр. refund или освобождаване на резервация), която отменя вече потвърден ефект и е видима за останалите процеси.

3. **Въпрос:** *„Защо `ENABLE ROW LEVEL SECURITY` не е достатъчно, ако приложението се свързва като собственик на таблицата?“*
   * **Отговор:** По подразбиране собственикът на таблицата заобикаля RLS политиките; нужни са едновременно отделна непривилегирована роля за приложението и `ALTER TABLE ... FORCE ROW LEVEL SECURITY`.

4. **Въпрос:** *„Как предотвратяваш ситуация, в която събитие `OrderCancelled (v3)` пристига преди `OrderUpdated (v2)` в read модела?“*
   * **Отговор:** Пазиш `last_version` в таблицата на проекцията и обновяваш реда само при `WHERE order_read_model.last_version < EXCLUDED.last_version`, така че по-старата версия не връща състоянието назад.

5. **Въпрос:** *„Защо `upcasting` на събития е за предпочитане пред `UPDATE` на историческия event log?“*
   * **Отговор:** Защото event log-ът остава непроменен одитен запис, а при грешка в трансформацията можеш да поправиш upcaster-а и да пуснеш replay наново без загуба на оригиналните данни.

6. **Въпрос:** *„Как обновяваш тежка read проекция без прекъсване на четенето?“*
   * **Отговор:** Изграждаш нова таблица (`order_read_model_v2`) чрез replay, наваксваш последните събития до нулево изоставане и превключваш името в транзакция (`ALTER TABLE ... RENAME`).

---

## 2. СКРИТИ КАПАНИ

1. **Използване на `SET` вместо `SET LOCAL` (или `set_config(..., false)`) зад PgBouncer:** При transaction pooling настройката остава закачена за физическата връзка и може да премине към следващия наемател.
2. **Хеширане на суровия JSON низ без канонизация на ключовете:** Едно и също тяло с разместен ред на ключовете (`{"a":1,"b":2}` срещу `{"b":2,"a":1}`) получава различен SHA-256 хеш.
3. **Забравен `tenant_id` като първа колона в индексите на големи RLS таблици:** Води до скъпи последователни сканирания с растежа на броя клиенти.

---

## 3. КОМАНДИ ЗА ДИАГНОСТИКА И ПРОВЕРКА

```sql
-- Проверка кои таблици имат активирани RLS и FORCE RLS
SELECT relname, relrowsecurity, relforcerowsecurity
FROM pg_class
WHERE relnamespace = 'public'::regnamespace
  AND relkind = 'r'
ORDER BY relname;

-- Проверка за заседнали Saga процеси в състояние started или compensating
SELECT saga_id, tenant_id, order_id, state, updated_at
FROM checkout_sagas
WHERE state IN ('started', 'compensating')
  AND updated_at < NOW() - INTERVAL '5 minutes'
ORDER BY updated_at ASC;
```

---

[⬅️ 11-98. Distributed Systems, EDA & Multi-Tenancy Common Errors & Fixes](11-98-Common-Errors-And-Fixes.md) | [📂 Назад към 🐘 Module 11: Distributed Systems, Event-Driven Architecture & Multi-Tenancy Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 11 — Distributed Systems, Event-Driven Architecture & Multi-Tenancy](README.md) | [➡️ Module 12: Capstone Production Reference Architecture](../Module-12/README.md)

© 2026 Dev-Library / 11-99. Distributed Systems, EDA & Multi-Tenancy Interview Q&A, Скрити Капани & Debugging Techniques
