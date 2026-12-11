[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-03-00. Angular Architecture, DI & Signals](03-03-00-Angular-Architecture-DI-And-Signals.md) | [➡️ Следваща: 03-04-00. Client-Side Routing & Guards](03-04-00-Client-Side-Routing-And-Guards.md)

---

# ⚛️ 03-03-01. Angular Signals & RxJS — Syntax

> **Резюме:** Практически синтаксис за модерен **Angular**: писане на **Standalone Components** с `ChangeDetectionStrategy.OnPush`, реактивно състояние със **`signal()`**, **`computed()`**, **`input()`** и **`output()`**, новия шаблонен синтаксис (`@if`, `@for`, `@defer`), инжектиране на сървиси с **`inject()`** и комбиниране на **RxJS** с `toSignal()`.

---

## 1. Standalone Component със Signals, `input()` и `output()`

```typescript
import { Component, ChangeDetectionStrategy, signal, computed, input, output } from '@angular/core';

export interface Product {
  id: number;
  title: string;
  price: number;
}

@Component({
  selector: 'app-cart-summary',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="cart-box">
      <h3>{{ title() }} ({{ itemCount() }} артикула)</h3>

      @if (items().length === 0) {
        <p>Количката е празна.</p>
      } @else {
        <ul>
          @for (item of items(); track item.id) {
            <li>
              {{ item.title }} — {{ item.price }} лв.
              <button (click)="removeItem.emit(item.id)">Премахни</button>
            </li>
          }
        </ul>
        <p><strong>Общо с отстъпка: {{ finalTotal() }} лв.</strong></p>
      }

      <button (click)="applyPromo()">Приложи 10% отстъпка</button>
    </section>
  `,
})
export class CartSummaryComponent {
  // Signal Inputs (заменят @Input() декоратора)
  title = input<string>('Вашата количка');
  items = input.required<Product>();

  // Signal Output (заменя @Output() + EventEmitter)
  removeItem = output<number>();

  // Локален writable signal
  discountRate = signal<number>(0);

  // Derived state чрез computed() — преизчислява се само при промяна на items или discountRate
  itemCount = computed(() => this.items().length);
  finalTotal = computed(() => {
    const rawSum = this.items().reduce((sum, p) => sum + p.price, 0);
    return (rawSum * (1 - this.discountRate())).toFixed(2);
  });

  applyPromo(): void {
    this.discountRate.set(0.1);
  }
}
```

---

## 2. Service с `inject()`, `HttpClient` и RxJS Оператори

```typescript
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, catchError, throwError } from 'rxjs';
import type { Product } from './cart-summary.component';

@Injectable({ providedIn: 'root' })
export class ProductService {
  // Модерно функционално инжектиране (вместо constructor(private http: HttpClient))
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api/v1/products';

  searchProducts(query: string): Observable<Product[]> {
    const params = new HttpParams().set('search', query);

    return this.http.get<Product[]>(this.apiUrl, { params }).pipe(
      catchError((err) => {
        console.error('API Error:', err);
        return throwError(() => new Error('Неуспешно зареждане на продуктите'));
      })
    );
  }
}
```

---

## 3. Live Search с RxJS (`switchMap`) и Мост към `toSignal()`

Класическият инженерен шаблон за търсачка без Race Conditions — `switchMap` автоматично прекратява предишната висяща HTTP заявка, ако потребителят въведе нова буква:

```typescript
import { Component, inject } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { toSignal } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, startWith, switchMap } from 'rxjs';
import { ProductService } from './product.service';

@Component({
  selector: 'app-product-search',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <input [formControl]="searchControl" placeholder="Търсене на продукт..." />

    <ul>
      @for (product of products(); track product.id) {
        <li>{{ product.title }} — {{ product.price }} лв.</li>
      } @empty {
        <li>Няма намерени продукти.</li>
      }
    </ul>
  `,
})
export class ProductSearchComponent {
  private readonly productService = inject(ProductService);
  searchControl = new FormControl('', { nonNullable: true });

  // Превръща Observable потока директно в Signal (управлява subscribe/unsubscribe автоматично!)
  products = toSignal(
    this.searchControl.valueChanges.pipe(
      startWith(''),
      debounceTime(300),
      distinctUntilChanged(),
      switchMap((term) => this.productService.searchProducts(term))
    ),
    { initialValue: [] }
  );
}
```

---

## 4. Основни RxJS Оператори (Cheat Sheet)

| Оператор | Категория | Действие |
| :--- | :--- | :--- |
| **`map`** | Transformation | Трансформира всяка излъчена стойност (аналог на `Array.prototype.map`) |
| **`filter`** | Filtering | Пропуска само стойности, отговарящи на дадено условие |
| **`debounceTime(ms)`** | Filtering | Изчаква да минат $N$ милисекунди тишина преди да пропусне последната стойност |
| **`distinctUntilChanged()`** | Filtering | Блокира последователни дублирани стойности |
| **`switchMap`** | Higher-Order | Прекратява (unsubscribe) предишния вътрешен Observable и се абонира за новия (идеален за `GET` търсене) |
| **`exhaustMap`** | Higher-Order | Игнорира нови събития, докато текущият вътрешен Observable не приключи (идеален за Submit бутон / Login) |
| **`combineLatest`** | Combination | Обединява последните стойности от няколко Observable потока в масив/обект |
| **`catchError`** | Error Handling | Прехваща грешка в потока и връща резервен Observable или препраща грешката |

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-03-00. Angular Architecture, DI & Signals](03-03-00-Angular-Architecture-DI-And-Signals.md) | [➡️ Следваща: 03-04-00. Client-Side Routing & Guards](03-04-00-Client-Side-Routing-And-Guards.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
