[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 02-00. Angular Signals & Component Communication](02-00-Signals-And-Component-Communication.md) | [➡️ Следваща: 03-00. Services, Dependency Injection & HttpClient](03-00-Services-DI-And-HttpClient.md)

---

# 🅰️ 02-01. Angular Signals & Component Communication — Syntax

> **Резюме:** Практически шаблони с подробни коментари за начинаещи: работа със **`signal()`**, **`.set()`**, **`.update()`**, кеширани изчисления с **`computed()`**, странични ефекти с **`effect()`**, и пълна комуникация между родителски и дъщерен компонент чрез **`input.required()`**, **`output()`** и **`model()`**.

---

## 1. Дъщерен Компонент със Signal `input()`, `output()` и `model()` (`counter-card.component.ts`)

```ts
// ============================================================================
// Файл 1: src/app/components/counter-card.component.ts (ДЪЩЕРЕН КОМПОНЕНТ)
// ============================================================================
import { Component, input, output, model, computed } from '@angular/core';

@Component({
  selector: 'app-counter-card',
  template: `
    <div class="card">
      <!-- Всички сигнали (включително input и model) се четат с кръгли скоби () -->
      <h3>{{ title() }}</h3>
      <p>Единична цена: {{ unitPrice() }} €</p>

      <div class="controls">
        <button (click)="decrement()" [disabled]="quantity() <= 1">-</button>
        <strong>Брой: {{ quantity() }}</strong>
        <button (click)="increment()">+</button>
      </div>

      <!-- Изчисленият сигнал totalPrice() се обновява мигновено при промяна на броя -->
      <p class="total">Общо: {{ totalPrice() }} €</p>

      <button class="confirm-btn" (click)="confirmSelection()">
        Потвърди избора
      </button>
    </div>
  `,
  styles: `
    .card { border: 1px solid #cbd5e1; padding: 16px; border-radius: 10px; max-width: 320px; }
    .controls { display: flex; align-items: center; gap: 12px; margin: 12px 0; }
    .total { font-weight: bold; color: #0f766e; }
    .confirm-btn { background: #2563eb; color: white; border: none; padding: 8px 14px; border-radius: 6px; cursor: pointer; }
  `,
})
export class CounterCardComponent {
  // 1. ЗАДЪЛЖИТЕЛЕН ВХОДЕН СИГНАЛ (ако родителят не подаде [title], TypeScript дава грешка!)
  title = input.required<string>();

  // 2. НЕЗАДЪЛЖИТЕЛЕН ВХОДЕН СИГНАЛ със стойност по подразбиране 10
  unitPrice = input<number>(10);

  // 3. ДВУПОСОЧЕН MODEL СИГНАЛ — позволява [(quantity)]="parentCount" в родителя!
  quantity = model<number>(1);

  // 4. ИЗХОДЯЩО СЪБИТИЕ — излъчва крайната сума към родителя при натискане на бутона
  confirmed = output<{ title: string; total: number }>();

  // 5. COMPUTED СИГНАЛ — автоматично преизчислява общата сума при промяна на unitPrice или quantity
  totalPrice = computed(() => this.unitPrice() * this.quantity());

  increment(): void {
    // .update() приема функция със старата стойност и връща новата
    this.quantity.update((prev) => prev + 1);
  }

  decrement(): void {
    if (this.quantity() > 1) {
      this.quantity.update((prev) => prev - 1);
    }
  }

  confirmSelection(): void {
    // Излъчваме събитието нагоре към родителския компонент
    this.confirmed.emit({
      title: this.title(),
      total: this.totalPrice(),
    });
  }
}
```

---

## 2. Родителски Компонент със `signal()` и `effect()` (`order-page.component.ts`)

```ts
// ============================================================================
// Файл 2: src/app/pages/order-page.component.ts (РОДИТЕЛСКИ КОМПОНЕНТ)
// ============================================================================
import { Component, signal, effect } from '@angular/core';
import { CounterCardComponent } from '../components/counter-card.component';

@Component({
  selector: 'app-order-page',
  // Импортираме дъщерния Standalone компонент, за да го ползваме в шаблона
  imports: [CounterCardComponent],
  template: `
    <section>
      <h2>Конфигуратор на поръчка</h2>

      <!--
        1. [title] и [unitPrice] подават данни надолу (Property Binding)
        2. [(quantity)] е двупосочно свързване между родителския сигнал и детето!
        3. (confirmed) слуша за изходящото събитие от детето ($event съдържа подадения обект)
      -->
      <app-counter-card
        [title]="'Лиценз за Cloud Storage'"
        [unitPrice]="25"
        [(quantity)]="selectedLicenses"
        (confirmed)="onOrderConfirmed($event)"
      />

      <p>Избрани лицензи в родителя: {{ selectedLicenses() }}</p>

      @if (lastMessage()) {
        <p class="success-banner">{{ lastMessage() }}</p>
      }
    </section>
  `,
  styles: `
    .success-banner { margin-top: 12px; padding: 10px; background: #dcfce7; color: #166534; border-radius: 6px; }
  `,
})
export class OrderPageComponent {
  // Реактивно състояние в родителя, създадено със signal()
  selectedLicenses = signal<number>(2);
  lastMessage = signal<string>('');

  constructor() {
    // effect() се изпълнява автоматично при старт и при ВСЯКА промяна на selectedLicenses()
    effect(() => {
      const count = this.selectedLicenses();
      console.log(`Потребителят промени броя лицензи на: ${count}`);
      localStorage.setItem('draft_licenses', String(count));
    });
  }

  // Обработва събитието (confirmed), излъчено от CounterCardComponent
  onOrderConfirmed(payload: { title: string; total: number }): void {
    // .set() директно задава нова стойност на сигнала
    this.lastMessage.set(
      `Потвърдена поръчка за "${payload.title}" на стойност ${payload.total} €!`
    );
  }
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 02-00. Angular Signals & Component Communication](02-00-Signals-And-Component-Communication.md) | [➡️ Следваща: 03-00. Services, Dependency Injection & HttpClient](03-00-Services-DI-And-HttpClient.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
