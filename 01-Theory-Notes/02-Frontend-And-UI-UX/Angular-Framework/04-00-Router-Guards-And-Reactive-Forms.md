[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 03-01. Services, DI & HttpClient — Syntax](03-01-Syntax-Services-DI-And-HttpClient.md) | [➡️ Следваща: 04-01. Angular Router, Route Guards & Reactive Forms — Syntax](04-01-Syntax-Router-Guards-And-Reactive-Forms.md)

---

# 🅰️ 04-00. Angular Router, Route Guards & Reactive Forms (Теория)

> **Резюме:** **Angular Router** управлява навигацията между страниците без презареждане чрез `<router-outlet />`, зарежда тежки секции мързеливо с `loadComponent` и защитава защитените екрани чрез функционални **Route Guards (`CanActivateFn`)**. За сложни форми с валидация Angular предлага **Reactive Forms** (`FormGroup`, `FormControl`, `Validators`), които държат модела и правилата за валидация в чист TypeScript код — аналогично на **FluentValidation** или **Data Annotations** в ASP.NET Core.

---

## 1. Навигация и Защита на Маршрути (Angular Router & Guards)

| Елемент | Какво прави | Аналог в ASP.NET Core / React / Vue |
| :--- | :--- | :--- |
| **`<router-outlet />`** | Контейнер в главния шаблон (`app.component.ts`), където се рендерира текущата страница | `@RenderBody()` (Razor) / `<RouterView />` (Vue) |
| **`routerLink="/products"`** | Директива върху `<a>` за мигновена SPA навигация (добавя активен клас с `routerLinkActive`) | `<RouterLink>` (Vue) / `<NavLink>` (React) |
| **`loadComponent: () => import(...)`** | **Lazy Loading:** Изтегля JavaScript кода на страницата чак когато потребителят отвори този URL | `defineAsyncComponent` (Vue) / `React.lazy` |
| **`withComponentInputBinding()`** | Автоматично подава URL параметрите (`/users/:id`) директно в **`input()` сигнал** на компонента! | `[FromRoute] int id` в ASP.NET Controller |
| **`CanActivateFn` (Route Guard)** | Функция, която проверява дали потребителят е логнат, преди да го пусне в защитена страница | `[Authorize]` атрибут в ASP.NET Core |

---

## 2. Template-Driven Forms срещу Reactive Forms

Angular поддържа два подхода за работа с форми:
1. **Template-Driven Forms (`[(ngModel)]`):** Подходящи за съвсем прости полета (напр. 1 поле за търсене), където логиката е в HTML шаблона.
2. **Reactive Forms (`FormGroup`, `FormControl`, `NonNullableFormBuilder`):** **Препоръчителният стандарт** за реални бизнес форми (регистрация, вход, създаване на поръчка), защото:
   * Всички полета и правила за валидация са дефинирани в TypeScript класа и са **100% строго типизирани**.
   * Лесно се пишат Unit тестове, без да се рендерира HTML.
   * Поддържат сложни динамични масиви от полета (`FormArray`) и асинхронни валидатори (напр. проверка в базата дали имейлът вече е зает).

---

## 3. Вградени Валидатори и Състояния на Полето (`Validators`)

Всяко поле (`FormControl`) автоматично следи своето състояние:
* **`valid` / `invalid`:** Дали стойността отговаря на всички правила (`Validators.required`, `Validators.email`, `Validators.minLength(6)`).
* **`touched` / `untouched`:** Дали потребителят вече е кликнал в полето и е излязъл от него (`blur`). *Добра практика: показвайте червените съобщения за грешка само когато полето е едновременно `invalid && touched`, за да не стряскате потребителя още преди да е започнал да пише!*
* **`dirty` / `pristine`:** Дали потребителят е променил началната стойност на полето.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 03-01. Services, DI & HttpClient — Syntax](03-01-Syntax-Services-DI-And-HttpClient.md) | [➡️ Следваща: 04-01. Angular Router, Route Guards & Reactive Forms — Syntax](04-01-Syntax-Router-Guards-And-Reactive-Forms.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
