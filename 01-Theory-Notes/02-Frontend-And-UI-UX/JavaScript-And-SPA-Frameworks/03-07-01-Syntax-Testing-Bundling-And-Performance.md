[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-07-00. Testing, Bundling & Core Web Vitals](03-07-00-Testing-Bundling-And-Core-Web-Vitals.md) | [➡️ Следваща: 03-96. Performance & Rendering Optimization](03-96-Performance-And-Rendering-Optimization.md)

---

# ⚛️ 03-07-01. Vitest, Testing Library & Performance — Syntax

> **Резюме:** Практически шаблони за писане на компонентни тестове с **Vitest**, **React Testing Library** и **`@testing-library/user-event`**, мокване на HTTP заявки с **MSW**, компонентно разделяне на кода с **`React.lazy` + `<Suspense>`** и оптимизация на изображения и дълги списъци.

---

## 1. Компонентен Тест с Vitest & React Testing Library

```tsx
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, it, expect, vi } from 'vitest';
import { LoginForm } from './LoginForm';

describe('LoginForm', () => {
  it('показва валидационна грешка при празен имейл и не изпраща формата', async () => {
    const user = userEvent.setup();
    const handleSuccess = vi.fn();

    render(<LoginForm onSuccess={handleSuccess} />);

    // Симулираме реален потребителски клик върху бутона
    const submitBtn = screen.getByRole('button', { name: /вход/i });
    await user.click(submitBtn);

    // Проверяваме видимия резултат на екрана
    expect(await screen.findByText(/невалиден имейл/i)).toBeInTheDocument();
    expect(handleSuccess).not.toHaveBeenCalled();
  });

  it('изпраща коректните данни при валидно попълване', async () => {
    const user = userEvent.setup();
    const handleSuccess = vi.fn();

    render(<LoginForm onSuccess={handleSuccess} />);

    await user.type(screen.getByLabelText(/имейл/i), 'ivan@example.com');
    await user.type(screen.getByLabelText(/парола/i), 'SecretPass123');
    await user.click(screen.getByRole('button', { name: /вход/i }));

    expect(handleSuccess).toHaveBeenCalledTimes(1);
    expect(handleSuccess).toHaveBeenCalledWith({
      email: 'ivan@example.com',
      password: 'SecretPass123',
    });
  });
});
```

---

## 2. Мрежово Мокване с MSW (Mock Service Worker)

```typescript
import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { beforeAll, afterEach, afterAll } from 'vitest';

export const handlers = [
  http.get('/api/v1/products', () => {
    return HttpResponse.json([
      { id: '1', title: 'Механична клавиатура', price: 180 },
      { id: '2', title: 'Безжична мишка', price: 95 },
    ]);
  }),
];

export const server = setupServer(...handlers);

// В setupTests.ts:
beforeAll(() => server.listen({ onUnhandledRequest: 'error' }));
afterEach(() => server.resetHandlers());
afterAll(() => server.close());

// В конкретен тест можете да симулирате 500 грешка от сървъра:
// server.use(http.get('/api/v1/products', () => new HttpResponse(null, { status: 500 })));
```

---

## 3. Component-Level Code Splitting (`React.lazy` & `Suspense`)

```tsx
import { lazy, Suspense, useState } from 'react';

// Тежкият компонент с графики се зарежда в отделен JS chunk едва при отваряне на модала
const HeavyAnalyticsChart = lazy(() => import('./components/HeavyAnalyticsChart'));

export function ReportsPanel() {
  const [showChart, setShowChart] = useState(false);

  return (
    <div>
      <button onClick={() => setShowChart(true)}>Покажи детайлна графика</button>

      {showChart && (
        <Suspense fallback={<div className="skeleton-loader">Зареждане на графиката...</div>}>
          <HeavyAnalyticsChart />
        </Suspense>
      )}
    </div>
  );
}
```

---

## 4. Core Web Vitals & Оптимизация на Ресурси в HTML / JSX

```tsx
// 1. Защита на LCP (Hero изображението се зарежда с висок приоритет и без lazy loading)
export function HeroBanner() {
  return (
    <img
      src="/images/hero-banner.avif"
      alt="Главна оферта"
      width={1200}          // Задължителни width и height за нулев CLS (Layout Shift)!
      height={600}
      fetchPriority="high"  // Указва на браузъра да изтегли тази снимка преди останалите
      decoding="async"
    />
  );
}

// 2. Снимки под сгъвката на екрана (Below the fold)
export function ProductThumbnail({ src, alt }: { src: string; alt: string }) {
  return (
    <img
      src={src}
      alt={alt}
      width={300}
      height={300}
      loading="lazy"        // Изтегля се едва когато потребителят скролне близо до нея
      decoding="async"
    />
  );
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-07-00. Testing, Bundling & Core Web Vitals](03-07-00-Testing-Bundling-And-Core-Web-Vitals.md) | [➡️ Следваща: 03-96. Performance & Rendering Optimization](03-96-Performance-And-Rendering-Optimization.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
