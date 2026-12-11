[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 04-01. Angular Router, Route Guards & Reactive Forms — Syntax](04-01-Syntax-Router-Guards-And-Reactive-Forms.md) | [➡️ Следваща: 97. Modern Angular Cheat Sheet](97-Category-Cheat-Sheet.md)

---

# ⚡ 96. Performance, Zoneless Change Detection & `@defer` Blocks (Angular)

> **Резюме:** Пълен наръчник за максимална производителност в модерния **Angular**: активиране на **`ChangeDetectionStrategy.OnPush`** и **Zoneless** режим със Signals, мързеливо зареждане на отделни части от екрана с вградените **`@defer`** блокове и оптимизация на изображения с директивата **`NgOptimizedImage` (`ngSrc`)**.

---

## 1. `ChangeDetectionStrategy.OnPush` & Zoneless Angular със Signals

В класическия Angular библиотеката `Zone.js` проверяваше **цялото дърво на компонентите** отгоре надолу при всяко кликване, таймер или HTTP отговор.
* Когато използвате **Signals** и добавите **`changeDetection: ChangeDetectionStrategy.OnPush`** в декоратора `@Component`, Angular проверява и пререндерира компонента **единствено когато**:
  1. Се промени стойността на **Signal**, прочетен в неговия шаблон.
  2. Се промени входен **`input()`** параметър.
  3. В самия компонент се задейства DOM събитие (`(click)`).

```ts
import { Component, ChangeDetectionStrategy, signal } from '@angular/core';

@Component({
  selector: 'app-fast-counter',
  // Винаги добавяйте OnPush при нови компоненти — спестява до 80% излишни проверки!
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<button (click)="count.update(n => n + 1)">Брой: {{ count() }}</button>`,
})
export class FastCounterComponent {
  count = signal(0);
}
```

---

## 2. Мързеливо Зареждане на Секции със `@defer` (Deferrable Views)

Докато `loadComponent` в Router зарежда мързеливо цели страници, вграденият блок **`@defer`** ви позволява да отложите изтеглянето на тежки компоненти (напр. секция с коментари, интерактивна карта или графика) вътре в самата страница, докато потребителят не скролира до тях (`on viewport`) или не кликне:

```html
<section>
  <h1>Основна статия (зарежда се веднага)</h1>
  <p>Текстът на статията е видим на 0-вата милисекунда...</p>

  <!-- Тежкият компонент <app-comments-section /> ще се изтегли от сървъра
       ЧАК когато потребителят скролира до тази секция (on viewport)! -->
  @defer (on viewport) {
    <app-comments-section />
  } @placeholder {
    <!-- Вижда се преди потребителят да е скролирал дотук -->
    <div class="h-32">Скролирайте надолу, за да заредите коментарите...</div>
  } @loading (minimum 300ms) {
    <!-- Вижда се докато браузърът тегли JS файла на коментарите -->
    <p>Зареждане на коментарите...</p>
  } @error {
    <p>Възникна грешка при зареждане на секцията.</p>
  }
</section>
```

---

## 3. Оптимизация на Изображения с `NgOptimizedImage` (`ngSrc`)

Вместо обикновения HTML атрибут `src`, Angular предлага директивата **`NgOptimizedImage`** (аналог на `<Image>` в Next.js), която автоматично добавя `loading="lazy"`, генерира адаптивни размери (`srcset`) и предупреждава, ако главната снимка на страницата няма атрибут **`priority`**:

```ts
import { Component } from '@angular/core';
import { NgOptimizedImage } from '@angular/common';

@Component({
  selector: 'app-hero-banner',
  imports: [NgOptimizedImage],
  template: `
    <!-- priority зарежда главния банер веднага (добро LCP); width и height пазят от подскачане -->
    <img ngSrc="/assets/hero.webp" width="1200" height="500" priority alt="Главен банер" />
  `,
})
export class HeroBannerComponent {}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 04-01. Angular Router, Route Guards & Reactive Forms — Syntax](04-01-Syntax-Router-Guards-And-Reactive-Forms.md) | [➡️ Следваща: 97. Modern Angular Cheat Sheet](97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
