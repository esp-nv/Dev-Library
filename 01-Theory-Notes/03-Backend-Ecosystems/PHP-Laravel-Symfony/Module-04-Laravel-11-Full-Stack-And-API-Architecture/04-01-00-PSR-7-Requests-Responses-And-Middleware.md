[⬅️ Предишна](04-00-Intro-To-HTTP-APIs-And-Validation.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-01-01-PSR-7-Requests-Responses-And-Middleware-CheatSheet.md)

---

# 🐘 04-01-00. PSR-7 Requests, Responses & PSR-15 Middleware — Теория & Капани

**Резюме:** Как работят неизменяемите (`immutable`) HTTP съобщения по **PSR-7** (`ServerRequestInterface`, `ResponseInterface`, `StreamInterface`), как се подрежда конвейерът от **PSR-15** middleware компоненти (`MiddlewareInterface` + `RequestHandlerInterface`) и кои са най-честите бъгове с `with*()` методите, тялото на заявката и споделеното състояние при дългоживеещи PHP процеси.

---

## 1. Моделът на PSR-7 и PSR-15 конвейера

**PSR-7** дефинира HTTP заявките и отговорите като стойностни обекти (value objects), чиито `with*()` методи връщат **ново копие**, без да променят оригинала. **PSR-15** надгражда с модел тип „лук“ (onion pipeline):

```text
Request ─► ErrorHandlerMiddleware (най-външен: хваща \Throwable)
                │
                ▼
           RequestIdMiddleware (чете/генерира X-Request-Id, добавя атрибут)
                │
                ▼
           Auth / RateLimit Middleware (може да върне 401/429 рано)
                │
                ▼
           Controller / Final RequestHandlerInterface
                │
Response ◄──────┴─ Обратно през всеки middleware (добавя X-Request-Id хедър)
```

Редът на регистрация е критичен: **`ErrorHandlerMiddleware` винаги стои най-отвън**, за да улови изключенията от всички вътрешни middleware-и и контролера, а **`RequestIdMiddleware`** стои непосредствено до него, за да може и отговорите за грешки да носят същия корелационен `X-Request-Id`.

---

## 2. Ключови правила при работа с `ServerRequestInterface` и `ResponseInterface`

| Операция | Правилен подход | Защо има значение |
| :--- | :--- | :--- |
| **Промяна на хедър или статус** | `$response = $response->withHeader('X-Request-Id', $id);` | Оригиналният обект не се мутира; пропуснато презаписване губи промяната |
| **Предаване на метаданни надолу** | `$request = $request->withAttribute('request_id', $id);` | Не смесвайте вътрешни стойности с HTTP хедъри от клиента |
| **Четене на тялото (`getBody()`)** | `(string) $request->getBody()` или `rewind()` преди повторно четене | `StreamInterface` е поток с курсор; второ `getContents()` връща `''` |
| **Създаване на отговор в middleware** | През **PSR-17** (`ResponseFactoryInterface` и `StreamFactoryInterface`) | Не обвързва middleware-а с конкретна библиотека (`nyholm/psr7`, `guzzlehttp/psr7`) |

---

## 3. Чести капани в продукция

* **Игнорирана върната стойност от `withHeader()` / `withStatus()`:** Класически бъг е извикването `$response->withStatus(201); return $response;` — клиентът получава `200`, защото новото копие е изхвърлено.
* **Доверяване на произволен клиентски `X-Request-Id`:** Приемането на неограничен низ позволява log injection (`\r\n`) или огромни хедъри. Валидирайте входния `X-Request-Id` по строг шаблон (напр. `/^[A-Za-z0-9._-]{8,64}$/`), а при липса или невалидност генерирайте нов идентификатор (`bin2hex(random_bytes(16))`).
* **Съхраняване на данни от заявката в свойства на middleware обекта:** При **FrankenPHP**, **RoadRunner** или **Swoole** един и същ middleware екземпляр обслужва хиляди заявки. Всяко състояние за текущата заявка се пази единствено в локални променливи или в `$request->withAttribute(...)`.

---

[⬅️ Предишна](04-00-Intro-To-HTTP-APIs-And-Validation.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](04-01-01-PSR-7-Requests-Responses-And-Middleware-CheatSheet.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
