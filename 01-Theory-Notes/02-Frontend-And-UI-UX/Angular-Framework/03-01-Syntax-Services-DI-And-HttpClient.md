[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 03-00. Services, DI & HttpClient](03-00-Services-DI-And-HttpClient.md) | [➡️ Следваща: 04-00. Angular Router, Route Guards & Reactive Forms](04-00-Router-Guards-And-Reactive-Forms.md)

---

# 🅰️ 03-01. Services, DI & `HttpClient` — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: регистриране на **`provideHttpClient()`** в `app.config.ts`, създаване на споделен **API Service (`@Injectable`)** с `HttpClient`, създаване на **JWT Auth Interceptor**, и зареждане на данни в компонент чрез **`toSignal()`** и **`subscribe()`**.

---

## 1. Активиране на `HttpClient` и Interceptors (`src/app/app.config.ts`)

```ts
// ============================================================================
// Файл: src/app/app.config.ts
// Глобална конфигурация на приложението (аналог на Program.cs в ASP.NET Core)
// ============================================================================
import { ApplicationConfig } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { routes } from './app.routes';
import { authInterceptor } from './interceptors/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes),
    // ЗАДЪЛЖИТЕЛНО регистрираме HttpClient глобално, за да можем да го инжектираме!
    provideHttpClient(
      // Регистрираме нашия JWT Interceptor за всички HTTP заявки
      withInterceptors([authInterceptor])
    ),
  ],
};
```

---

## 2. Създаване на API Service с `inject(HttpClient)` (`src/app/services/task.service.ts`)

```ts
// ============================================================================
// Файл: src/app/services/task.service.ts
// Споделен Singleton сервиз за комуникация с бекенд REST API
// ============================================================================
import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

export interface TaskItem {
  id: number;
  title: string;
  isCompleted: boolean;
}

// providedIn: 'root' прави този сервиз глобален Singleton в целия проект!
@Injectable({
  providedIn: 'root',
})
export class TaskService {
  // Модерно инжектиране на HttpClient без нужда от constructor
  private http = inject(HttpClient);
  private readonly apiUrl = 'https://example.com';

  // Споделено реактивно състояние (Signals) директно в сервиза!
  // Всеки компонент, който инжектира TaskService, ще вижда актуалния списък.
  tasks = signal<TaskItem[]>([]);
  isLoading = signal<boolean>(false);

  // 1. GET заявка — зарежда задачите и обновява сигнала tasks
  loadTasks(): Observable<TaskItem[]> {
    this.isLoading.set(true);

    return this.http.get<TaskItem[]>(this.apiUrl).pipe(
      // tap() изпълнява странично действие (обновяване на сигнала), без да променя потока
      tap({
        next: (data) => {
          this.tasks.set(data);
          this.isLoading.set(false);
        },
        error: () => {
          this.isLoading.set(false);
        },
      })
    );
  }

  // 2. POST заявка — създава нова задача на сървъра и я добавя към локалния сигнал
  createTask(title: string): Observable<TaskItem> {
    return this.http.post<TaskItem>(this.apiUrl, { title, isCompleted: false }).pipe(
      tap((createdTask) => {
        // Добавяме новия запис към съществуващия списък в сигнала
        this.tasks.update((current) => [...current, createdTask]);
      })
    );
  }
}
```

---

## 3. Функционален HTTP Interceptor (`src/app/interceptors/auth.interceptor.ts`)

```ts
// ============================================================================
// Файл: src/app/interceptors/auth.interceptor.ts
// Автоматично прикачва JWT Bearer Token към всяка изходяща заявка
// ============================================================================
import { HttpInterceptorFn } from '@angular/common/http';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = localStorage.getItem('access_token');

  // Ако потребителят има запазен токен, клонираме заявката и добавяме Authorization header
  // (HTTP заявките в Angular са immutable — затова ползваме req.clone)
  if (token) {
    const authReq = req.clone({
      setHeaders: {
        Authorization: `Bearer ${token}`,
      },
    });
    return next(authReq);
  }

  // Ако няма токен, пускаме оригиналната заявка без промяна
  return next(req);
};
```

---

## 4. Използване на Сервиза в Компонент (`src/app/pages/tasks-page.component.ts`)

```ts
// ============================================================================
// Файл: src/app/pages/tasks-page.component.ts
// ============================================================================
import { Component, inject, OnInit } from '@angular/core';
import { TaskService } from '../services/task.service';

@Component({
  selector: 'app-tasks-page',
  template: `
    <section>
      <h2>Моите задачи</h2>

      <!-- Четем сигналите директно от инжектирания taskService! -->
      @if (taskService.isLoading()) {
        <p>Зареждане на задачите от сървъра...</p>
      } @else {
        <ul>
          @for (task of taskService.tasks(); track task.id) {
            <li>{{ task.title }} — {{ task.isCompleted ? 'Готово' : 'В процес' }}</li>
          } @empty {
            <p>Няма намерени задачи.</p>
          }
        </ul>
      }

      <button (click)="addQuickTask()">+ Добави тестова задача</button>
    </section>
  `,
})
export class TasksPageComponent implements OnInit {
  // Инжектираме TaskService (public, за да го достъпваме директно в HTML шаблона)
  public taskService = inject(TaskService);

  // ngOnInit се изпълнява веднъж при инициализация на компонента (аналог на OnInitializedAsync)
  ngOnInit(): void {
    // ЗАДЪЛЖИТЕЛНО викаме .subscribe(), за да се изпрати HTTP GET заявката!
    this.taskService.loadTasks().subscribe({
      error: (err) => console.error('Грешка при зареждане на задачите:', err),
    });
  }

  addQuickTask(): void {
    this.taskService.createTask('Нова задача от Angular').subscribe({
      next: () => console.log('Задачата е записана успешно!'),
      error: (err) => console.error('Грешка при запис:', err),
    });
  }
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 03-00. Services, DI & HttpClient](03-00-Services-DI-And-HttpClient.md) | [➡️ Следваща: 04-00. Angular Router, Route Guards & Reactive Forms](04-00-Router-Guards-And-Reactive-Forms.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
