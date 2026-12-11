[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 05-01. Unit & Component Testing — Syntax](05-01-Syntax-React-Testing.md) | [➡️ Следваща: 06-01. React Native Core, Flexbox & Navigation — Syntax](06-01-Syntax-React-Native-Core-And-Navigation.md)

---

# 📱 06-00. React Native Core, Flexbox Layout & Navigation (Теория)

> **Резюме:** В **React Native** не съществува браузър или HTML DOM — вашите JSX компоненти се картографират директно към нативните UI елементи на iOS (`UIKit`) и Android (`Android View`). Този урок разглежда основните визуални примитиви (`View`, `Text`, `Pressable`, `FlatList`), ключовите разлики в **Flexbox** лейаута на мобилни устройства (`flexDirection: 'column'` по подразбиране, липса на CSS наследяване), **Safe Area** зоните (Notch / Dynamic Island) и архитектурата на мобилната навигация с **React Navigation / Expo Router**.

---

## 1. Web (React DOM) срещу Mobile (React Native)

| Аспект | React DOM (Web) | React Native (iOS & Android) |
| :--- | :--- | :--- |
| **Контейнери** | `<div>`, `<section>`, `<main>` | **`<View>`** (основен градивен блок) |
| **Текст** | Може да стои директно в `<div>` или `<p>`, `<span>` | **Всякакъв текст задължително се обвива в `<Text>`** (иначе хвърля грешка при изпълнение!) |
| **Скролиране** | Браузърът скролира страницата автоматично | `<View>` НЕ скролира; ползва се **`<ScrollView>`** (за малки екрани) или **`<FlatList>`** (за дълги списъци) |
| **Интерактивност** | `<button>`, `onClick` | **`<Pressable>`** (или `<TouchableOpacity>`), събитие **`onPress`** |
| **Потребителски вход** | `<input onChange={...} />` | **`<TextInput onChangeText={...} />`** |
| **Стилизиране** | CSS файлове, класове, наследяване на шрифт/цвят | **`StyleSheet.create({})`** (JS обекти), **няма CSS наследяване** между `<View>` и `<Text>` |
| **Мерни единици** | `px`, `rem`, `em`, `vh`, `vw` | **Density-Independent Pixels (dp)** — числа без мерна единица (`padding: 16`) или проценти (`'50%'`) |

---

## 2. Особености на Flexbox и Layout в React Native

В React Native **Flexbox** е основният модел за подредба и всеки `<View>` е flex контейнер по подразбиране (`display: 'flex'`), но с три критични разлики спрямо уеб:

1. **`flexDirection: 'column'` по подразбиране:** В уеб основната ос (`main axis`) е хоризонтална (`row`), докато на мобилните екрани е **вертикална (`column`)**. Това означава, че `justifyContent` подрежда елементите от горе надолу, а `alignItems` — от ляво надясно.
2. **`flex: 1` вместо `height: '100%'`:** Свойството `flex: 1` казва на компонента да заеме цялото налично свободно пространство в родителя си.
3. **Safe Area и Клавиатурата:** Модерните телефони имат изрези за камерата (Notch / Dynamic Island), системни статус ленти и долни ленти за жестове. Затова основният екран се обвива в **`<SafeAreaView>`** (от `react-native-safe-area-context`), а формите с входни полета — в **`<KeyboardAvoidingView>`**, за да не скрива софтуерната клавиатура бутона за изпращане.

---

## 3. Защо `<FlatList>` е Задължителен за Списъци?

* **`<ScrollView>`** рендерира **всички** свои дъщерни елементи наведнъж в паметта, дори ако има 1000 записа извън екрана — това води до висок разход на RAM и насичане.
* **`<FlatList>`** използва **виртуализация (Windowing)** — рендерира само елементите, които са видими на екрана в момента (плюс малък буфер), и рециклира клетките при скролиране, осигурявайки гладки 60/120 FPS.

---

## 4. Архитектура на Мобилната Навигация (React Navigation)

В мобилните приложения липсва адресна лента на браузър. Вместо нея **React Navigation** (и изграденият върху него **Expo Router**) управлява навигацията чрез нативни навигационни модели:

1. **Native Stack Navigator (`createNativeStackNavigator`):** Подрежда екраните като тесте карти (Push / Pop) с нативни преходи за iOS (плъзгане отдясно наляво + жест за връщане назад) и Android.
2. **Bottom Tab Navigator (`createBottomTabNavigator`):** Долна лента с табове за основните секции на приложението (напр. *Начало*, *Търсене*, *Профил*), като всеки таб може да съдържа собствен вложен Stack Navigator.
3. **Drawer Navigator:** Странично изтеглящо се меню за допълнителни настройки и секции.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 05-01. Unit & Component Testing — Syntax](05-01-Syntax-React-Testing.md) | [➡️ Следваща: 06-01. React Native Core, Flexbox & Navigation — Syntax](06-01-Syntax-React-Native-Core-And-Navigation.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture

