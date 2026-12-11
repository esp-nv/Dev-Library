[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 96. Performance & Rendering Optimization](96-Performance-And-Rendering-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# 📋 97. React & React Native Cheat Sheet

> **Резюме:** Бърз ежедневен справочник с ключовите команди за инициализация и build (Vite, Expo, EAS), съпоставка на React Web и React Native примитивите, основните React Hooks и готови шаблони за TypeScript типизация.

---

## 1. CLI Команди (Vite, Expo & EAS)

* **Нов React Web проект (Vite + TS):** `npm create vite@latest my-app -- --template react-ts`
* **Нов React Native проект (Expo + TS):** `npx create-expo-app@latest my-mobile-app`
* **Стартиране на Expo с изчистване на кеша:** `npx expo start -c`
* **Инсталиране на съвместими с Expo пакети:** `npx expo install expo-secure-store expo-image-picker` *(гарантира точната версия за текущия Expo SDK!)*
* **Генериране на Android APK за тест (EAS):** `eas build --platform android --profile preview`
* **Production Build за магазините:** `eas build --platform all --profile production`

---

## 2. Бърза Съпоставка: React Web срещу React Native

* **Контейнер:** `<div>` $\rightarrow$ `<View>`
* **Текст:** `<p>`, `<span>`, `<h1>` $\rightarrow$ `<Text>` *(задължително за всеки текст!)*
* **Бутон / Докосване:** `<button onClick={fn}>` $\rightarrow$ `<Pressable onPress={fn}>`
* **Текстово поле:** `<input onChange={(e) => setVal(e.target.value)} />` $\rightarrow$ `<TextInput onChangeText={setVal} />`
* **Изображение:** `<img src={url} />` $\rightarrow$ `<Image source={{ uri: url }} style={{ width: 100, height: 100 }} />`
* **Дълъг списък:** `items.map(...)` $\rightarrow$ `<FlatList data={items} keyExtractor={(i) => i.id} renderItem={...} />`
* **Локално хранилище:** `localStorage` $\rightarrow$ `AsyncStorage` (настройки) / `SecureStore` (токени)
* **Flexbox посока по подразбиране:** `row` (хоризонтално) $\rightarrow$ `column` (вертикално)

---

## 3. Справочник на Вградените React Hooks

* **`useState(initial)`:** Локално състояние (`const [count, setCount] = useState(0)`). Ползвайте функционален ъпдейт `setCount(prev => prev + 1)`, когато новата стойност зависи от старата.
* **`useEffect(fn, [deps])`:** Странични ефекти и синхронизация след рендер. Винаги връщайте cleanup функция при таймери, абонаменти и `AbortController`.
* **`useContext(MyContext)`:** Достъп до глобални данни от родителски `<MyContext.Provider>` без Prop Drilling.
* **`useRef(initial)`:** Мутируема референция (`.current`), чиято промяна **не предизвиква ре-рендер** (за DOM/Native референции, таймери и предишни стойности).
* **`useReducer(reducer, initial)`:** Управление на сложно състояние с множество свързани преходи чрез чиста `(state, action) => newState` функция.
* **`useMemo(() => value, [deps])`:** Кешира резултата от тежко изчисление.
* **`useCallback(fn, [deps])`:** Кешира референцията към функция между рендерите.

---

## 4. TypeScript Типизация в React (Cheatsheet)

```tsx
import { ReactNode, ChangeEvent, FormEvent } from 'react';

// Props с деца
interface LayoutProps {
  children: ReactNode;
}

// Събития в React Web
const handleInput = (e: ChangeEvent<HTMLInputElement>) => console.log(e.target.value);
const handleSubmit = (e: FormEvent<HTMLFormElement>) => e.preventDefault();

// State с union тип
const [status, setStatus] = useState<'idle' | 'loading' | 'error'>('idle');
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 96. Performance & Rendering Optimization](96-Performance-And-Rendering-Optimization.md) | [➡️ Следваща: 98. Common Errors, Edge Cases & Fixes](98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
