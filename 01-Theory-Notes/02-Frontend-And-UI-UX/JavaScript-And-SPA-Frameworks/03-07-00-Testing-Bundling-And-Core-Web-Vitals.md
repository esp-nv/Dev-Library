[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-06-01. React Hook Form, Reactive Forms & Zod — Syntax](03-06-01-Syntax-Forms-Validation-And-Frontend-Security.md) | [➡️ Следваща: 03-07-01. Vitest, Testing Library & Performance — Syntax](03-07-01-Syntax-Testing-Bundling-And-Performance.md)

---

# ⚛️ 03-07-00. Testing, Bundling & Core Web Vitals (Теория)

> **Резюме:** Готовността на едно SPA приложение за продукция се измерва чрез неговата надеждност (автоматизирани тестове) и скорост за крайния потребител. Този урок разглежда **Testing Trophy модела** във фронтенда (**Vitest**, **Testing Library**, **MSW**, **Playwright**), процеса на пакетиране (**Tree Shaking**, **Code Splitting**, **Minification**) и трите ключови метрики на **Google Core Web Vitals (LCP, INP, CLS)**.

---

## 1. Стратегия за Тестване: The Testing Trophy

В съвременния фронтенд класическата тестова пирамида е заменена от **Testing Trophy**, при който най-голяма възвръщаемост носят **интеграционните компонентни тестове**:

```text
        /  E2E  \          ──▶ Playwright / Cypress (реален браузър, критични бизнес потоци)
       /---------\
      /Integration\        ──▶ Testing Library + Vitest + MSW (рендериране на компоненти като потребител)
     /-------------\
    /   Unit Tests  \      ──▶ Vitest (чисти помощни функции, валидатори, форматиране)
   /-----------------\
  /  Static Analysis  \    ──▶ TypeScript + ESLint (улавяне на типови и синтактични грешки в редактора)
```

### Философията на Testing Library:
* **Тествайте поведението, НЕ вътрешната имплементация:** Никога не проверявайте вътрешни имена на state променливи или CSS класове. Търсете елементите така, както ги вижда потребителят и екранният четец — чрез достъпни ARIA роли (`getByRole('button', { name: /запази/i })`), етикети (`getByLabelText`) и видим текст (`getByText`).
* **Mock Service Worker (MSW):** Вместо да презаписвате глобалния `fetch`, MSW прехваща мрежовите заявки на ниво Service Worker / Node Interceptor, позволявайки да тествате реалния HTTP слой, loading състоянията и грешките (`500`).

---

## 2. Production Bundling & Оптимизация на Пакета

Когато изпълните `npm run build` (Vite / Rollup / esbuild), изходният TypeScript/JSX код преминава през няколко критични оптимизации:

1. **Tree Shaking (Dead Code Elimination):** Статичен анализ на ES модулите (`import` / `export`), който премахва неизползваните функции и библиотеки от крайния `.js` файл. *(Изисква модулите да са написани с ES `import/export`, а не CommonJS `require()`.)*
2. **Code Splitting (Разделяне на кода):** Разбиване на един монолитен `bundle.js` (от 2 MB) на малки парчета (**Chunks**), зареждани при поискване:
   * **Route-based splitting:** Всеки маршрут се зарежда чак при отварянето му.
   * **Component-based splitting:** Тежки компоненти (напр. PDF генератор, Rich Text Editor, 3D карта) се зареждат мързеливо чрез `React.lazy()` + `<Suspense>` или Angular `@defer`.
3. **Asset Hashing (Cache Busting):** Генерираните файлове получават хеш от съдържанието си в името (`index-B8x9kL2a.js`). Това позволява агресивно кеширане в браузъра (`Cache-Control: max-age=31536000, immutable`), като при нов deploy хешът се променя и потребителите веднага получават новата версия.

---

## 3. Core Web Vitals (Метрики за Реална Производителност)

**Core Web Vitals** са трите стандартизирани метрики на Google, измерващи реалното потребителско изживяване (и влияещи директно върху SEO класирането):

| Метрика | Какво измерва | Добра цел | Основни причини за влошаване и решения |
| :--- | :--- | :--- | :--- |
| **LCP** *(Largest Contentful Paint)* | Времето за зареждане на най-големия видим елемент на екрана (Hero снимка или заглавие) | **$\le 2.5\text{ s}$** | Големи неоптимизирани снимки (ползвайте **WebP/AVIF** + `fetchpriority="high"`), бавен API отговор, блокиращ JS |
| **INP** *(Interaction to Next Paint)* | Времето за реакция на интерфейса при потребителско действие (клик, писане, докосване) | **$\le 200\text{ ms}$** | Тежки синхронни изчисления на главната нишка (изнесете ги в **Web Worker** или използвайте виртуализация на списъци) |
| **CLS** *(Cumulative Layout Shift)* | Визуалната стабилност — колко неочаквано „подскачат“ елементите по време на зареждане | **$\le 0.1$** | Снимки и реклами без зададени `width` и `height` атрибути; динамично вмъкване на банери над вече зареден текст |

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-06-01. React Hook Form, Reactive Forms & Zod — Syntax](03-06-01-Syntax-Forms-Validation-And-Frontend-Security.md) | [➡️ Следваща: 03-07-01. Vitest, Testing Library & Performance — Syntax](03-07-01-Syntax-Testing-Bundling-And-Performance.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
