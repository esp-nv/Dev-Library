[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 08-01. Animations, Mobile Auth & Production Build/Deploy — Syntax](08-01-Syntax-Animations-And-Mobile-Deployment.md) | [➡️ Следваща: 97. React & React Native Cheat Sheet](97-Category-Cheat-Sheet.md)

---

# ⚡ 96. Performance & Rendering Optimization (React & React Native)

> **Резюме:** Пълен инженерен наръчник за оптимизиране на производителността в **React (Web)** и **React Native (Mobile)**. Разглежда кога и как се предизвиква ре-рендер, правилната употреба на **`React.memo`**, **`useMemo`** и **`useCallback`**, избягването на капани с референтната еднаквост в JavaScript, виртуализацията на големи списъци (`FlatList` / `@tanstack/react-virtual`) и профилирането на бавни компоненти.

---

## 1. Защо се Ре-Рендерират Компонентите?

В React един компонент се ре-рендерира в три случая:
1. Променя се неговото собствено състояние (`useState` / `useReducer`).
2. Променя се стойността на `Context`, за който компонентът е абониран (`useContext`).
3. **Ре-рендерира се родителският компонент** (по подразбиране React ре-рендерира цялото поддърво надолу, независимо дали `props` на децата са се променили).

> **Златно правило за оптимизация:** Преди да добавите `memo`, проверете дали не можете да **свалите състоянието по-надолу (State Colocation)** в по-малък дъщерен компонент или да използвате **композиция (`children`)**, при която подадените като `children` елементи не се ре-рендерират при промяна на обвиващия компонент.

---

## 2. Мемоизация: `React.memo`, `useMemo` и `useCallback`

| Инструмент | Какво кешира | Кога има смисъл да се използва |
| :--- | :--- | :--- |
| **`React.memo(Component)`** | Резултата от рендера на целия компонент (прави плитка проверка `Object.is` на `props`) | Тежки компоненти (графики, големи карти, редове в `<FlatList>`), които получават едни и същи `props` при чести рендери на родителя |
| **`useMemo(() => calc(), [deps])`** | **Стойността (резултата)** от скъпо изчисление (сортиране/филтриране на хиляди записи) или стабилна референция към обект/масив | Когато изчислението отнема > 1–2 ms или обектът се подава като `prop` на мемоизиран компонент / в масив на зависимости на `useEffect` |
| **`useCallback(fn, [deps])`** | **Референцията към самата функция** между рендерите | Когато функцията се подава като callback (`onPress`, `onSelect`) на компонент, обвит в `React.memo`, или е зависимост в `useEffect` |

### Практически шаблон за комбинация на трите:
```tsx
import { memo, useMemo, useCallback, useState } from 'react';

interface Item {
  id: string;
  name: string;
  price: number;
}

// 1. Тежък дъщерен елемент, обвит в memo
const ProductRow = memo(function ProductRow({
  item,
  onSelect,
}: {
  item: Item;
  onSelect: (id: string) => void;
}) {
  return (
    <div onClick={() => onSelect(item.id)}>
      {item.name} — {item.price} €
    </div>
  );
});

export function CatalogScreen({ items }: { items: Item[] }) {
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [query, setQuery] = useState('');

  // 2. Кеширане на скъпо филтриране (изпълнява се само при промяна на items или query)
  const filteredItems = useMemo(() => {
    const q = query.toLowerCase();
    return items.filter((item) => item.name.toLowerCase().includes(q));
  }, [items, query]);

  // 3. Стабилна референция към функцията (без нея React.memo на ProductRow губи смисъл!)
  const handleSelect = useCallback((id: string) => {
    setSelectedId(id);
  },);

  return (
    <div>
      <input value={query} onChange={(e) => setQuery(e.target.value)} />
      {filteredItems.map((item) => (
        <ProductRow key={item.id} item={item} onSelect={handleSelect} />
      ))}
    </div>
  );
}
```

---

## 3. Оптимизация на Списъци и Изображения в React Native

1. **Никога не използвайте анонимни inline функции в `renderItem` на `<FlatList>`:** Изнасяйте елемента в отделен компонент с `React.memo`.
2. **Настройки на `<FlatList>` за 60/120 FPS:**
   * `initialNumToRender={10}` — рендерира само първите 10 елемента при отваряне на екрана.
   * `maxToRenderPerBatch={10}` и `windowSize={5}` — ограничава паметта, използвана за елементи извън екрана.
   * `getItemLayout` — ако всички редове имат фиксирана височина (напр. `80px`), подайте `getItemLayout={(_, index) => ({ length: 80, offset: 80 * index, index })}`, за да избегнете динамичното измерване на височината.
   * `removeClippedSubviews={true}` — освобождава нативните изгледи извън екрана при Android.
3. **Оптимизация на изображения:** Използвайте **`expo-image`** вместо стандартния `<Image>` за автоматично дисково и паметово кеширане, blurhash плейсхолдъри и WebP/AVIF поддръжка.

---

## 4. Мрежова и Bundle Оптимизация (Web & Mobile)

* **Code Splitting & Lazy Loading (Web):** Разделяйте големите страници с `React.lazy()` + `<Suspense>`, за да намалите първоначалния JavaScript пакет (Initial Bundle Size).
* **Кеширане на сървърни заявки:** Използвайте **TanStack Query (React Query)** вместо ръчни `useEffect` заявки — получавате автоматично кеширане, дедупликация на еднакви заявки, фоново опресняване и оптимистични обновления (Optimistic UI).
* **Премахване на `console.log` в Production:** В React Native прекомерните `console.log` извиквания забавят сериозно JS нишката; конфигурирайте `babel-plugin-transform-remove-console` за production компилации.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 08-01. Animations, Mobile Auth & Production Build/Deploy — Syntax](08-01-Syntax-Animations-And-Mobile-Deployment.md) | [➡️ Следваща: 97. React & React Native Cheat Sheet](97-Category-Cheat-Sheet.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
