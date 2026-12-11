[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-06-00. Forms, Validation & Frontend Security](03-06-00-Forms-Validation-And-Frontend-Security.md) | [➡️ Следваща: 03-07-00. Testing, Bundling & Core Web Vitals](03-07-00-Testing-Bundling-And-Core-Web-Vitals.md)

---

# ⚛️ 03-06-01. React Hook Form, Reactive Forms & Zod — Syntax

> **Резюме:** Готови производствени шаблони за изграждане на валидирани форми в **React** (`react-hook-form` + `zod` + `zodResolver`) и **Angular** (`ReactiveFormsModule` + `NonNullableFormBuilder`), както и рецепти за сигурна HTML санитизация с **`DOMPurify`** и глобален HTTP Interceptor за `credentials`.

---

## 1. React Hook Form + Zod (`zodResolver` и `z.infer`)

```tsx
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';

// 1. Декларативна Zod схема с кръстосана валидация (confirmPassword)
const registerSchema = z
  .object({
    email: z.string().trim().email('Моля, въведете валиден имейл'),
    password: z.string().min(8, 'Паролата трябва да е поне 8 символа'),
    confirmPassword: z.string(),
    age: z.coerce.number().int().min(18, 'Минималната възраст е 18 години'),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: 'Паролите не съвпадат',
    path: ['confirmPassword'], // Закача грешката директно към полето confirmPassword
  });

// 2. Автоматично извличане на TypeScript типа от схемата
type RegisterFormValues = z.infer<typeof registerSchema>;

export function RegisterForm() {
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
    mode: 'onTouched', // Валидира след първото напускане на полето (onBlur)
  });

  const onSubmit = async (values: RegisterFormValues) => {
    const res = await fetch('/api/v1/auth/register', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'include',
      body: JSON.stringify(values),
    });

    if (!res.ok) {
      const apiError = await res.json();
      // Закачане на сървърна грешка (напр. 409 Conflict) към конкретно поле
      setError('email', { message: apiError.message ?? 'Грешка при регистрация' });
    }
  };

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate>
      <div>
        <label htmlFor="email">Имейл</label>
        <input id="email" type="email" {...register('email')} />
        {errors.email && <span className="error">{errors.email.message}</span>}
      </div>

      <div>
        <label htmlFor="age">Възраст</label>
        <input id="age" type="number" {...register('age')} />
        {errors.age && <span className="error">{errors.age.message}</span>}
      </div>

      <div>
        <label htmlFor="password">Парола</label>
        <input id="password" type="password" {...register('password')} />
        {errors.password && <span className="error">{errors.password.message}</span>}
      </div>

      <div>
        <label htmlFor="confirmPassword">Потвърди парола</label>
        <input id="confirmPassword" type="password" {...register('confirmPassword')} />
        {errors.confirmPassword && (
          <span className="error">{errors.confirmPassword.message}</span>
        )}
      </div>

      <button type="submit" disabled={isSubmitting}>
        {isSubmitting ? 'Регистриране...' : 'Създай акаунт'}
      </button>
    </form>
  );
}
```

---

## 2. Angular Typed Reactive Forms (`NonNullableFormBuilder`)

```typescript
import { Component, inject } from '@angular/core';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
  AbstractControl,
  ValidationErrors,
} from '@angular/forms';

// Custom Cross-Field Validator
function passwordsMatchValidator(group: AbstractControl): ValidationErrors | null {
  const pass = group.get('password')?.value;
  const confirm = group.get('confirmPassword')?.value;
  return pass === confirm ? null : { passwordsMismatch: true };
}

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <form [formGroup]="form" (ngSubmit)="submit()">
      <input formControlName="email" type="email" placeholder="Имейл" />
      @if (form.controls.email.touched && form.controls.email.invalid) {
        <span class="error">Невалиден имейл адрес</span>
      }

      <input formControlName="password" type="password" placeholder="Парола" />
      <input formControlName="confirmPassword" type="password" placeholder="Потвърди парола" />

      @if (form.hasError('passwordsMismatch') && form.controls.confirmPassword.touched) {
        <span class="error">Паролите не съвпадат</span>
      }

      <button type="submit" [disabled]="form.invalid">Регистрация</button>
    </form>
  `,
})
export class RegisterComponent {
  private readonly fb = inject(NonNullableFormBuilder);

  // Строго типизирана форма (без null стойности при reset)
  form = this.fb.group(
    {
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: [passwordsMatchValidator] }
  );

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const rawValue = this.form.getRawValue();
    console.log('Form payload:', rawValue);
  }
}
```

---

## 3. Безопасно Рендериране на HTML (`DOMPurify`) и Safe URL Check

```tsx
import DOMPurify from 'dompurify';

// 1. Почиства зловредни <script>, onerror= и javascript: атрибути от Rich-Text HTML
export function SafeHtmlContent({ rawHtml }: { rawHtml: string }) {
  const cleanHtml = DOMPurify.sanitize(rawHtml, {
    ALLOWED_TAGS: ['b', 'i', 'em', 'strong', 'a', 'p', 'ul', 'li', 'code'],
    ALLOWED_ATTR: ['href', 'target', 'rel'],
  });

  return <div dangerouslySetInnerHTML={{ __html: cleanHtml }} />;
}

// 2. Валидация на потребителски URL преди поставяне в <a href="...">
export function isSafeExternalUrl(url: string): boolean {
  try {
    const parsed = new URL(url);
    return parsed.protocol === 'http:' || parsed.protocol === 'https:';
  } catch {
    return false;
  }
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-06-00. Forms, Validation & Frontend Security](03-06-00-Forms-Validation-And-Frontend-Security.md) | [➡️ Следваща: 03-07-00. Testing, Bundling & Core Web Vitals](03-07-00-Testing-Bundling-And-Core-Web-Vitals.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
