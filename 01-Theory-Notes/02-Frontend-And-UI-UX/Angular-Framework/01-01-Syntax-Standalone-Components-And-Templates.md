[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 01-00. Standalone Components & Templates](01-00-Standalone-Components-And-Templates.md) | [➡️ Следваща: 02-00. Angular Signals & Component Communication](02-00-Signals-And-Component-Communication.md)

---

# 🅰️ 01-01. Standalone Components & Templates — Syntax

> **Резюме:** Пълен, работещ **Standalone Component** (`product-catalog.component.ts`) с подробни коментари за начинаещи: демонстрира декоратора **`@Component`**, четирите вида свързване на данни (**`{{ }}`**, **`[disabled]`**, **`(click)`**, **`[(ngModel)]`**), вградения Control Flow (**`@if`**, **`@for ... track`**, **`@empty`**, **`@switch`**) и вградените **Pipes (`currency`, `uppercase`)**.

---

## 1. Пълен Standalone Компонент с Control Flow и Two-Way Binding

```ts
// ============================================================================
// Файл: src/app/components/product-catalog.component.ts
// Модерен Standalone Component в Angular с подробни обяснения на всеки ред
// ============================================================================
import { Component } from '@angular/core';
// FormsModule е нужен, за да използваме [(ngModel)] в HTML шаблона
import { FormsModule } from '@angular/forms';
// CurrencyPipe и UpperCasePipe са вградени инструменти за форматиране в шаблона
import { CurrencyPipe, UpperCasePipe } from '@angular/common';

// TypeScript интерфейс за един продукт (аналог на C# Model / DTO)
interface Product {
  id: number;
  name: string;
  price: number;
  status: 'available' | 'low-stock' | 'out-of-stock';
}

// @Component декораторът превръща обикновения TypeScript клас в Angular компонент
@Component({
  // HTML тагът, с който ще го извикваме: <app-product-catalog />
  selector: 'app-product-catalog',
  // В Standalone Angular тук изброяваме всичко, което HTML шаблонът използва!
  imports: [FormsModule, CurrencyPipe, UpperCasePipe],
  // Вграден HTML шаблон (за по-големи компоненти се ползва templateUrl: './...html')
  template: `
    <section class="catalog-box">
      <!-- 1. INTERPOLATION ({{ }}) + PIPE (| uppercase) -->
      <h2>{{ pageTitle | uppercase }}</h2>

      <!-- Форма за добавяне на нов продукт с Two-Way Binding [(ngModel)] -->
      <div class="add-form">
        <!-- [(ngModel)] свързва input полето двупосочно със свойството newProductName -->
        <input
          type="text"
          [(ngModel)]="newProductName"
          placeholder="Име на нов продукт..."
        />

        <input
          type="number"
          [(ngModel)]="newProductPrice"
          min="1"
          placeholder="Цена (€)"
        />

        <!-- [disabled] е Property Binding; (click) е Event Binding -->
        <button
          (click)="addProduct()"
          [disabled]="newProductName.trim().length < 3 || newProductPrice <= 0"
        >
          Добави продукт
        </button>
      </div>

      <!-- 2. @for ЦИКЪЛ С ЗАДЪЛЖИТЕЛЕН TRACK И ВГРАДЕН @empty БЛОК -->
      <ul class="product-list">
        @for (product of products; track product.id) {
          <li class="product-item">
            <div>
              <strong>{{ product.name }}</strong>
              <!-- Форматираме числото като валута с CurrencyPipe -->
              <span class="price"> — {{ product.price | currency: 'EUR' }}</span>
            </div>

            <!-- 3. @switch ЗА ЧИСТО ПРОВЕРЯВАНЕ НА МНОЖЕСТВО СЪСТОЯНИЯ -->
            <div class="actions">
              @switch (product.status) {
                @case ('available') {
                  <span class="badge green">В наличност</span>
                }
                @case ('low-stock') {
                  <span class="badge orange">Последни бройки</span>
                }
                @default {
                  <span class="badge red">Изчерпан</span>
                }
              }

              <button (click)="removeProduct(product.id)" class="btn-del">
                Изтрий
              </button>
            </div>
          </li>
        } @empty {
          <!-- Показва се автоматично, ако масивът products е празен! -->
          <p class="empty-text">Няма налични продукти в каталога.</p>
        }
      </ul>

      <!-- 4. @if / @else УСЛОВЕН БЛОК -->
      @if (products.length > 0) {
        <p class="summary">Общо артикули в списъка: {{ products.length }}</p>
      } @else {
        <p class="summary">Добавете първия си артикул от формата по-горе.</p>
      }
    </section>
  `,
  // Локални CSS стилове — важат ЕДИНСТВЕНО за този компонент!
  styles: `
    .catalog-box { max-width: 600px; margin: 0 auto; font-family: system-ui, sans-serif; }
    .add-form { display: flex; gap: 8px; margin-bottom: 16px; }
    .add-form input { padding: 8px; border: 1px solid #cbd5e1; border-radius: 6px; }
    .product-list { list-style: none; padding: 0; }
    .product-item {
      display: flex; justify-content: space-between; align-items: center;
      padding: 10px 0; border-bottom: 1px solid #e2e8f0;
    }
    .badge { padding: 3px 8px; border-radius: 12px; font-size: 12px; margin-right: 8px; }
    .green { background: #dcfce7; color: #166534; }
    .orange { background: #ffedd5; color: #9a3412; }
    .red { background: #fee2e2; color: #991b1b; }
    .btn-del { color: #dc2626; background: none; border: none; cursor: pointer; }
  `,
})
export class ProductCatalogComponent {
  // Публичните свойства на класа са директно достъпни в HTML шаблона!
  pageTitle = 'Каталог с техника';
  newProductName = '';
  newProductPrice = 0;

  products: Product[] = [
    { id: 1, name: 'Ергономична мишка', price: 65, status: 'available' },
    { id: 2, name: 'USB-C Хъб 7-в-1', price: 42, status: 'low-stock' },
  ];

  // Метод за добавяне на нов запис в масива
  addProduct(): void {
    const trimmedName = this.newProductName.trim();
    if (trimmedName.length < 3 || this.newProductPrice <= 0) return;

    this.products.push({
      id: Date.now(),
      name: trimmedName,
      price: this.newProductPrice,
      status: 'available',
    });

    // Нулираме полетата на формата
    this.newProductName = '';
    this.newProductPrice = 0;
  }

  // Метод за премахване на продукт по ID
  removeProduct(id: number): void {
    this.products = this.products.filter((p) => p.id !== id);
  }
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 01-00. Standalone Components & Templates](01-00-Standalone-Components-And-Templates.md) | [➡️ Следваща: 02-00. Angular Signals & Component Communication](02-00-Signals-And-Component-Communication.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
