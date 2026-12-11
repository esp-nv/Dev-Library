[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-05-00. Client State vs Server State](03-05-00-Client-State-Vs-Server-State.md) | [➡️ Следваща: 03-06-00. Forms, Validation & Frontend Security](03-06-00-Forms-Validation-And-Frontend-Security.md)

---

# ⚛️ 03-05-01. Zustand & TanStack Query — Syntax

> **Резюме:** Практически шаблони за управление на сървърно състояние с **TanStack Query (`useQuery`, `useMutation`, Cache Invalidation и Optimistic Updates)** и минималистично глобално клиентско състояние със **Zustand** (включително `persist` middleware за синхронизация с `localStorage`).

---

## 1. TanStack Query: `useQuery` и `useMutation` с Invalidation

```tsx
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';

interface Task {
  id: string;
  title: string;
  done: boolean;
}

// API функции
async function fetchTasks(): Promise<Task[]> {
  const res = await fetch('/api/v1/tasks');
  if (!res.ok) throw new Error('Грешка при зареждане на задачите');
  return res.json();
}

async function createTask(title: string): Promise<Task> {
  const res = await fetch('/api/v1/tasks', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ title }),
  });
  if (!res.ok) throw new Error('Неуспешно създаване на задача');
  return res.json();
}

export function TaskBoard() {
  const queryClient = useQueryClient();

  // 1. Четене и кеширане на сървърни данни
  const { data: tasks =, isPending, isError, error } = useQuery({
    queryKey: ['tasks'],
    queryFn: fetchTasks,
    staleTime: 60 * 1000, // Данните се считат за свежи 1 минута (без фонов refetch)
  });

  // 2. Мутация (POST) + автоматично инвалидиране на кеша
  const addMutation = useMutation({
    mutationFn: createTask,
    onSuccess: () => {
      // Маркира ['tasks'] като остарял и презарежда списъка автоматично
      queryClient.invalidateQueries({ queryKey: ['tasks'] });
    },
  });

  if (isPending) return <p>Зареждане...</p>;
  if (isError) return <p>Грешка: {error.message}</p>;

  return (
    <div>
      <button
        disabled={addMutation.isPending}
        onClick={() => addMutation.mutate('Преглед на PR #42')}
      >
        {addMutation.isPending ? 'Записване...' : 'Добави задача'}
      </button>

      <ul>
        {tasks.map((t) => (
          <li key={t.id}>{t.title}</li>
        ))}
      </ul>
    </div>
  );
}
```

---

## 2. Optimistic Update с Rollback при Грешка (`useMutation`)

```tsx
import { useMutation, useQueryClient } from '@tanstack/react-query';

interface Task {
  id: string;
  title: string;
  done: boolean;
}

export function useToggleTaskMutation() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async (task: Task) => {
      const res = await fetch(`/api/v1/tasks/${task.id}`, {
        method: 'PATCH',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ done: !task.done }),
      });
      if (!res.ok) throw new Error('Update failed');
      return res.json();
    },

    // 1. Изпълнява се МИГНОВЕНО преди HTTP заявката
    onMutate: async (targetTask) => {
      // Спираме висящи фонови заявки за ['tasks'], за да не презапишат оптимистичната промяна
      await queryClient.cancelQueries({ queryKey: ['tasks'] });

      // Запазваме текущия кеш за евентуален Rollback
      const previousTasks = queryClient.getQueryData<Task>(['tasks']);

      // Обновяваме кеша оптимистично на мига
      queryClient.setQueryData<Task>(['tasks'], (old = []) =>
        old.map((t) => (t.id === targetTask.id ? { ...t, done: !t.done } : t))
      );

      return { previousTasks };
    },

    // 2. При грешка от сървъра възстановяваме предишното състояние
    onError: (_err, _targetTask, context) => {
      if (context?.previousTasks) {
        queryClient.setQueryData(['tasks'], context.previousTasks);
      }
    },

    // 3. Накрая синхронизираме с истинското състояние от сървъра
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: ['tasks'] });
    },
  });
}
```

---

## 3. Zustand Store за Глобално Клиентско Състояние (`src/stores/useCartStore.ts`)

**Zustand** не изисква Provider обвивки около приложението и позволява селективно абониране (компонентът се ре-рендерира само когато избраното парче от състоянието се промени):

```typescript
import { create } from 'zustand';
import { persist } from 'zustand/middleware';

interface CartItem {
  id: string;
  title: string;
  price: number;
  quantity: number;
}

interface CartState {
  items: CartItem;
  isDrawerOpen: boolean;
  toggleDrawer: () => void;
  addItem: (item: Omit<CartItem, 'quantity'>) => void;
  removeItem: (id: string) => void;
  clearCart: () => void;
}

export const useCartStore = create<CartState>()(
  // persist автоматично синхронизира състоянието с localStorage
  persist(
    (set) => ({
      items:,
      isDrawerOpen: false,

      toggleDrawer: () => set((state) => ({ isDrawerOpen: !state.isDrawerOpen })),

      addItem: (newItem) =>
        set((state) => {
          const existing = state.items.find((i) => i.id === newItem.id);
          if (existing) {
            return {
              items: state.items.map((i) =>
                i.id === newItem.id ? { ...i, quantity: i.quantity + 1 } : i
              ),
            };
          }
          return { items: [...state.items, { ...newItem, quantity: 1 }] };
        }),

      removeItem: (id) =>
        set((state) => ({
          items: state.items.filter((i) => i.id !== id),
        })),

      clearCart: () => set({ items: }),
    }),
    {
      name: 'shopping-cart-storage', // Ключ в localStorage
      partialize: (state) => ({ items: state.items }), // Запазваме само items, без UI флага isDrawerOpen
    }
  )
);

// Употреба в компонент (Atomic Selector — ре-рендерира само при промяна на totalCount):
// const totalCount = useCartStore((s) => s.items.reduce((acc, i) => acc + i.quantity, 0));
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-05-00. Client State vs Server State](03-05-00-Client-State-Vs-Server-State.md) | [➡️ Следваща: 03-06-00. Forms, Validation & Frontend Security](03-06-00-Forms-Validation-And-Frontend-Security.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
