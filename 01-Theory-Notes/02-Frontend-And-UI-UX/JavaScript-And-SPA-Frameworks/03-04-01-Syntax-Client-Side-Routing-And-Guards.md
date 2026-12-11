[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-04-00. Client-Side Routing & Guards](03-04-00-Client-Side-Routing-And-Guards.md) | [➡️ Следваща: 03-05-00. Client State vs Server State](03-05-00-Client-State-Vs-Server-State.md)

---

# ⚛️ 03-04-01. React Router & Angular Router — Syntax

> **Резюме:** Практически шаблони за конфигуриране на клиентска маршрутизация в **React Router v7+** и **Angular Router**: вложени маршрути с `<Outlet />`, четене на динамични URL параметри и Query Strings (`useSearchParams`), **Lazy Loading** на страници и функционални **Auth / Role Guards**.

---

## 1. React Router: Конфигурация, Nested Routes & Lazy Loading

```tsx
import { lazy, Suspense } from 'react';
import {
  createBrowserRouter,
  RouterProvider,
  Outlet,
  NavLink,
  Navigate,
  useLocation,
} from 'react-router';

// Lazy Loading на тежки страници (отделни JS chunks)
const AdminDashboard = lazy(() => import('./pages/AdminDashboard'));
const ProductDetails = lazy(() => import('./pages/ProductDetails'));

// 1. Общ Layout компонент с <Outlet />
function MainLayout() {
  return (
    <div className="app-shell">
      <nav>
        {/* NavLink автоматично добавя клас 'active' за текущия маршрут */}
        <NavLink to="/" end>Начало</NavLink>
        <NavLink to="/products">Продукти</NavLink>
        <NavLink to="/admin">Админ</NavLink>
      </nav>
      <main>
        <Suspense fallback={<p>Зареждане на модула...</p>}>
          <Outlet />
        </Suspense>
      </main>
    </div>
  );
}

// 2. Protected Route Wrapper (Auth + Role Guard)
function RequireAuth({ allowedRoles }: { allowedRoles?: string[] }) {
  const location = useLocation();
  const user = { isAuthenticated: true, role: 'admin' }; // Взема се от Auth Context/Store

  if (!user.isAuthenticated) {
    // Пренасочва към /login и запазва текущия път за връщане след вход
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (allowedRoles && !allowedRoles.includes(user.role)) {
    return <Navigate to="/unauthorized" replace />;
  }

  return <Outlet />;
}

// 3. Декларативна таблица с маршрути
const router = createBrowserRouter([
  {
    path: '/',
    element: <MainLayout />,
    children: [
      { index: true, element: <h1>Начална страница</h1> },
      { path: 'products/:productId', element: <ProductDetails /> },
      {
        // Защитена група маршрути
        element: <RequireAuth allowedRoles={['admin']} />,
        children: [
          { path: 'admin', element: <AdminDashboard /> },
        ],
      },
      { path: '*', element: <h1>404 — Страницата не е намерена</h1> },
    ],
  },
]);

export function App() {
  return <RouterProvider router={router} />;
}
```

---

## 2. React Router: Динамични Параметри, Query Strings & Навигация

```tsx
import { useParams, useSearchParams, useNavigate } from 'react-router';

export function ProductCatalogView() {
  // Четене на параметър от пътя: /categories/:categorySlug
  const { categorySlug } = useParams<{ categorySlug: string }>();

  // Четене и промяна на Query параметри: ?page=2&sort=price_asc
  const [searchParams, setSearchParams] = useSearchParams();
  const currentPage = Number(searchParams.get('page') ?? '1');

  // Програмна навигация (след успешно изпращане на форма или изтриване)
  const navigate = useNavigate();

  const goToNextPage = () => {
    setSearchParams((prev) => {
      prev.set('page', String(currentPage + 1));
      return prev;
    });
  };

  const handleCreated = (newId: string) => {
    navigate(`/products/${newId}`, { replace: true });
  };

  return (
    <div>
      <h2>Категория: {categorySlug} (Страница {currentPage})</h2>
      <button onClick={goToNextPage}>Следваща страница</button>
    </div>
  );
}
```

---

## 3. Angular Router: `app.routes.ts`, `loadComponent` и Functional Guards

В модерния Angular рутовете и защитите (`CanActivateFn`) се пишат като **чисти функции** без излишни класове:

```typescript
import { inject } from '@angular/core';
import { Routes, Router, CanActivateFn } from '@angular/router';
import { AuthService } from './services/auth.service';

// 1. Functional Auth Guard (CanActivateFn)
export const authGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isLoggedIn()) {
    return true;
  }

  // Връща UrlTree за чисто пренасочване към /login
  return router.createUrlTree(['/login'], {
    queryParams: { returnUrl: state.url },
  });
};

// 2. Functional Role Guard Factory
export function roleGuard(requiredRole: string): CanActivateFn {
  return () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    return authService.currentUser()?.role === requiredRole
      ? true
      : router.createUrlTree(['/forbidden']);
  };
}

// 3. Дефиниция на маршрутите с Lazy Loading (loadComponent)
export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./pages/home.component').then((m) => m.HomeComponent),
  },
  {
    path: 'products/:id',
    // С withComponentInputBinding() параметърът :id се подава директно в id = input<string>()!
    loadComponent: () => import('./pages/product-detail.component').then((m) => m.ProductDetailComponent),
  },
  {
    path: 'admin',
    canActivate: [authGuard, roleGuard('admin')],
    loadComponent: () => import('./pages/admin.component').then((m) => m.AdminComponent),
  },
  {
    path: '**',
    redirectTo: '',
  },
];
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-04-00. Client-Side Routing & Guards](03-04-00-Client-Side-Routing-And-Guards.md) | [➡️ Следваща: 03-05-00. Client State vs Server State](03-05-00-Client-State-Vs-Server-State.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
