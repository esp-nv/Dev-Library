[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 97. Modern Angular Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

---

# 🛠️ 98. Common Errors, Edge Cases & Fixes (Angular)

> **Резюме:** Най-честите грешки при разработка с **модерен Angular**, точното им обяснение и готови решения.

---

## 1. Забравени Кръгли Скоби `()` при Четене на Signal в Шаблона

* **Причина:** В HTML шаблона пишете `{{ count }}` или `@if (isLoading)` вместо `{{ count() }}` и `@if (isLoading())`. Без скоби подавате самата функция-обвивка (която винаги е `truthy` обект!), а не стойността вътре.
* **Решение:** Винаги извиквайте сигналите като функции с **`()`**:
```html
<!-- ГРЕШНО: isLoading е функция и винаги се оценява като true! -->
@if (isLoading) { <p>Зареждане...</p> }

<!-- ПРАВИЛНО: Четем текущата булева стойност чрез () -->
@if (isLoading()) { <p>Зареждане...</p> }
```

---

## 2. `NG8002: Can't bind to 'ngModel' / 'formGroup' since it isn't a known property`

* **Причина:** В Standalone компонентите нищо не се зарежда глобално без изричен импорт. Ако използвате `[(ngModel)]` или `[formGroup]`, но не сте добавили съответния модул в масива `imports` на `@Component`, компилаторът хвърля тази грешка.
* **Решение:** Добавете нужния модул или директива в декоратора `@Component`:
  * За `[(ngModel)]` $\rightarrow$ `imports: [FormsModule]`
  * За `[formGroup]` $\rightarrow$ `imports: [ReactiveFormsModule]`
  * За `routerLink` $\rightarrow$ `imports: [RouterLink, RouterLinkActive]`

---

## 3. Забравен `.subscribe()` при Заявка с `HttpClient`

* **Причина:** Написали сте `this.http.post('/api/orders', data);` и се чудите защо в Network таба на браузъра изобщо не се изпраща заявка към бекенда! В Angular **`Observable` потоците са мързеливи (Cold)** — заявката се изпълнява чак при извикване на `.subscribe()` или `firstValueFrom()`.
* **Решение:** Винаги завършвайте HTTP заявката със `.subscribe(...)` (или я превърнете в Promise с `await firstValueFrom(...)`).

---

## 4. `NullInjectorError: No provider for HttpClient!`

* **Причина:** Инжектирали сте `HttpClient` в сервиз, но сте забравили да го активирате в `src/app/app.config.ts`.
* **Решение:** Добавете **`provideHttpClient()`** в масива `providers` на `app.config.ts`.

---

## 5. `NG0203: inject() must be called from an injection context`

* **Причина:** Извикали сте `inject(MyService)` вътре в обикновен метод като `ngOnInit()` или `onClick()`, вместо при инициализацията на поле в класа или в `constructor()`.
* **Решение:** Винаги декларирайте `private myService = inject(MyService);` директно като свойство на класа (или вътре в `constructor()`).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 97. Modern Angular Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
