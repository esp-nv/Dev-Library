[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 02-00. React Router & SPA Navigation](02-00-React-Router-And-SPA-Navigation.md) | [➡️ Следваща: 03-00. Forms, Controlled Inputs & Validation](03-00-Forms-And-Validation.md)

---

# ⚛️ 02-01. React Router & SPA Navigation — Syntax

> **Резюме:** Практически шаблони за конфигуриране на **React Router (`createBrowserRouter`)**, изграждане на споделени изгледи с **`<Outlet />`** и **`<NavLink>`**, четене на динамични параметри (`useParams`) и филтри (`useSearchParams`), защита на маршрути с **`<RequireAuth />`** и мързеливо зареждане на страници.

---

## 1. Конфигурация на Рутера (`src/router.tsx`) с Nested Routes и Lazy Loading

```tsx
import { lazy, Suspense } from 'react';
import { createBrowserRouter, RouterProvider } from 'react-router';
import { RootLayout } from './layouts/RootLayout';
import { RequireAuth } from './components/RequireAuth';
import { HomePage } from './pages/HomePage';
import { LoginPage } from './pages/LoginPage';
import { NotFoundPage } from './pages/NotFoundPage';

// Мързеливо зареждане на тежки страници (отделен JS chunk при посещение)
const CatalogPage = lazy(() => import('./pages/CatalogPage'));
const ProductDetailsPage = lazy(() => import('./pages/ProductDetailsPage'));
const ProfilePage = lazy(() => import('./pages/ProfilePage'));

const router = createBrowserRouter([
  {
    path: '/',
    element: <RootLayout />, // Общ Header + Footer + <Outlet />
    errorElement: <NotFoundPage />,
    children: [
      { index: true, element: <HomePage /> },
      { path: 'login', element: <LoginPage /> },
      {
        path: 'catalog',
        element: (
          <Suspense fallback={<p>Зареждане на каталога...</p>}>
            <CatalogPage />
          </Suspense>
        ),
      },
      {
        path: 'catalog/:productId',
        element: (
          <Suspense fallback={<p>Зареждане на продукта...</p>}>
            <ProductDetailsPage />
          </Suspense>
        ),
      },
      // Група от защитени маршрути (само за логнати потребители)
      {
        element: <RequireAuth />,
        children: [
          {
            path: 'profile',
            element: (
              <Suspense fallback={<p>Зареждане на профила...</p>}>
                <ProfilePage />
              </Suspense>
            ),
          },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]);

export function AppRouter() {
  return <RouterProvider router={router} />;
}
```

---

## 2. Споделен Layout с `<NavLink>` (Active State) и `<Outlet />`

```tsx
import { NavLink, Outlet } from 'react-router';

export function RootLayout() {
  // NavLink автоматично подава { isActive } за стилизиране на текущия линк
  const getLinkClass = ({ isActive }: { isActive: boolean }) =>
    isActive ? 'nav-link nav-link--active' : 'nav-link';

  return (
    <div className="app-shell">
      <header className="navbar">
        <nav>
          <NavLink to="/" end className={getLinkClass}>
            Начало
          </NavLink>
          <NavLink to="/catalog" className={getLinkClass}>
            Каталог
          </NavLink>
          <NavLink to="/profile" className={getLinkClass}>
            Профил
          </NavLink>
        </nav>
      </header>

      <main className="main-content">
        {/* Тук React Router рендерира активната дъщерна страница */}
        <Outlet />
      </main>
    </div>
  );
}
```

---

## 3. Динамични Параметри (`useParams`), Query Strings (`useSearchParams`) и Програмна Навигация (`useNavigate`)

```tsx
import { useParams, useSearchParams, useNavigate } from 'react-router';

// 1. Четене на URL параметър (/catalog/:productId)
export function ProductDetailsPage() {
  const { productId } = useParams<{ productId: string }>();
  const navigate = useNavigate();

  return (
    <section>
      <h2>Детайли за продукт #{productId}</h2>
      {/* Навигация назад в историята или към конкретен път */}
      <button type="button" onClick={() => navigate(-1)}>
        ← Назад
      </button>
    </section>
  );
}

// 2. Управление на филтри в URL адреса (/catalog?category=phones&sort=price_asc)
export function CatalogFilterBar() {
  const [searchParams, setSearchParams] = useSearchParams();

  const currentCategory = searchParams.get('category') ?? 'all';

  const handleCategoryChange = (newCategory: string) => {
    setSearchParams((prev) => {
      if (newCategory === 'all') {
        prev.delete('category');
      } else {
        prev.set('category', newCategory);
      }
      return prev;
    });
  };

  return (
    <div>
      <span>Активна категория: {currentCategory}</span>
      <button type="button" onClick={() => handleCategoryChange('laptops')}>
        Лаптопи
      </button>
      <button type="button" onClick={() => handleCategoryChange('all')}>
        Всички
      </button>
    </div>
  );
}
```

---

## 4. Защита на Маршрути (`RequireAuth`) с Връщане След Login

```tsx
import { Navigate, Outlet, useLocation } from 'react-router';
import { useAuth } from '../context/AuthContext';

export function RequireAuth() {
  const { isAuthenticated, isLoading } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return <p>Проверка на сесията...</p>;
  }

  if (!isAuthenticated) {
    // Запазваме адреса, от който идва потребителят, за да го върнем там след вход
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  return <Outlet />;
}

// В LoginPage.tsx след успешен вход:
// const location = useLocation();
// const navigate = useNavigate();
// const redirectTo = location.state?.from?.pathname || '/profile';
// navigate(redirectTo, { replace: true });
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 02-00. React Router & SPA Navigation](02-00-React-Router-And-SPA-Navigation.md) | [➡️ Следваща: 03-00. Forms, Controlled Inputs & Validation](03-00-Forms-And-Validation.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
