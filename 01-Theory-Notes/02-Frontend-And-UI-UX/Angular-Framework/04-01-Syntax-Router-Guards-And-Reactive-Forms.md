[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 04-00. Angular Router, Route Guards & Reactive Forms](04-00-Router-Guards-And-Reactive-Forms.md) | [➡️ Следваща: 96. Performance, Zoneless Change Detection & @defer Blocks](96-Performance-And-Zoneless-Optimization.md)

---

# 🅰️ 04-01. Angular Router, Route Guards & Reactive Forms — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: конфигуриране на **Маршрути с Lazy Loading (`app.routes.ts`)**, създаване на функционален **Auth Guard (`CanActivateFn`)**, четене на `:id` от URL директно чрез **`input()` сигнал**, и изграждане на типизирана **Reactive Form** с валидация в реално време.

---

## 1. Дефиниране на Маршрути и Защита с Route Guard (`app.routes.ts` & `auth.guard.ts`)

```ts
// ============================================================================
// Файл 1: src/app/guards/auth.guard.ts
// Защитава маршрутите (аналог на [Authorize] в ASP.NET Core)
// ============================================================================
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

export const authGuard: CanActivateFn = () => {
  // Във функционалните Guards използваме inject(), за да достъпим Router и сервизи
  const router = inject(Router);
  const hasToken = Boolean(localStorage.getItem('access_token'));

  if (hasToken) {
    // Потребителят е влязъл в профила си — разрешаваме достъп до страницата
    return true;
  }

  // Ако няма токен, връщаме UrlTree за пренасочване към /login
  return router.createUrlTree(['/login']);
};
```

```ts
// ============================================================================
// Файл 2: src/app/app.routes.ts
// Таблица с всички URL маршрути в приложението
// ============================================================================
import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';

export const routes: Routes = [
  {
    path: '',
    // Lazy Loading: компонентът се изтегля едва при посещение на началната страница
    loadComponent: () =>
      import('./pages/home-page.component').then((m) => m.HomePageComponent),
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./pages/login-page.component').then((m) => m.LoginPageComponent),
  },
  {
    // Динамичен параметър :id в URL адреса (напр. /products/42)
    path: 'products/:id',
    loadComponent: () =>
      import('./pages/product-details.component').then(
        (m) => m.ProductDetailsComponent
      ),
  },
  {
    path: 'dashboard',
    // Защитаваме страницата чрез нашия authGuard
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/dashboard-page.component').then(
        (m) => m.DashboardPageComponent
      ),
  },
  {
    // Wildcard маршрут за несъществуващи адреси (404) — винаги стои последен!
    path: '**',
    redirectTo: '',
  },
];
```

> **Бонус съвет (`app.config.ts`):** Ако в `app.config.ts` напишете `provideRouter(routes, withComponentInputBinding())`, в `ProductDetailsComponent` можете да прочетете `:id` от URL просто като напишете `id = input.required<string>();`!

---

## 2. Типизирана Reactive Form с Валидация (`src/app/pages/login-page.component.ts`)

```ts
// ============================================================================
// Файл: src/app/pages/login-page.component.ts
// Форма за вход с NonNullableFormBuilder, Validators и съобщения за грешка
// ============================================================================
import { Component, inject, signal } from '@angular/core';
import { ReactiveFormsModule, NonNullableFormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';

@Component({
  selector: 'app-login-page',
  // ЗАДЪЛЖИТЕЛНО импортираме ReactiveFormsModule за [formGroup] и formControlName
  imports: [ReactiveFormsModule],
  template: `
    <section class="login-box">
      <h2>Вход в системата</h2>

      <!-- Свързваме <form> с нашия TypeScript обект loginForm чрез [formGroup] -->
      <form [formGroup]="loginForm" (ngSubmit)="onSubmit()">
        <!-- ПОЛЕ 1: Имейл -->
        <div class="field">
          <label for="email">Имейл адрес</label>
          <!-- formControlName свързва input-а със свойството 'email' в loginForm -->
          <input id="email" type="email" formControlName="email" placeholder="name@example.com" />

          <!-- Показваме грешка само ако полето е невалидно И потребителят го е докоснал -->
          @if (loginForm.controls.email.invalid && loginForm.controls.email.touched) {
            <small class="error-text">
              @if (loginForm.controls.email.hasError('required')) {
                Имейлът е задължителен.
              } @else if (loginForm.controls.email.hasError('email')) {
                Моля, въведете валиден имейл адрес.
              }
            </small>
          }
        </div>

        <!-- ПОЛЕ 2: Парола -->
        <div class="field">
          <label for="password">Парола</label>
          <input id="password" type="password" formControlName="password" />

          @if (loginForm.controls.password.invalid && loginForm.controls.password.touched) {
            <small class="error-text">
              Паролата трябва да съдържа поне 6 символа.
            </small>
          }
        </div>

        <!-- Бутонът е неактивен, докато формата не стане напълно валидна -->
        <button type="submit" [disabled]="loginForm.invalid || isSubmitting()">
          {{ isSubmitting() ? 'Влизане...' : 'Вход' }}
        </button>
      </form>
    </section>
  `,
  styles: `
    .login-box { max-width: 400px; margin: 40px auto; font-family: system-ui, sans-serif; }
    .field { display: flex; flex-direction: column; gap: 6px; margin-bottom: 16px; }
    input { padding: 10px; border: 1px solid #cbd5e1; border-radius: 6px; }
    /* Angular автоматично добавя класове ng-invalid и ng-touched върху невалидните полета! */
    input.ng-invalid.ng-touched { border-color: #dc2626; }
    .error-text { color: #dc2626; font-size: 13px; }
    button { width: 100%; padding: 10px; background: #2563eb; color: white; border: none; border-radius: 6px; cursor: pointer; }
    button:disabled { background: #94a3b8; cursor: not-allowed; }
  `,
})
export class LoginPageComponent {
  // NonNullableFormBuilder гарантира, че при .reset() полетата се връщат към '' вместо null
  private fb = inject(NonNullableFormBuilder);
  private router = inject(Router);

  isSubmitting = signal(false);

  // Дефинираме модела на формата и правилата за валидация в TypeScript
  loginForm = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
  });

  onSubmit(): void {
    // Допълнителна защита при изпращане с Enter
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);

    // getRawValue() връща строго типизиран обект { email: string; password: string }
    const credentials = this.loginForm.getRawValue();
    console.log('Изпращане към API:', credentials);

    // Симулираме успешен вход и пренасочваме към защитената страница /dashboard
    localStorage.setItem('access_token', 'demo-jwt-token');
    this.isSubmitting.set(false);
    this.router.navigate(['/dashboard']);
  }
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 04-00. Angular Router, Route Guards & Reactive Forms](04-00-Router-Guards-And-Reactive-Forms.md) | [➡️ Следваща: 96. Performance, Zoneless Change Detection & @defer Blocks](96-Performance-And-Zoneless-Optimization.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
