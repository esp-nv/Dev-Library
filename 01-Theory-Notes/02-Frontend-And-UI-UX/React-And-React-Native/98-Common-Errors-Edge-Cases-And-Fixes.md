[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 97. React & React Native Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

---

# 🛠️ 98. Common Errors, Edge Cases & Fixes

> **Резюме:** Каталог на най-честите грешки при разработка на **React** и **React Native** приложения, точните причини за възникването им и готови решения.

---

## 1. `Error: Text strings must be rendered within a <Text> component` (React Native)

* **Причина:** В React Native сте поставили свободен текст или променлива директно вътре в `<View>`, или сте използвали `{count && <Text>...</Text>}`, когато `count === 0` (React рендерира числото `0` директно в `<View>`, което хвърля фатална грешка!).
* **Решение:** Винаги обвивайте текста в `<Text>` и използвайте изрична булева проверка при условно рендериране:
```tsx
// ГРЕШНО (ако items.length === 0, рендерира 0 в <View> и крашва!):
<View>{items.length && <Text>Има елементи</Text>}</View>

// ПРАВИЛНО:
<View>{items.length > 0 && <Text>Има елементи</Text>}</View>
```

---

## 2. Безкраен цикъл в `useEffect` (`Maximum update depth exceeded`)

* **Причина:** В `useEffect` викате `setState`, но сте пропуснали масива със зависимости `[]` или сте сложили в него обект/масив/функция, които се създават наново при всеки рендер (`{ page: 1 } !== { page: 1 }`).
* **Решение:** Подавайте само примитивни стойности в зависимостите или мемоизирайте обекта/функцията с `useMemo` / `useCallback`.

---

## 3. Директна мутация на State (UI не се обновява)

* **Причина:** Променяте обект или масив на място (`user.age = 25; setUser(user);`). React сравнява референциите с `Object.is()`, вижда същия адрес в паметта и пропуска рендера.
* **Решение:** Винаги създавайте нова референция: `setUser((prev) => ({ ...prev, age: 25 }))`.

---

## 4. `Rendered more hooks than during the previous render`

* **Причина:** Извикали сте `useState` или `useEffect` след условен `if (...) return null;` или вътре в условие.
* **Решение:** Преместете всички Hooks в самото начало на компонента, преди всякакви `if` проверки и `return` оператори.

---

## 5. Клавиатурата скрива входните полета на мобилно устройство

* **Причина:** На iOS и Android софтуерната клавиатура изскача върху долната половина на екрана.
* **Решение:** Обвийте екрана в `<KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : 'height'}>` и използвайте `<ScrollView keyboardShouldPersistTaps="handled">`, за да може бутонът за изпращане да сработи с първото докосване, без първо да се затваря клавиатурата.

---

## 6. Бял екран след Refresh (`F5`) на вътрешен маршрут в Production (SPA)

* **Причина:** Потребителят отваря директно `https://site.com`, а уеб сървърът търси физическа папка `/profile` и връща `404 Not Found`.
* **Решение:** Добавете SPA Fallback правило на хостинга/сървъра (напр. `try_files $uri /index.html;` в Nginx или `vercel.json` rewrite към `/index.html`).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 97. React & React Native Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
