[⬅️ 10-03-01. Timeouts, Retries with Jitter & Circuit Breaker CheatSheet](10-03-01-Timeouts-Retries-And-Circuit-Breaker-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-04-01. API Versioning & Backward Compatibility CheatSheet](10-04-01-API-Versioning-And-Backward-Compatibility-CheatSheet.md)

---

# 10-04-00. API Versioning & Backward Compatibility: Концепции

**Цел:** Развитие на публичните HTTP договори без чупене на мобилни приложения и партньорски интеграции чрез адитивни промени, ясни правила за breaking changes и стандартизирани **`Deprecation`** / **`Sunset`** заглавки.

## 1. Коя промяна е безопасна и коя изисква нова версия

| Адитивна промяна (съвместима в `v1`) | Несъвместима промяна (изисква `v2`) |
| :--- | :--- |
| Добавяне на ново незадължително поле в JSON отговора | Премахване или преименуване на съществуващо поле |
| Добавяне на нов незадължителен query/body параметър със стойност по подразбиране | Промяна на типа (`"1200"` -> `1200` или обект -> масив) |
| Добавяне на нов endpoint (`POST /api/v1/exports`) | Превръщане на незадължително поле в задължително |

## 2. Жизнен цикъл при извеждане на стара версия от употреба

```text
1. Обявяване:  v1 започва да връща Deprecation, Sunset и Link (rel="successor-version")
2. Телеметрия: Метриката api_requests_total{version="v1", client="..."} следи оставащите клиенти
3. Контакт:    Уведомяване на интеграторите с конкретни логове на засегнатите маршрути
4. Изключване: След датата Sunset и нулев активен трафик v1 връща 410 Gone
```

## 3. URI версия (`/api/v1/...`) срещу заглавка
* **URI версията (`/api/v1/...`)** е най-практична за публични REST API-та: вижда се веднага в логовете, лесно се рутира на ниво API gateway / reverse proxy и се кешира по URL без допълнителни `Vary` правила.
* Вътрешната бизнес логика остава една — само тънкият HTTP адаптер (request/response mapper) превежда между `v1` и `v2`.

---

[⬅️ 10-03-01. Timeouts, Retries with Jitter & Circuit Breaker CheatSheet](10-03-01-Timeouts-Retries-And-Circuit-Breaker-CheatSheet.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-04-01. API Versioning & Backward Compatibility CheatSheet](10-04-01-API-Versioning-And-Backward-Compatibility-CheatSheet.md)

© 2026 Dev-Library / 10-04-00. API Versioning & Backward Compatibility: Концепции
