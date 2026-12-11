[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 96. Performance, Zoneless Change Detection & @defer Blocks](96-Performance-And-Zoneless-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 📋 97. Modern Angular Cheat Sheet (Standalone & Signals)

> **Резюме:** Бърз ежедневен справочник с **Angular CLI** командите, шаблонния синтаксис за свързване и контрол на потока, **Signals API**, **Dependency Injection**, **Router** и **Reactive Forms**.

---

## 1. Angular CLI Команди (Генериране и Стартиране)

* **Създаване на нов проект:** `ng new my-app`
* **Стартиране на локален сървър за разработка:** `ng serve` *(или `npm start`)*
* **Генериране на Standalone Component:** `ng generate component components/user-card` *(съкратено: `ng g c components/user-card`)*
* **Генериране на Service:** `ng generate service services/auth` *(съкратено: `ng g s services/auth`)*
* **Генериране на Functional Guard:** `ng generate guard guards/auth` *(съкратено: `ng g g guards/auth`)*
* **Компилиране за Production:** `ng build`

---

## 2. Шаблонен Синтаксис & Control Flow

* **Текстова интерполация:** `{{ userName }}`
* **Property Binding (Компонент $\rightarrow$ HTML):** `[disabled]="isBusy"`, `[src]="avatarUrl"`, `[class.active]="isSelected"`
* **Event Binding (HTML $\rightarrow$ Компонент):** `(click)="onSave()"`, `(keyup.enter)="onSearch()"`
* **Two-Way Binding:** `[(ngModel)]="searchText"` *(изисква `FormsModule` в `imports`)*
* **Условие:** `@if (isLoggedIn) { ... } @else { ... }`
* **Цикъл със задължителен `track`:** `@for (item of items; track item.id) { ... } @empty { <p>Празно</p> }`
* **Избор от случаи:** `@switch (role) { @case ('admin') { ... } @default { ... } }`
* **Pipes за форматиране:** `{{ total | currency:'EUR' }}`, `{{ createdAt | date:'dd.MM.yyyy' }}`

---

## 3. Signals & Комуникация Между Компоненти

* **Създаване на сигнал:** `count = signal<number>(0)`
* **Четене на сигнал (в TS и HTML):** `count()`
* **Задаване / Обновяване на стойност:** `this.count.set(10)` / `this.count.update(n => n + 1)`
* **Кеширан изчислен сигнал:** `double = computed(() => this.count() * 2)`
* **Страничен ефект при промяна:** `effect(() => console.log(this.count()))`
* **Входен параметър (Props):** `title = input.required<string>()` / `size = input<'sm' | 'lg'>('sm')`
* **Изходящо събитие (Emit):** `deleted = output<number>()` $\rightarrow$ `this.deleted.emit(id)`
* **Двупосочен модел сигнал:** `value = model<string>('')`

---

## 4. Dependency Injection, Router & Reactive Forms

* **Регистрация на Singleton Service:** `@Injectable({ providedIn: 'root' })`
* **Инжектиране на зависимост:** `private auth = inject(AuthService);`
* **Контейнер за страници в `app.component.ts`:** `<router-outlet />`
* **Навигационен линк:** `<a routerLink="/dashboard" routerLinkActive="active">Табло</a>`
* **Програмна навигация:** `this.router.navigate(['/products', productId])`
* **Създаване на Reactive Form:** `form = inject(NonNullableFormBuilder).group({ email: ['', [Validators.required, Validators.email]] })`

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 96. Performance, Zoneless Change Detection & @defer Blocks](96-Performance-And-Zoneless-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
