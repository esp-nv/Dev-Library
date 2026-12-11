[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 03-00. Forms, Controlled Inputs & Validation](03-00-Forms-And-Validation.md) | [➡️ Следваща: 04-00. React Hooks, Context API & Authentication](04-00-Hooks-Context-And-Authentication.md)

---

# ⚛️ 03-01. Forms, Controlled Inputs & Validation — Syntax

> **Резюме:** Готови шаблони за изграждане на **Controlled форми** с вградения `useState` (универсален `handleChange` за множество полета) и производствени форми с **React Hook Form + Zod** (включително кръстосана валидация, типизиране чрез `z.infer` и обработка на сървърни грешки).

---

## 1. Controlled Form с Единен `useState` Обект (Без Външни Библиотеки)

```tsx
import { useState, ChangeEvent, FormEvent } from 'react';

interface LoginFormState {
  email: string;
  password: string;
  rememberMe: boolean;
}

export function SimpleLoginForm({ onLogin }: { onLogin: (data: LoginFormState) => Promise<void> }) {
  const [values, setValues] = useState<LoginFormState>({
    email: '',
    password: '',
    rememberMe: false,
  });
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Универсален handler за text, email, password, select и checkbox полета
  const handleChange = (e: ChangeEvent<HTMLInputElement>) => {
    const { name, type, value, checked } = e.target;
    setValues((prev) => ({
      ...prev,
      [name]: type === 'checkbox' ? checked : value,
    }));
  };

  const handleSubmit = async (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault(); // Задължително спира презареждането на страницата!
    setError(null);

    if (!values.email.includes('@') || values.password.length < 6) {
      setError('Моля, въведете валиден имейл и парола (мин. 6 символа).');
      return;
    }

    try {
      setIsSubmitting(true);
      await onLogin(values);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Възникна грешка при вход.');
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} noValidate>
      {error && <p role="alert" className="form-error">{error}</p>}

      <div>
        <label htmlFor="email">Имейл</label>
        <input
          id="email"
          name="email"
          type="email"
          value={values.email}
          onChange={handleChange}
          required
        />
      </div>

      <div>
        <label htmlFor="password">Парола</label>
        <input
          id="password"
          name="password"
          type="password"
          value={values.password}
          onChange={handleChange}
          required
        />
      </div>

      <label>
        <input
          name="rememberMe"
          type="checkbox"
          checked={values.rememberMe}
          onChange={handleChange}
        />
        Запомни ме
      </label>

      <button type="submit" disabled={isSubmitting}>
        {isSubmitting ? 'Влизане...' : 'Вход'}
      </button>
    </form>
  );
}
```

---

## 2. React Hook Form + Zod (`zodResolver`, `.refine()` и Сървърни Грешки)

```tsx
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';

// 1. Декларативна схема за валидация
const createAccountSchema = z
  .object({
    username: z.string().trim().min(3, 'Потребителското име трябва да е поне 3 символа'),
    email: z.string().trim().email('Невалиден имейл адрес'),
    role: z.enum(['user', 'creator'], { message: 'Изберете валидна роля' }),
    password: z.string().min(8, 'Паролата трябва да съдържа поне 8 символа'),
    confirmPassword: z.string(),
  })
  .refine((data) => data.password === data.confirmPassword, {
    message: 'Паролите не съвпадат',
    path: ['confirmPassword'],
  });

// 2. Автоматично извличане на TypeScript типа
type CreateAccountInput = z.infer<typeof createAccountSchema>;

export function RegisterForm() {
  const {
    register,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<CreateAccountInput>({
    resolver: zodResolver(createAccountSchema),
    mode: 'onTouched', // Показва грешките след напускане на полето (onBlur)
    defaultValues: {
      username: '',
      email: '',
      role: 'user',
      password: '',
      confirmPassword: '',
    },
  });

  const onSubmit = async (data: CreateAccountInput) => {
    const response = await fetch('/api/v1/auth/register', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });

    if (!response.ok) {
      const problem = await response.json();
      // Закачане на сървърна грешка към конкретно поле
      setError('email', { message: problem.message ?? 'Този имейл вече е регистриран' });
      return;
    }

    reset(); // Изчиства формата до defaultValues при успех
  };

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate>
      <div>
        <label htmlFor="username">Потребителско име</label>
        <input id="username" {...register('username')} aria-invalid={!!errors.username} />
        {errors.username && <span className="error">{errors.username.message}</span>}
      </div>

      <div>
        <label htmlFor="email">Имейл</label>
        <input id="email" type="email" {...register('email')} aria-invalid={!!errors.email} />
        {errors.email && <span className="error">{errors.email.message}</span>}
      </div>

      <div>
        <label htmlFor="role">Роля</label>
        <select id="role" {...register('role')}>
          <option value="user">Потребител</option>
          <option value="creator">Създател на съдържание</option>
        </select>
        {errors.role && <span className="error">{errors.role.message}</span>}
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
        {isSubmitting ? 'Създаване...' : 'Регистрация'}
      </button>
    </form>
  );
}
```

---

## 3. Употреба на React Hook Form с `<Controller>` (за Custom UI и React Native)

Когато използвате компоненти, които не приемат стандартни DOM референции (например библиотеки като MUI, Ant Design или **`<TextInput>` в React Native**), използвайте `<Controller>`:

```tsx
import { Controller, Control } from 'react-hook-form';

interface ControlledFieldProps {
  control: Control<any>;
  name: string;
  placeholder: string;
}

export function CustomInputWrapper({ control, name, placeholder }: ControlledFieldProps) {
  return (
    <Controller
      control={control}
      name={name}
      render={({ field: { onChange, onBlur, value }, fieldState: { error } }) => (
        <div>
          <input
            value={value}
            onChange={onChange}
            onBlur={onBlur}
            placeholder={placeholder}
          />
          {error && <span className="error">{error.message}</span>}
        </div>
      )}
    />
  );
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 03-00. Forms, Controlled Inputs & Validation](03-00-Forms-And-Validation.md) | [➡️ Следваща: 04-00. React Hooks, Context API & Authentication](04-00-Hooks-Context-And-Authentication.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
