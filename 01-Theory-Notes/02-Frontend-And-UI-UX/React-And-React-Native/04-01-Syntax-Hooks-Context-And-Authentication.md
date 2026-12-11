[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 04-00. React Hooks, Context API & Authentication](04-00-Hooks-Context-And-Authentication.md) | [➡️ Следваща: 05-00. Unit & Component Testing (Jest & Vitest)](05-00-React-Testing-Architecture.md)

---

# ⚛️ 04-01. React Hooks, Context API & Authentication — Syntax

> **Резюме:** Готови шаблони за създаване на преизползваеми **Custom Hooks** (`useFetch` с `AbortController` и `useDebounce`), типизиран **`AuthContext` + `AuthProvider`** за управление на потребителската сесия, както и централизиран HTTP клиент за защитени REST заявки.

---

## 1. Custom Hook: `useFetch` с `AbortController` (Защита от Race Conditions)

```tsx
import { useState, useEffect } from 'react';

interface FetchState<T> {
  data: T | null;
  isLoading: boolean;
  error: string | null;
}

export function useFetch<T>(url: string): FetchState<T> {
  const [state, setState] = useState<FetchState<T>>({
    data: null,
    isLoading: true,
    error: null,
  });

  useEffect(() => {
    const controller = new AbortController();
    setState((prev) => ({ ...prev, isLoading: true, error: null }));

    async function loadData() {
      try {
        const response = await fetch(url, {
          signal: controller.signal,
          credentials: 'include', // Изпраща HttpOnly cookies автоматично
        });

        if (!response.ok) {
          throw new Error(`HTTP грешка: ${response.status}`);
        }

        const json: T = await response.json();
        setState({ data: json, isLoading: false, error: null });
      } catch (err) {
        // Игнорираме грешката, ако заявката е прекратена умишлено при нов рендер/unmount
        if (err instanceof DOMException && err.name === 'AbortError') return;
        setState({
          data: null,
          isLoading: false,
          error: err instanceof Error ? err.message : 'Неизвестна грешка',
        });
      }
    }

    loadData();

    // Cleanup: прекратява висящата заявка при смяна на url или unmount
    return () => controller.abort();
  }, [url]);

  return state;
}
```

---

## 2. Custom Hook: `useDebounce` (Оптимизация на Търсене в Реално Време)

```tsx
import { useState, useEffect } from 'react';

export function useDebounce<T>(value: T, delayMs = 350): T {
  const [debouncedValue, setDebouncedValue] = useState<T>(value);

  useEffect(() => {
    const timerId = setTimeout(() => {
      setDebouncedValue(value);
    }, delayMs);

    return () => clearTimeout(timerId);
  }, [value, delayMs]);

  return debouncedValue;
}

// Употреба в компонент за търсене:
// const [searchTerm, setSearchTerm] = useState('');
// const debouncedSearch = useDebounce(searchTerm, 400);
// const { data } = useFetch(`/api/v1/items?q=${encodeURIComponent(debouncedSearch)}`);
```

---

## 3. Типизиран `AuthContext` и `AuthProvider` (`src/context/AuthContext.tsx`)

```tsx
import { createContext, useContext, useState, useEffect, ReactNode } from 'react';

export interface User {
  id: string;
  email: string;
  username: string;
  role: 'user' | 'admin';
}

interface AuthContextValue {
  user: User | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [isLoading, setIsLoading] = useState(true);

  // Възстановяване на активната сесия при зареждане/презареждане на приложението
  useEffect(() => {
    let isMounted = true;

    async function checkSession() {
      try {
        const res = await fetch('/api/v1/auth/me', { credentials: 'include' });
        if (res.ok && isMounted) {
          const currentUser: User = await res.json();
          setUser(currentUser);
        }
      } catch {
        // Няма активна сесия
      } finally {
        if (isMounted) setIsLoading(false);
      }
    }

    checkSession();
    return () => {
      isMounted = false;
    };
  }, []);

  const login = async (email: string, password: string) => {
    const res = await fetch('/api/v1/auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'include',
      body: JSON.stringify({ email, password }),
    });

    if (!res.ok) {
      const errorData = await res.json().catch(() => ({}));
      throw new Error(errorData.message ?? 'Грешен имейл или парола');
    }

    const loggedUser: User = await res.json();
    setUser(loggedUser);
  };

  const logout = async () => {
    await fetch('/api/v1/auth/logout', {
      method: 'POST',
      credentials: 'include',
    });
    setUser(null);
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: user !== null,
        isLoading,
        login,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

// Защитен Custom Hook за четене на контекста без нужда от null проверки в компонентите
export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth трябва да се използва вътре в <AuthProvider>');
  }
  return context;
}
```

---

## 4. Централизиран API Хелпър с Автоматична Обработка на `401 Unauthorized`

```tsx
export async function apiRequest<T>(
  endpoint: string,
  options: RequestInit = {}
): Promise<T> {
  const response = await fetch(`/api/v1${endpoint}`, {
    ...options,
    credentials: 'include',
    headers: {
      'Content-Type': 'application/json',
      ...options.headers,
    },
  });

  if (response.status === 401) {
    // Пренасочване или изчистване на изтекла сесия
    window.dispatchEvent(new Event('auth:unauthorized'));
    throw new Error('Сесията ви е изтекла. Моля, влезте отново.');
  }

  if (!response.ok) {
    const errBody = await response.json().catch(() => ({}));
    throw new Error(errBody.message ?? `Заявката неуспешна (${response.status})`);
  }

  // При 204 No Content не парсваме JSON
  if (response.status === 204) {
    return undefined as T;
  }

  return response.json() as Promise<T>;
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 04-00. React Hooks, Context API & Authentication](04-00-Hooks-Context-And-Authentication.md) | [➡️ Следваща: 05-00. Unit & Component Testing (Jest & Vitest)](05-00-React-Testing-Architecture.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
