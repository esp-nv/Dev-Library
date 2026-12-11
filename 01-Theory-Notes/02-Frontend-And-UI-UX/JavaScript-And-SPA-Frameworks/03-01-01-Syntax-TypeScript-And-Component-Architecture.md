[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-01-00. TypeScript & Component Architecture](03-01-00-TypeScript-And-Component-Architecture.md) | [➡️ Следваща: 03-02-00. React Core, Hooks & Virtual DOM](03-02-00-React-Core-Hooks-And-Virtual-DOM.md)

---

# ⚛️ 03-01-01. TypeScript & Components — Syntax

> **Резюме:** Практически синтаксис и рецепти за използване на **TypeScript** в компонентни приложения: типизиране на компонентни Props и събития, изграждане на **Generic компоненти**, работа с **Discriminated Unions**, Type Guards и вградени **Utility Types** (`Pick`, `Omit`, `Partial`, `Record`).

---

## 1. Типизиране на Component Props, Children и Events (React + TS)

```tsx
import type { ReactNode, ChangeEvent, FormEvent } from 'react';

// Договор за входните параметри на компонента
interface ButtonProps {
  label: string;
  variant?: 'primary' | 'secondary' | 'danger'; // Опционален union тип
  disabled?: boolean;
  icon?: ReactNode; // Приема JSX елемент, низ, число или null
  onClick: (id: string) => void; // Callback функция към родителя
}

export function ActionButton({
  label,
  variant = 'primary',
  disabled = false,
  icon,
  onClick,
}: ButtonProps) {
  return (
    <button
      type="button"
      disabled={disabled}
      className={`btn btn-${variant}`}
      onClick={() => onClick('btn-1')}
    >
      {icon && <span className="btn-icon">{icon}</span>}
      {label}
    </button>
  );
}

// Типизиране на DOM събития при форми
export function SearchInput({ onSearch }: { onSearch: (term: string) => void }) {
  const handleChange = (e: ChangeEvent<HTMLInputElement>) => {
    onSearch(e.target.value);
  };

  const handleSubmit = (e: FormEvent<HTMLFormElement>) => {
    e.preventDefault();
  };

  return (
    <form onSubmit={handleSubmit}>
      <input type="text" onChange={handleChange} placeholder="Търсене..." />
    </form>
  );
}
```

---

## 2. Generic Компоненти (Преизползваеми Типизирани Списъци)

Generics (`<T>`) позволяват на един UI компонент да работи с произволен тип данни, запазвайки пълното автодовършване в редактора:

```tsx
import type { ReactNode } from 'react';

interface DataListProps<T> {
  items: T[];
  keyExtractor: (item: T) => string | number;
  renderItem: (item: T) => ReactNode;
  emptyMessage?: string;
}

export function DataList<T>({
  items,
  keyExtractor,
  renderItem,
  emptyMessage = 'Няма намерени записи.',
}: DataListProps<T>) {
  if (items.length === 0) {
    return <p className="empty-state">{emptyMessage}</p>;
  }

  return (
    <ul className="data-list">
      {items.map((item) => (
        <li key={keyExtractor(item)}>{renderItem(item)}</li>
      ))}
    </ul>
  );
}

// Употреба: TypeScript автоматично знае, че `user` има `.id` и `.email`!
interface User {
  id: number;
  email: string;
}

// <DataList<User> items={users} keyExtractor={(u) => u.id} renderItem={(u) => <span>{u.email}</span>} />
```

---

## 3. Discriminated Unions & Exhaustive Check (`never`)

```typescript
// Моделиране на асинхронно състояние без противоречиви флагове
export type AsyncState<T> =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; data: T }
  | { status: 'error'; message: string };

// Помощна функция, гарантираща, че сме покрили ВСИЧКИ възможни случаи в switch
function assertNever(value: never): never {
  throw new Error(`Необработено състояние: ${JSON.stringify(value)}`);
}

export function renderStatusText(state: AsyncState<string[]>): string {
  switch (state.status) {
    case 'idle':
      return 'Готов за зареждане';
    case 'loading':
      return 'Зареждане...';
    case 'success':
      return `Заредени са ${state.data.length} елемента`; // state.data е гарантирано string[]
    case 'error':
      return `Грешка: ${state.message}`; // state.message е гарантирано string
    default:
      return assertNever(state); // Грешка при компилация, ако добавим нов status и го пропуснем тук!
  }
}
```

---

## 4. Вградени TypeScript Utility Types във Фронтенда

Вместо да дублирате интерфейси за създаване, обновяване и визуализация на модели, генерирайте производни типове от основния модел:

```typescript
interface Product {
  id: string;
  title: string;
  price: number;
  description: string;
  createdAt: string;
}

// 1. Omit<T, Keys>: Премахва полета (идеално за форма за създаване на нов продукт)
type CreateProductDto = Omit<Product, 'id' | 'createdAt'>;

// 2. Partial<T>: Прави всички полета опционални (идеално за PATCH заявка)
type UpdateProductDto = Partial<CreateProductDto>;

// 3. Pick<T, Keys>: Избира само конкретни полета (напр. за компактна карта в списък)
type ProductCardPreview = Pick<Product, 'id' | 'title' | 'price'>;

// 4. Record<Key, Value>: Създава речник (Map) с фиксирани ключове
type OrderStatusBadge = Record<'pending' | 'shipped' | 'cancelled', { label: string; color: string }>;

const STATUS_BADGES: OrderStatusBadge = {
  pending: { label: 'Обработва се', color: 'amber' },
  shipped: { label: 'Изпратена', color: 'green' },
  cancelled: { label: 'Отказана', color: 'red' },
};
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-01-00. TypeScript & Component Architecture](03-01-00-TypeScript-And-Component-Architecture.md) | [➡️ Следваща: 03-02-00. React Core, Hooks & Virtual DOM](03-02-00-React-Core-Hooks-And-Virtual-DOM.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
