[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 05-00. Unit & Component Testing (Jest & Vitest)](05-00-React-Testing-Architecture.md) | [➡️ Следваща: 06-00. React Native Core, Flexbox Layout & Navigation](06-00-React-Native-Core-And-Navigation.md)

---

# ⚛️ 05-01. Unit & Component Testing — Syntax

> **Резюме:** Готови тестови шаблони по модела **AAA (Arrange – Act – Assert)** с **Vitest / Jest** и **React Testing Library**: тестване на компоненти с потребителски взаимодействия (`userEvent`), валидация и изпращане на форми, асинхронно зареждане на данни (`findByRole` + MSW) и изолирано тестване на Custom Hooks (`renderHook`).

---

## 1. Тестване на Компонент и Потребителско Взаимодействие (`Counter.test.tsx`)

```tsx
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, it, expect } from 'vitest'; // В Jest не се импортират (глобални са)
import { Counter } from './Counter';

describe('Counter Component', () => {
  it('увеличава стойността при клик и нулира при натискане на Reset', async () => {
    // 1. Arrange: Инициализиране на userEvent и рендериране на компонента
    const user = userEvent.setup();
    render(<Counter initialValue={0} />);

    const incrementBtn = screen.getByRole('button', { name: /увеличи/i });
    const resetBtn = screen.getByRole('button', { name: /нулирай/i });

    expect(screen.getByText(/брояч: 0/i)).toBeInTheDocument();

    // 2. Act: Симулиране на реални потребителски кликове
    await user.click(incrementBtn);
    await user.click(incrementBtn);

    // 3. Assert: Проверка на обновения UI
    expect(screen.getByText(/брояч: 2/i)).toBeInTheDocument();

    await user.click(resetBtn);
    expect(screen.getByText(/брояч: 0/i)).toBeInTheDocument();
  });
});
```

---

## 2. Тестване на Форма: Валидация и Извикване на Callback (`LoginForm.test.tsx`)

```tsx
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, it, expect, vi } from 'vitest'; // В Jest използвайте jest.fn() вместо vi.fn()
import { SimpleLoginForm } from './SimpleLoginForm';

describe('SimpleLoginForm', () => {
  it('показва съобщение за грешка при невалидни данни и не изпраща заявка', async () => {
    const user = userEvent.setup();
    const mockOnLogin = vi.fn();
    render(<SimpleLoginForm onLogin={mockOnLogin} />);

    await user.type(screen.getByLabelText(/имейл/i), 'invalid-email');
    await user.type(screen.getByLabelText(/парола/i), '123');
    await user.click(screen.getByRole('button', { name: /вход/i }));

    // Проверка на съобщението за грешка (role="alert")
    expect(screen.getByRole('alert')).toHaveTextContent(/валиден имейл и парола/i);
    expect(mockOnLogin).not.toHaveBeenCalled();
  });

  it('извиква onLogin с въведените данни при валидна форма', async () => {
    const user = userEvent.setup();
    const mockOnLogin = vi.fn().mockResolvedValue(undefined);
    render(<SimpleLoginForm onLogin={mockOnLogin} />);

    await user.type(screen.getByLabelText(/имейл/i), 'ivan@example.com');
    await user.type(screen.getByLabelText(/парола/i), 'Secret123!');
    await user.click(screen.getByRole('checkbox', { name: /запомни ме/i }));
    await user.click(screen.getByRole('button', { name: /вход/i }));

    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(mockOnLogin).toHaveBeenCalledTimes(1);
    expect(mockOnLogin).toHaveBeenCalledWith({
      email: 'ivan@example.com',
      password: 'Secret123!',
      rememberMe: true,
    });
  });
});
```

---

## 3. Тестване на Асинхронни API Заявки с MSW (`UserList.test.tsx`)

```tsx
import { render, screen } from '@testing-library/react';
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { beforeAll, afterEach, afterAll, describe, it, expect } from 'vitest';
import { UserList } from './UserList';

// 1. Конфигуриране на мок сървър за тестовете
const server = setupServer(
  http.get('/api/v1/users', () => {
    return HttpResponse.json([
      { id: '1', name: 'Елена Петрова' },
      { id: '2', name: 'Георги Димитров' },
    ]);
  })
);

beforeAll(() => server.listen());
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

describe('UserList Async Fetching', () => {
  it('показва индикатор за зареждане и след това рендерира списъка с потребители', async () => {
    render(<UserList />);

    // Първоначално се вижда текстът за зареждане
    expect(screen.getByText(/зареждане/i)).toBeInTheDocument();

    // Изчакваме асинхронно появата на елементите след HTTP отговора
    expect(await screen.findByText('Елена Петрова')).toBeInTheDocument();
    expect(screen.getByText('Георги Димитров')).toBeInTheDocument();
    expect(screen.queryByText(/зареждане/i)).not.toBeInTheDocument();
  });

  it('показва съобщение за грешка при срив на сървъра (500)', async () => {
    // Презаписваме handler-а само за този конкретен тест
    server.use(
      http.get('/api/v1/users', () => {
        return new HttpResponse(null, { status: 500 });
      })
    );

    render(<UserList />);

    expect(await screen.findByRole('alert')).toHaveTextContent(/грешка/i);
  });
});
```

---

## 4. Изолирано Тестване на Custom Hook (`useDebounce.test.ts`)

```tsx
import { renderHook, act } from '@testing-library/react';
import { describe, it, expect, vi } from 'vitest';
import { useDebounce } from './useDebounce';

describe('useDebounce Hook', () => {
  it('обновява стойността едва след изтичане на зададеното закъснение', () => {
    vi.useFakeTimers(); // В Jest: jest.useFakeTimers()

    const { result, rerender } = renderHook(
      ({ value, delay }) => useDebounce(value, delay),
      { initialProps: { value: 're', delay: 300 } }
    );

    expect(result.current).toBe('re');

    // Потребителят продължава да пише преди да са минали 300ms
    rerender({ value: 'react', delay: 300 });
    expect(result.current).toBe('re'); // Все още пази старата стойност

    // Превъртаме времето с 300ms напред вътре в act()
    act(() => {
      vi.advanceTimersByTime(300);
    });

    expect(result.current).toBe('react');
    vi.useRealTimers();
  });
});
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 05-00. Unit & Component Testing (Jest & Vitest)](05-00-React-Testing-Architecture.md) | [➡️ Следваща: 06-00. React Native Core, Flexbox Layout & Navigation](06-00-React-Native-Core-And-Navigation.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
