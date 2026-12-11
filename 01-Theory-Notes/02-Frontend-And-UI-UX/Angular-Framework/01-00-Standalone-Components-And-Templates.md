[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 00-Intro. Modern Angular Architecture](00-Intro-Angular-Architecture.md) | [➡️ Следваща: 01-01. Standalone Components & Templates — Syntax](01-01-Syntax-Standalone-Components-And-Templates.md)

---

# 🅰️ 01-00. Standalone Components, Templates & Control Flow (Теория)

> **Резюме:** В съвременния Angular всеки визуален елемент е **Standalone Component** — самостоятелен TypeScript клас, декориран с **`@Component({ ... })`**, който носи собствен HTML шаблон и капсулирани CSS стилове. В шаблоните използваме четирите посоки на свързване на данни (Data Binding) и новия, светкавично бърз вграден синтаксис за управление на потока (**`@if`**, **`@for`**, **`@switch`**).

---

## 1. Анатомия на Един Standalone Component

Когато създадете компонент чрез Angular CLI (`ng generate component user-card`), той се състои от три логически части (които могат да бъдат в отделни файлове `.ts`, `.html`, `.css` или в един `.ts` файл при по-малки компоненти):
1. **`selector: 'app-user-card'`:** Името на персонализирания HTML таг, с който вграждате компонента в други шаблони (`<app-user-card></app-user-card>`).
2. **`imports: [...]`:** Масив от други Standalone компоненти, директиви или Pipes (напр. `FormsModule`, `CurrencyPipe`), които този конкретен шаблон използва.
3. **`templateUrl` (или `template`) & `styleUrl` (или `styles`):** Връзката към визуалния шаблон и локалните стилове (които по подразбиране са изолирани само за този компонент — *View Encapsulation*).

---

## 2. Четирите Вида Data Binding в Angular Шаблоните

За разлика от React (който ползва само `{ ... }`), Angular има изключително ясен и четим синтаксис със скоби, който веднага показва в каква посока текат данните:

| Тип на свързване | Синтаксис | Посока на данните | Пример | Аналог в Blazor / Vue |
| :--- | :--- | :--- | :--- | :--- |
| **1. Interpolation** | `{{ value }}` | Компонент $\rightarrow$ HTML (Текст) | `<h1>{{ title }}</h1>` | `@title` / `{{ title }}` |
| **2. Property Binding** | `[property]="value"` | Компонент $\rightarrow$ HTML Атрибут | `<button [disabled]="isBusy">` | `disabled="@isBusy"` / `:disabled` |
| **3. Event Binding** | `(event)="handler()"` | HTML Събитие $\rightarrow$ Компонент | `<button (click)="save()">` | `@onclick="Save"` / `@click` |
| **4. Two-Way Binding** | `[(ngModel)]="prop"` | Компонент $\leftrightarrow$ HTML Input | `<input [(ngModel)]="name">` | `@bind="name"` / `v-model` |

> **Запомнете лесно ("Banana in a Box"):** Комбинацията **`[()]`** прилича на банан в кутия (`[ ( ) ]`) и обединява едновременно подаване на стойност надолу `[ngModel]` и слушане за промяна нагоре `(ngModelChange)`.

---

## 3. Вграден Control Flow (`@if`, `@for`, `@switch`) & Pipes (`|`)

Модерният Angular вгражда условните конструкции и циклите директно в компилатора на шаблоните (изключително близко до **ASP.NET Razor** синтаксиса):
* **`@if (condition) { ... } @else if (...) { ... } @else { ... }`:** Чисто условно рендериране без допълнителни `<ng-template>` тагове.
* **`@for (item of items; track item.id) { ... } @empty { ... }`:**
  * Ключовата дума **`track`** е **задължителна**! Тя казва на Angular по кое уникално поле (`item.id`) да разпознава елементите при сортиране или изтриване, което прави рендерирането изключително бързо.
  * Вграденият блок **`@empty`** автоматично се показва, когато масивът е празен (без да пишете отделен `@if (items.length === 0)`!).
* **Pipes (`|`):** Служат за визуално форматиране на стойности директно в шаблона — например `{{ createdAt | date:'dd.MM.yyyy' }}` или `{{ price | currency:'EUR' }}`.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🅰️ Angular](README.md) | [⬅️ Предишна: 00-Intro. Modern Angular Architecture](00-Intro-Angular-Architecture.md) | [➡️ Следваща: 01-01. Standalone Components & Templates — Syntax](01-01-Syntax-Standalone-Components-And-Templates.md)

© 2026 Dev-Library / 🅰️ Modern Angular Architecture
