[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-02-00. React Core, Hooks & Virtual DOM](03-02-00-React-Core-Hooks-And-Virtual-DOM.md) | [➡️ Следваща: 03-03-00. Angular Architecture, DI & Signals](03-03-00-Angular-Architecture-DI-And-Signals.md)

---

# ⚛️ 03-02-01. React Hooks & Rendering — Syntax

> **Резюме:** Практически синтаксис и производствени шаблони за работа с ключовите **React Hooks**: `useState` (Immutable операции върху обекти и масиви), `useEffect` (с правилен Cleanup и **`AbortController`**), `useRef` (DOM достъп и мутабилни стойности без ре-рендер), `useMemo` / `useCallback` и извличане на **Custom Hooks**.

---

## 1. `useState` — Immutable Операции върху Обекти и Масиви

```tsx
import { useState } from 'react';

interface Todo {
  id: string;
  text: string;
  completed: boolean;
}

export function TodoManager() {
  // Lazy Initialization: функцията се изпълнява само при първия рендер
  const [todos, setTodos] = useState<Todo>(() => {
    const saved = localStorage.getItem('todos');
    return saved ? JSON.parse(saved) :;
  });

  // 1. Добавяне в масив (без .push)
  const addTodo = (text: string) => {
    const newTodo: Todo = { id: crypto.randomUUID(), text, completed: false };
    setTodos((prev) => [...prev, newTodo]);
  };

  // 2. Обновяване на конкретен елемент в масив (.map)
  const toggleTodo = (id: string) => {
    setTodos((prev) =>
      prev.map((todo) =>
        todo.id === id ? { ...todo, completed: !todo.completed } : todo
      )
    );
  };

  // 3. Изтриване от масив (.filter)
  const removeTodo = (id: string) => {
    setTodos((prev) => prev.filter((todo) => todo.id !== id));
  };

  // Изчисляема стойност (Derived State) — НЕ слагайте в отделен useState/useEffect!
  const remainingCount = todos.filter((t) => !t.completed).length;

  return (
    <div>
      <p>Оставащи задачи: {remainingCount}</p>
      <button onClick={() => addTodo('Нова задача')}>Добави</button>
      <ul>
        {todos.map((todo) => (
          <li key={todo.id} onClick={() => toggleTodo(todo.id)}>
            {todo.text} {todo.completed ? '✅' : ''}
            <button onClick={(e) => { e.stopPropagation(); removeTodo(todo.id); }}>✕</button>
          </li>
        ))}
      </ul>
    </div>
  );
}
```

---

## 2. `useEffect` с Cleanup и `AbortController` (Защита от Race Conditions)

Когато потребителят сменя бързо параметъра за търсене или напусне компонента преди приключване на HTTP заявката, `AbortController` прекратява стария `fetch`:

```tsx
import { useState, useEffect } from 'react';

interface UserProfile {
  id: string;
  name: string;
  email: string;
}

export function UserViewer({ userId }: { userId: string }) {
  const [user, setUser] = useState<UserProfile | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setError(null);

    async function fetchUser() {
      try {
        const res = await fetch(`/api/users/${userId}`, {
          signal: controller.signal,
        });
        if (!res.ok) throw new Error(`HTTP грешка: ${res.status}`);
        const data: UserProfile = await res.json();
        setUser(data);
      } catch (err) {
        // Игнорираме грешката, ако заявката е прекратена умишлено при cleanup
        if (err instanceof DOMException && err.name === 'AbortError') return;
        setError(err instanceof Error ? err.message : 'Неизвестна грешка');
      } finally {
        if (!controller.signal.aborted) {
          setLoading(false);
        }
      }
    }

    fetchUser();

    // Cleanup функция: изпълнява се преди следващия ефект или при Unmount
    return () => controller.abort();
  }, [userId]);

  if (loading) return <p>Зареждане...</p>;
  if (error) return <p className="error">{error}</p>;
  return <div>{user?.name} ({user?.email})</div>;
}
```

---

## 3. `useRef` — DOM Референции и Мутабилни Стойности без Ре-рендер

Промяната на `ref.current` **не задейства нов рендер** и стойността му се запазва между рендерите:

```tsx
import { useRef, useEffect } from 'react';

export function AutoFocusInput() {
  // 1. Референция към реален DOM елемент
  const inputRef = useRef<HTMLInputElement | null>(null);
  // 2. Съхранение на ID на таймер без да предизвиква ре-рендер
  const renderCountRef = useRef(0);

  renderCountRef.current += 1;

  useEffect(() => {
    inputRef.current?.focus();
  }, []);

  return <input ref={inputRef} placeholder="Автоматичен фокус..." />;
}
```

---

## 4. `useMemo`, `useCallback` и Custom Hooks

* **`useMemo`:** Кешира резултата от скъпо изчисление между рендерите, докато не се промени някоя от зависимостите му.
* **`useCallback`:** Кешира самата референция към функция, за да не предизвиква ненужен ре-рендер на дъщерни компоненти, обвити в `React.memo`.
* **Custom Hook (`useDebounce`):** Капсулира преизползваема реактивна логика.

```tsx
import { useState, useEffect, useMemo, useCallback } from 'react';

// Custom Hook за забавяне на бързо променяща се стойност (напр. при търсене)
export function useDebounce<T>(value: T, delayMs = 300): T {
  const [debouncedValue, setDebouncedValue] = useState<T>(value);

  useEffect(() => {
    const timerId = setTimeout(() => setDebouncedValue(value), delayMs);
    return () => clearTimeout(timerId);
  }, [value, delayMs]);

  return debouncedValue;
}

// Пример за useMemo и useCallback
export function FilteredCatalog({ items }: { items: { id: string; name: string } }) {
  const [query, setQuery] = useState('');
  const debouncedQuery = useDebounce(query, 300);

  // Преизчислява се САМО когато items или debouncedQuery се променят
  const filteredItems = useMemo(() => {
    const q = debouncedQuery.toLowerCase();
    return items.filter((item) => item.name.toLowerCase().includes(q));
  }, [items, debouncedQuery]);

  // Запазва стабилна референция към функцията
  const handleClear = useCallback(() => setQuery(''), []);

  return (
    <div>
      <input value={query} onChange={(e) => setQuery(e.target.value)} />
      <button onClick={handleClear}>Изчисти</button>
      <p>Намерени: {filteredItems.length}</p>
    </div>
  );
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-02-00. React Core, Hooks & Virtual DOM](03-02-00-React-Core-Hooks-And-Virtual-DOM.md) | [➡️ Следваща: 03-03-00. Angular Architecture, DI & Signals](03-03-00-Angular-Architecture-DI-And-Signals.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture

