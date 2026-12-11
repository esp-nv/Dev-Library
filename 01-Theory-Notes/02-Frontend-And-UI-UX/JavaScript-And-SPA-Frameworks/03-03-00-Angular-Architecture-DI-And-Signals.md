[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-02-01. React Hooks & Rendering — Syntax](03-02-01-Syntax-React-Core-Hooks-And-Virtual-DOM.md) | [➡️ Следваща: 03-03-01. Angular Signals & RxJS — Syntax](03-03-01-Syntax-Angular-Architecture-DI-And-Signals.md)

---

# ⚛️ 03-03-00. Angular Architecture, DI & Signals (Теория)

> **Резюме:** За разлика от React (който е минималистична UI библиотека), **Angular** е цялостен, структуриран Enterprise фреймуърк с вградени маршрутизация, HTTP клиент, форми и Dependency Injection. Този урок разглежда модерната **Standalone архитектура** (без `NgModules`), йерархичната система за **Dependency Injection (`inject()`)**, революцията в **Change Detection (Zone.js срещу Zoneless Signals)** и реактивните потоци с **RxJS**.

---

## 1. Standalone Архитектура (Modern Angular 17–21+)

В по-старите версии на Angular всеки компонент трябваше да бъде регистриран в `NgModule` (`declarations`, `imports`, `exports`), което усложняваше структурата и Lazy Loading-а. В съвременния Angular **Standalone Components** са стандартът по подразбиране:

* **Самостоятелни единици:** Всеки компонент, директива или pipe носи собствените си зависимости директно в масива `imports: [...]` на декоратора `@Component`.
* **Вграден Control Flow синтаксис:** Вместо структурните директиви `*ngIf` и `*ngFor`, шаблоните използват вградените блокове **`@if`**, **`@for` (с задължителен `track`)** и **`@switch`**, които са по-бързи, типизирани и не изискват импортиране на `CommonModule`.
* **`@defer` (Deferrable Views):** Позволява декларативно мързеливо зареждане (Lazy Loading) на тежки компоненти директно в HTML шаблона (напр. `@defer (on viewport)` зарежда графика едва когато потребителят скролне до нея).

---

## 2. Йерархичен Dependency Injection (DI)

**Dependency Injection** е ядрото на архитектурата на Angular. Вместо компонентите сами да създават инстанции на сървиси (`new ApiService()`), те ги заявяват от DI контейнера чрез функцията **`inject()`** (или през конструктора):

* **`providedIn: 'root'` (Singleton):** Създава една споделена инстанция на сървиса за цялото приложение. Освен това позволява **Tree-Shaking** — ако сървисът не се използва никъде, компилаторът го премахва от крайния JS пакет.
* **Component-level Providers:** Ако регистрирате сървис в `providers: [LocalStateService]` на конкретен компонент, Angular създава отделна инстанция за този компонент и неговите дъщерни елементи, която се унищожава автоматично при премахване на компонента от DOM.

---

## 3. Change Detection: Zone.js срещу Signals

За да знае кога да обнови DOM-а, Angular исторически разчиташе на библиотеката **`Zone.js`**, която прихващаше (monkey-patching) всички асинхронни браузърни събития (`click`, `setTimeout`, `fetch`) и стартираше проверка от корена надолу по дървото на компонентите.

Модерният Angular въвежда **Signals** и **Zoneless Change Detection**:

| Механизъм | Принцип на работа | Производителност |
| :--- | :--- | :--- |
| **Zone.js (Default)** | При всяко събитие проверява целия компонентен граф от горе до долу | По-висок overhead при големи приложения с чести събития |
| **OnPush + Signals (Zoneless)** | Сигналът знае точно кои шаблони четат стойността му и маркира **само засегнатия компонент** за обновяване | **Fine-Grained Reactivity** — нулеви излишни проверки и по-малък bundle без `Zone.js` |

### Трите стълба на Angular Signals:
1. **`signal(initialValue)`:** Обвивка около стойност, която уведомява потребителите си при промяна (`.set()`, `.update()`).
2. **`computed(() => ...)`:** Декларативен производен сигнал, който се преизчислява **мързеливо (lazy)** и се мемоизира автоматично, само когато някой от вътрешните му сигнали се промени.
3. **`effect(() => ...)`:** Страничен ефект (напр. синхронизация с `localStorage` или Canvas API), който се изпълнява автоматично при промяна на сигналите, прочетени вътре в него.

---

## 4. Signals срещу RxJS (Кога кое се използва?)

В модерния Angular **Signals** и **RxJS** не се изключват взаимно, а се допълват чрез `toSignal()` и `toObservable()`:

* **Използвайте Signals за синхронно състояние на UI:** броячи, отворен/затворен модал, филтрирана таблица, входни параметри (`input()`), изчисляеми стойности (`computed()`).
* **Използвайте RxJS за асинхронни потоци от събития във времето:** HTTP заявки (`HttpClient`), WebSockets, сложни координации като търсене с изчакване и отмяна на стари заявки (`debounceTime` + `distinctUntilChanged` + `switchMap`).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-02-01. React Hooks & Rendering — Syntax](03-02-01-Syntax-React-Core-Hooks-And-Virtual-DOM.md) | [➡️ Следваща: 03-03-01. Angular Signals & RxJS — Syntax](03-03-01-Syntax-Angular-Architecture-DI-And-Signals.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
