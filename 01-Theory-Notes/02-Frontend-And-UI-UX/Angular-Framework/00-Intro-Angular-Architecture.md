[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [➡️ Следваща: 01-00. Standalone Components & Templates](01-00-Standalone-Components-And-Templates.md)

---

# 🅰️ 00-Intro. Modern Angular Architecture & ASP.NET Core Паралели

> **Резюме:** **Angular** е цялостна, „batteries-included“ (всичко включено) фронтенд платформа, разработена от Google и изградена изцяло върху **TypeScript**. За разлика от React (който е само UI библиотека), Angular включва вграден Router, Dependency Injection контейнер, HTTP клиент, мощни форми и CLI генератор. Модерният Angular премахна старите тежки `NgModules` в полза на **Standalone Components** и въведе **Signals** за прецизна реактивност.

---

## 1. Защо Angular е Толкова Близък до ASP.NET Core / C#?

Ако идвате от света на **.NET и C#**, архитектурата на Angular ще ви се стори учудващо позната:

| Концепция в Angular | Еквивалент в ASP.NET Core / C# | Какво прави на практика |
| :--- | :--- | :--- |
| **`@Component({ ... })` декоратор** | **`[ApiController]` / `[Route]` атрибут** | Добавя метаданни към TypeScript клас, описващи HTML шаблона и стиловете му |
| **`@Injectable({ providedIn: 'root' })`** | **`builder.Services.AddSingleton<T>()`** | Регистрира сервиз в глобалния Dependency Injection контейнер |
| **`private api = inject(ProductService)`** | **Constructor Injection `(IProductService api)`** | Инжектира готов екземпляр от сервиза директно в компонента |
| **`@if (...)` / `@for (...; track ...)`** | **`@if (...)` / `@foreach (...)` в Razor** | Вградени контролни конструкции директно в HTML шаблона |
| **Pipes (`{{ price \| currency:'EUR' }}`)** | **String.Format / Value Converters** | Форматират данни за показване в шаблона, без да променят оригинала |
| **Route Guards (`CanActivateFn`)** | **`[Authorize]` атрибут / Policy** | Проверяват дали потребителят има права да отвори даден URL маршрут |
| **HTTP Interceptors** | **ASP.NET Middleware / `DelegatingHandler`** | Автоматично добавят JWT `Authorization` хедър към всяка изходяща API заявка |

---

## 2. Еволюцията: Защо Учим „Модерен Angular“?

Ако попаднете на по-стари курсове по Angular (версии 2–15), ще видите сложни файлове `app.module.ts`, структурни директиви `*ngIf` / `*ngFor` и тежко разчитане на `Zone.js` и RxJS за всяка дребна променлива.

**Съвременният Angular (v17 – v21+) е много по-чист и лесен за начинаещи:**
1. **Standalone Components по подразбиране:** Няма `NgModules`! Всеки компонент е самостоятелен и сам декларира в масива `imports: [...]` точно кои други компоненти или директиви използва.
2. **Вграден Control Flow (`@if`, `@for`, `@switch`):** Нов, четим синтаксис в HTML шаблоните (без нужда да импортирате `CommonModule`), който е до 90% по-бърз при рендериране на списъци.
3. **Angular Signals (`signal()`, `computed()`, `effect()`):** Модерна реактивност (подобна на Vue `ref` и SolidJS), при която Angular знае **точно кой конкретен HTML възел** зависи от дадена стойност, без да проверява цялото дърво на приложението.

---

## 3. Структура на Един Модерен Angular Проект

Когато създадете проект с официалния инструмент **`ng new my-angular-app`**, получавате ясно организирана архитектура:

```text
my-angular-app/
├── src/
│   ├── app/
│   │   ├── components/          # Преизползваеми UI компоненти (бутони, карти)
│   │   ├── pages/ (или features/)# Страници, свързани с конкретни URL маршрути
│   │   ├── services/            # Бизнес логика и HTTP заявки към API (DI Services)
│   │   ├── models/              # TypeScript интерфейси и DTO модели
│   │   ├── app.component.ts     # Главният (Root) компонент на приложението
│   │   ├── app.routes.ts        # Дефиниция на всички URL маршрути
│   │   └── app.config.ts        # Глобална конфигурация (Router, HttpClient, Providers)
│   ├── index.html               # Единствената HTML страница, съдържаща <app-root>
│   ├── main.ts                  # Входната точка (аналог на Program.cs в .NET!)
│   └── styles.css               # Глобални стилове
├── angular.json                 # Конфигурация на Angular CLI и компилатора
└── package.json
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [➡️ Следваща: 01-00. Standalone Components & Templates](01-00-Standalone-Components-And-Templates.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
