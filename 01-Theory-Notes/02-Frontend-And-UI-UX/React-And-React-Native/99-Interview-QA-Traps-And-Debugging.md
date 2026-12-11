[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 🎯 99. Interview Q&A, Скрити Капани & Debugging

> **Резюме:** Подбрани въпроси за технически интервюта по **React** и **React Native**, класически логически капани (Stale Closures, State Batching, `key` при рендериране) и инструменти за дебъгване.

---

## 1. Въпроси и Отговори за Технически Интервюта

### Q1: Каква е разликата между Virtual DOM и Real DOM, и как работи Reconciliation?
**Отговор:** Real DOM е дървовидната структура на браузъра, чиято директна промяна е скъпа операция (предизвиква Layout/Reflow и Repaint). Virtual DOM е леко представяне на UI дървото като обикновени JavaScript обекти в паметта. При промяна на състоянието React изгражда ново виртуално дърво, сравнява го с предишното чрез алгоритъма за диференциране (**Reconciliation / React Fiber**) и прилага само минималния набор от разлики в реалния DOM (Commit phase).

### Q2: Каква е разликата между Controlled и Uncontrolled компоненти?
**Отговор:** При **Controlled** компонентите React държи стойността в `useState` и я обновява при всяко въвеждане чрез `onChange`, което дава пълен контрол (валидация, форматиране в реално време), но води до ре-рендер при всеки клавиш. При **Uncontrolled** компонентите стойността се съхранява в самия DOM/нативен контрол и се прочита чрез `ref` при изпращане (използва се от React Hook Form за максимална производителност).

### Q3: Как работи React Native под капака и с какво се различава от Cordova/Ionic?
**Отговор:** Cordova и Ionic рендерират уеб страница вътре в скрит браузър (`WebView`). React Native компилира JSX компонентите до **истински нативни UI контроли** (`UIView` в iOS и `android.view.View` в Android). В модерната архитектура на React Native JavaScript кодът се изпълнява върху оптимизирания двигател **Hermes** и комуникира директно с нативния C++ слой чрез **JSI (JavaScript Interface)** и рендерера **Fabric**.

### Q4: Кога да използваме Context API и кога външна библиотека за състояние (Zustand / TanStack Query)?
**Отговор:** Context API е механизъм за **Dependency Injection** (избягване на Prop Drilling), подходящ за рядко променящи се глобални данни като текущ потребител (`AuthContext`), тема или език. Тъй като всяка промяна в стойността на `Provider` ре-рендерира всички консумиращи компоненти, за често променящо се глобално състояние се ползва **Zustand / Redux Toolkit**, а за сървърен кеш и API заявки — **TanStack Query**.

---

## 2. Скрити Капани в React (Logical Traps)

### Капан 1: Stale Closure (Остаряла стойност в затваряне)
```tsx
function CounterTrap() {
  const [count, setCount] = useState(0);

  const handleDelayedIncrement = () => {
    setTimeout(() => {
      // КАПАН: Чете count от момента на клика (0), дори да сте кликнали 5 пъти!
      // setCount(count + 1);

      // РЕШЕНИЕ: Функционален ъпдейт, който винаги получава най-актуалната стойност
      setCount((prev) => prev + 1);
    }, 1000);
  };

  return <button onClick={handleDelayedIncrement}>+1 след 1 сек ({count})</button>;
}
```

### Капан 2: Използване на `key` за умишлено нулиране на състоянието (Reset State)
Вместо да пишете сложен `useEffect`, който занулява формата при смяна на `userId`, просто подайте `key={userId}` на компонента (`<EditProfileForm key={userId} />`). Когато `key` се промени, React третира компонента като изцяло нов и автоматично нулира вътрешното му състояние.

---

## 3. Инструменти за Дебъгване (Debugging Toolkit)

1. **React Developer Tools (Browser Extension):** Позволява инспектиране на компонентното дърво, проверка на текущите `props`, `state` и Hooks на живо, както и записване на **Profiler** сесии (Flamegraph), които показват точно кой компонент е предизвикал ре-рендер и колко милисекунди е отнел.
2. **React Native DevTools (вграден в Expo / Hermes):** Стартира се с натискане на клавиша **`j`** в терминала на Expo. Осигурява Chrome DevTools инспектор за конзолата, мрежовите заявки (Network tab), breakpoints в кода и инспектор на мобилните елементи.
3. **Expo Doctor (`npx expo-doctor`):** Диагностичен инструмент, който автоматично проверява проекта за несъвместими версии на нативни пакети и проблеми в конфигурацията на `app.json`.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
