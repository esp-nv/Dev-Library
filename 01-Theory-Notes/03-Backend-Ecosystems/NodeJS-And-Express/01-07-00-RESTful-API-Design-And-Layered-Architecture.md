[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-06-01. Zod Validation, Security & Errors — Syntax](01-06-01-Syntax-Validation-Security-And-Error-Handling.md) | [➡️ Следваща: 01-07-01. REST API & Layered Architecture — Syntax](01-07-01-Syntax-RESTful-API-Design-And-Layered-Architecture.md)

---

# 🟩 01-07-00. RESTful API Design & Layered Architecture (Теория)

> **Резюме:** Професионалният REST API не е просто набор от Express рутове, които директно викат базата данни. Този урок разглежда принципите на **RESTful Design** (ресурсно-ориентирани URI, HTTP методи, идемпотентност, статус кодове), **Трислойната Архитектура (Routes → Controllers → Services → Data Access)** за строго разделение на отговорностите, стратегиите за **Pagination (Offset срещу Cursor-based)** и стандартизираната документация с **OpenAPI / Swagger**.

---

## 1. Принципи на RESTful API Design

**REST (Representational State Transfer)** е архитектурен стил за изграждане на разпределени системи върху HTTP протокола:

1. **Ресурсно-ориентирани URI (Съществителни в множествено число, НЕ глаголи):**
   * ❌ Грешно: `POST /api/createUser`, `GET /api/getAllOrders`, `DELETE /api/deleteOrder/5`
   * ✅ Правилно: `POST /api/users`, `GET /api/orders`, `DELETE /api/orders/5`
2. **Семантика на HTTP методите и Идемпотентност:**
   Един метод е **идемпотентен**, ако многократното му изпълнение със същите данни води до същия краен резултат на сървъра (без нежелани странични ефекти като дублирани плащания).

| HTTP Метод | Действие (CRUD) | Идемпотентен? | Успешен Статус Код |
| :--- | :--- | :--- | :--- |
| **`GET`** | Четене на ресурс или колекция | Да | `200 OK` |
| **`POST`** | Създаване на нов ресурс | **Не** (2 заявки = 2 ресурса) | `201 Created` (+ `Location` хедър) |
| **`PUT`** | Пълна замяна на съществуващ ресурс | Да | `200 OK` или `204 No Content` |
| **`PATCH`** | Частично обновяване на полета от ресурс | Да (при директни стойности) | `200 OK` |
| **`DELETE`** | Изтриване на ресурс | Да | `204 No Content` |

3. **Версиониране на API:** Винаги включвайте версия в пътя (`/api/v1/products`), за да можете да въвеждате несъвместими промени (`/api/v2/products`) без да счупите съществуващите мобилни и уеб клиенти.

---

## 2. Трислойна Архитектура (Separation of Concerns)

Когато цялата логика е написана вътре в Express route handler-а, кодът става невъзможен за тестване, преизползване и поддръжка. Индустриалният стандарт разделя приложението на **четири ясно разграничени слоя**:

```text
[HTTP Request]
      │
      ▼
1. Routing Layer (routes/)          ──▶ Дефинира пътища, HTTP методи и закача Middlewares (Auth, Zod)
      │
      ▼
2. Controller Layer (controllers/)  ──▶ Работи с req/res: извлича данни, вика Service, връща HTTP отговор
      │
      ▼
3. Service Layer (services/)        ──▶ Чиста бизнес логика! Не знае нищо за Express, req, res или HTTP
      │
      ▼
4. Data Access Layer (models/repos) ──▶ Комуникира с базата данни (Prisma / Mongoose)
```

### Защо Service Layer не трябва да зависи от `req` и `res`?
* **Лесно Unit тестване:** Можете да тествате `orderService.calculateDiscount(...)` с чисти JavaScript обекти, без да симулирате (mock-вате) HTTP заявки.
* **Преизползваемост:** Същият Service метод може да се извика от REST Controller, от WebSocket събитие, от CLI скрипт или от фонов Cron Job.

---

## 3. Странициране (Pagination): Offset срещу Cursor-Based

Връщането на хиляди записи в един `GET` отговор натоварва паметта на сървъра, мрежата и браузъра. Съществуват два основни модела:

| Критерий | Offset-Based Pagination (`?page=2&limit=20`) | Cursor-Based Pagination (`?cursor=eyJpZ...&limit=20`) |
| :--- | :--- | :--- |
| **Механизъм** | Пропуска първите `(page - 1) * limit` записа (`SKIP` / `OFFSET`) | Използва уникален указател (напр. `createdAt` или `id` на последния елемент) |
| **Предимства** | Позволява директно скачане на конкретна страница (напр. страница 5 от 12) | **Постоянна скорост** дори при милиони записи; не пропуска и не дублира записи при добавяне на нови |
| **Недостатъци** | Бавно при големи офсети (`OFFSET 100000` кара базата да сканира 100 000 реда) | Не позволява директен скок до страница N (подходящо за Infinite Scroll / Feeds) |

---

## 4. OpenAPI / Swagger Документация

Един REST API е толкова полезен, колкото е добра документацията му. Стандартите **OpenAPI 3.1** и **Swagger UI** позволяват автоматично генериране на интерактивна документация директно от кода или JSDoc коментари, през която фронтенд екипът може да тества заявките в реално време.

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-06-01. Zod Validation, Security & Errors — Syntax](01-06-01-Syntax-Validation-Security-And-Error-Handling.md) | [➡️ Следваща: 01-07-01. REST API & Layered Architecture — Syntax](01-07-01-Syntax-RESTful-API-Design-And-Layered-Architecture.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
