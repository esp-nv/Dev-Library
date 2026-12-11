[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 02-01. Angular Signals & Component Communication — Syntax](02-01-Syntax-Signals-And-Component-Communication.md) | [➡️ Следваща: 03-01. Services, DI & HttpClient — Syntax](03-01-Syntax-Services-DI-And-HttpClient.md)

---

# 🅰️ 03-00. Services, Dependency Injection (`inject()`), `HttpClient` & RxJS Основи (Теория)

> **Резюме:** В добре структурираните Angular приложения компонентите отговарят **само за визуализацията (UI)**, докато бизнес логиката, споделеното състояние и HTTP заявките към бекенда (напр. ASP.NET Core Web API) се изнасят в **Services (`@Injectable`)**. Angular разполага с вграден **Dependency Injection (DI)** контейнер, който работи по абсолютно същия архитектурен принцип като `IServiceCollection` в .NET.

---

## 1. Как Работи Dependency Injection в Angular?

| Стъпка | В Angular | В ASP.NET Core (C#) | Какво се случва |
| :--- | :--- | :--- | :--- |
| **1. Създаване на сервиз** | Клас с декоратор `@Injectable({ providedIn: 'root' })` | Клас `ProductService : IProductService` | Описвате бизнес логиката и API методите в отделен клас |
| **2. Регистрация в DI** | `providedIn: 'root'` (регистрира се автоматично като Singleton) | `builder.Services.AddSingleton<IProductService, ProductService>()` | DI контейнерът знае как да създаде и кешира инстанцията |
| **3. Инжектиране в клас** | `private productService = inject(ProductService);` | `public MyController(IProductService productService)` | Получавате готовата инстанция без да пишете `new ProductService()` |

> **Защо `inject()` е по-добър от стария конструктор?** Модерната функция **`inject(MyService)`** позволява да инжектирате зависимости не само в класове на компоненти и сервизи, но и в обикновени функции (например Route Guards и HTTP Interceptors) с по-чист синтаксис и по-добра TypeScript типизация.

---

## 2. `HttpClient` и Основи на RxJS (`Observable` срещу `Promise`)

Вграденият **`HttpClient`** на Angular не връща стандартни JavaScript `Promise` обекти, а **RxJS `Observable`** потоци (Streams).

### Защо Angular използва `Observable` за HTTP заявки?
1. **Мързеливо изпълнение (Lazy):** Една HTTP заявка от `HttpClient` **не се изпраща по мрежата**, докато някой не се абонира за нея (`.subscribe(...)`) или не я преобразува в Signal (`toSignal(...)`) или `Promise` (`firstValueFrom(...)`).
2. **Възможност за отмяна (Cancellation):** Ако потребителят напусне страницата преди бавна заявка да е завършила, `Observable` потокът може да бъде прекратен чисто.
3. **Мощни оператори (`pipe`):** Чрез `.pipe(catchError(...), map(...), retry(2))` можете декларативно да трансформирате данните или да прихванете HTTP грешки (401, 404, 500) на едно място.

> **Най-лесният мост към Signals (`toSignal()`):** В модерния Angular можете да превърнете всеки `Observable` от `HttpClient` директно в реактивен Signal с помощната функция **`toSignal(observable$, { initialValue: [] })`** (от `@angular/core/rxjs-interop`). Така Angular автоматично управлява абонамента (`subscribe` и `unsubscribe`) вместо вас!

---

## 3. HTTP Interceptors — Аналог на ASP.NET Middleware за Изходящи Заявки

**HTTP Interceptor** е функция, която прехваща **всяка изходяща HTTP заявка** от приложението, преди тя да напусне браузъра. Най-често се използва за автоматично прикачване на JWT `Authorization: Bearer <token>` заглавка и централизирано логване на грешки (401 Unauthorized).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 02-01. Angular Signals & Component Communication — Syntax](02-01-Syntax-Signals-And-Component-Communication.md) | [➡️ Следваща: 03-01. Services, DI & HttpClient — Syntax](03-01-Syntax-Services-DI-And-HttpClient.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
