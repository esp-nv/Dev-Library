[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-07-01. Vitest, Testing Library & Performance — Syntax](03-07-01-Syntax-Testing-Bundling-And-Performance.md) | [➡️ Следваща: 03-97. Category Cheat Sheet](03-97-Category-Cheat-Sheet.md)

---

# ⚛️ 03-96. Performance & Rendering Optimization

> **Резюме:** Оптимизацията на съвременните SPA приложения се фокусира върху три основни направления: минимизиране на излишните ре-рендери на компонентното дърво, поддържане на главната нишка на браузъра (Main Thread) свободна при работа с големи набори от данни (**List Virtualization** и **Web Workers**) и намаляване на размера на JavaScript пакета (**Bundle Size Optimization**).

---

## 1. Предотвратяване на Излишни Ре-рендери

По подразбиране в React, когато родителски компонент се ре-рендерира, той ре-рендерира рекурсивно **всички свои дъщерни компоненти**, дори техните `props` да не са се променили. Преди да прибегнете до мемоизация (`React.memo`, `useMemo`, `useCallback`), приложете два структурни шаблона с нулев overhead:

1. **State Colocation (Дръжте състоянието близо до мястото, където се ползва):** Ако само една търсачка или модал ползва даден `useState`, преместете това състояние вътре в самия компонент, вместо да го държите в корена `App`.
2. **Children Composition Pattern (Подаване като `children`):** Когато обвиете тежко дърво от компоненти в компонент със състояние (напр. `<ScrollTracker><HeavyContent /></ScrollTracker>`), промяната на скрол позицията в `ScrollTracker` **не ре-рендерира** `HeavyContent`, защото `children` референцията идва от по-високо ниво и остава непроменена.
3. **Angular `OnPush` + Signals:** В Angular винаги задавайте `changeDetection: ChangeDetectionStrategy.OnPush` и четете данните чрез Signals (`signal()`, `computed()`, `input()`), за да маркирате за обновяване единствено засегнатия компонент.

---

## 2. List Virtualization (Виртуализация на Дълги Списъци)

Рендерирането на 5 000 или 10 000 DOM възела едновременно в таблица или списък замразява браузъра и изразходва стотици мегабайти RAM.

* **Как работи Виртуализацията (`@tanstack/react-virtual`, `@angular/cdk/scrolling`):** В DOM дървото се рендерират **само видимите в прозореца (Viewport) 15–20 елемента** плюс малък буфер отгоре и отдолу. При скролиране библиотеката рециклира DOM елементите и променя техния `transform: translateY(...)` и съдържание.
* **Резултат:** Списък от 100 000 записа се скролира плавно с **60 FPS** и константна памет.

---

## 3. Web Workers за CPU-Интензивни Задачи

Браузърът изпълнява JavaScript, CSS изчисленията и рендерирането на интерфейса на **една и съща главна нишка (Main Thread)**. Тежки операции (парсване на големи Excel/CSV файлове, криптиране, сложни филтрации или обработка на изображения) блокират нишката и правят страницата неотзивчива (влошават **INP**).

* **Решение:** Изнесете тежките изчисления във фонова нишка чрез **`new Worker(new URL('./worker.ts', import.meta.url))`**. Комуникацията става асинхронно чрез `postMessage()` и `onmessage`, оставяйки интерфейса напълно плавен.

---

## 4. Bundle Size & Network Оптимизации

| Проблем | Инженерно решение |
| :--- | :--- |
| **Тежки библиотеки за дати/помощници** (`moment.js` ~300 KB) | Заменете ги с модерни Tree-Shakeable алтернативи (`date-fns`, `dayjs`, или вградения браузърен `Intl.DateTimeFormat`) |
| **Импортиране на цели пакети с икони** | Използвайте именувани импорти (`import { Search } from 'lucide-react'`) и проверявайте размера с `rollup-plugin-visualizer` |
| **Waterfall при зареждане на данни** | Стартирайте независимите заявки паралелно (`Promise.all` или паралелни `useQuery`), вместо дъщерният компонент да чака родителят да приключи |
| **Нестабилни референции в Context** | Разделете големия Context на отделни контексти (напр. `AuthStateContext` и `AuthActionsContext`) или използвайте **Zustand** |

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-07-01. Vitest, Testing Library & Performance — Syntax](03-07-01-Syntax-Testing-Bundling-And-Performance.md) | [➡️ Следваща: 03-97. Category Cheat Sheet](03-97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
