[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 01-00. React Core, JSX & Components](01-00-React-Core-JSX-And-Components.md) | [➡️ Следваща: 02-00. React Router & SPA Navigation](02-00-React-Router-And-SPA-Navigation.md)

---

# ⚛️ 01-01. React Core, JSX & Styling — Syntax

> **Резюме:** Готови производствени шаблони за писане на типизирани React компоненти с TypeScript, композиция чрез `children`, условно рендериране и списъци с `.map()`, немутируемо (Immutable) обновяване на обекти и масиви в `useState`, както и локално стилизиране с **CSS Modules** и **Styled Components**.

---

## 1. Типизирани Компоненти, Props и Композиция (`children`)

```tsx
import { ReactNode } from 'react';

// 1. Дефиниране на строго типизиран интерфейс за Props
interface CardProps {
  title: string;
  subtitle?: string; // Опционален проп
  variant?: 'default' | 'highlighted';
  children: ReactNode; // Приема всякакъв валиден JSX, текст или други компоненти
  onAction?: () => void;
}

// 2. Преизползваем компонент с деструктурирани Props и default стойности
export function Card({
  title,
  subtitle,
  variant = 'default',
  children,
  onAction,
}: CardProps) {
  return (
    <article className={`card card--${variant}`}>
      <header className="card__header">
        <h3>{title}</h3>
        {/* Условно рендериране с && (само когато subtitle съществува) */}
        {subtitle && <p className="card__subtitle">{subtitle}</p>}
      </header>

      <div className="card__body">{children}</div>

      {onAction && (
        <footer className="card__footer">
          <button type="button" onClick={onAction}>
            Детайли
          </button>
        </footer>
      )}
    </article>
  );
}

// 3. Употреба на компонента чрез композиция
export function DashboardOverview() {
  return (
    <Card
      title="Месечни продажби"
      subtitle="Данни за текущия период"
      variant="highlighted"
      onAction={() => console.log('Отваряне на детайли')}
    >
      <p>Общ оборот: <strong>24 500 €</strong></p>
    </Card>
  );
}
```

---

## 2. Условно Рендериране и Списъци (`.map()` + `key`)

```tsx
interface Product {
  id: string;
  name: string;
  price: number;
  inStock: boolean;
}

interface ProductListProps {
  products: Product[];
  onSelect: (id: string) => void;
}

export function ProductList({ products, onSelect }: ProductListProps) {
  // Early Return при празен списък (по-чисто от вложени тернарни оператори)
  if (products.length === 0) {
    return <p className="empty-state">Няма намерени продукти.</p>;
  }

  return (
    <ul className="product-list">
      {products.map((product) => (
        // Стабилен уникален key от базата данни (НИКОГА index от масива!)
        <li key={product.id} className="product-item">
          <span>{product.name} — {product.price.toFixed(2)} €</span>

          {/* Тернарен оператор (? :) за избор между два елемента */}
          {product.inStock ? (
            <button type="button" onClick={() => onSelect(product.id)}>
              Купи
            </button>
          ) : (
            <span className="badge--out-of-stock">Изчерпан</span>
          )}
        </li>
      ))}
    </ul>
  );
}
```

---

## 3. Immutable State Updates (`useState` с Обекти и Масиви)

```tsx
import { useState } from 'react';

interface TodoItem {
  id: string;
  text: string;
  completed: boolean;
}

export function TodoManager() {
  const [todos, setTodos] = useState<TodoItem[]>([
    { id: '1', text: 'Научи React Hooks', completed: false },
  ]);
  const [filter, setFilter] = useState({ search: '', onlyActive: false });

  // 1. Добавяне в масив (без .push)
  const addTodo = (text: string) => {
    const newItem: TodoItem = { id: crypto.randomUUID(), text, completed: false };
    setTodos((prev) => [...prev, newItem]);
  };

  // 2. Обновяване на конкретен елемент в масив (чрез .map)
  const toggleTodo = (id: string) => {
    setTodos((prev) =>
      prev.map((todo) =>
        todo.id === id ? { ...todo, completed: !todo.completed } : todo
      )
    );
  };

  // 3. Изтриване на елемент от масив (чрез .filter)
  const deleteTodo = (id: string) => {
    setTodos((prev) => prev.filter((todo) => todo.id !== id));
  };

  // 4. Частично обновяване на обект в state
  const toggleOnlyActive = () => {
    setFilter((prev) => ({ ...prev, onlyActive: !prev.onlyActive }));
  };

  return (
    <div>
      <button type="button" onClick={() => addTodo('Нова задача')}>
        Добави задача
      </button>
      <button type="button" onClick={toggleOnlyActive}>
        {filter.onlyActive ? 'Покажи всички' : 'Само активни'}
      </button>

      <ul>
        {todos.map((t) => (
          <li key={t.id}>
            <span
              style={{ textDecoration: t.completed ? 'line-through' : 'none' }}
              onClick={() => toggleTodo(t.id)}
            >
              {t.text}
            </span>
            <button type="button" onClick={() => deleteTodo(t.id)}>X</button>
          </li>
        ))}
      </ul>
    </div>
  );
}
```

---

## 4. Стилизиране: CSS Modules и Styled Components

### Вариант А: CSS Modules (`PrimaryButton.module.css` + `.tsx`)

```css
/* PrimaryButton.module.css */
.button {
  padding: 0.625rem 1.25rem;
  border-radius: 0.5rem;
  border: none;
  font-weight: 600;
  cursor: pointer;
  background-color: #2563eb;
  color: #ffffff;
}

.button:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}
```

```tsx
import styles from './PrimaryButton.module.css';

interface PrimaryButtonProps {
  label: string;
  disabled?: boolean;
  onClick: () => void;
}

export function PrimaryButton({ label, disabled = false, onClick }: PrimaryButtonProps) {
  return (
    <button
      type="button"
      className={styles.button}
      disabled={disabled}
      onClick={onClick}
    >
      {label}
    </button>
  );
}
```

### Вариант Б: Styled Components (Динамични стилове чрез Props)

```tsx
import styled from 'styled-components';

interface BadgeProps {
  \(status: 'success' \vert{} 'warning' \vert{} 'danger'; // Префикс \) (Transient prop) — не се подава към DOM
}

const STATUS_COLORS = {
  success: { bg: '#dcfce7', text: '#166534' },
  warning: { bg: '#fef9c3', text: '#854d0e' },
  danger: { bg: '#fee2e2', text: '#991b1b' },
};

const StyledBadge = styled.span<BadgeProps>`
  display: inline-block;
  padding: 0.25rem 0.625rem;
  border-radius: 9999px;
  font-size: 0.75rem;
  font-weight: 600;
  background-color: ${({ $status }) => STATUS_COLORS[$status].bg};
  color: ${({ $status }) => STATUS_COLORS[$status].text};
`;

export function StatusBadge({ status, text }: { status: BadgeProps['\$status']; text: string }) {
  return <StyledBadge \$status={status}>{text}</StyledBadge>;
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 01-00. React Core, JSX & Components](01-00-React-Core-JSX-And-Components.md) | [➡️ Следваща: 02-00. React Router & SPA Navigation](02-00-React-Router-And-SPA-Navigation.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
