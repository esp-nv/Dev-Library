[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 06-01. React Native Core, Flexbox & Navigation — Syntax](06-01-Syntax-React-Native-Core-And-Navigation.md) | [➡️ Следваща: 07-01. Mobile State, Persistence & Native Features — Syntax](07-01-Syntax-React-Native-Persistence-And-Native-APIs.md)

---

# 📱 07-00. Mobile State, Persistence, Firebase & Native Features (Теория)

> **Резюме:** За разлика от уеб браузърите, мобилните приложения не разполагат с `localStorage` или `document.cookie`, но пък имат директен достъп до хардуера на устройството. Този урок разглежда стратегиите за **персистиране на данни** на мобилното устройство (`AsyncStorage` срещу криптирания `SecureStore`), интеграцията с **Firebase (Auth & Firestore)** за синхронизация в реално време и жизнения цикъл на **нативните разрешителни (Permissions)** при работа с камера, геолокация и Push известия.

---

## 1. Локално Съхранение на Данни (Data Persistence) на Мобилни Устройства

Глобалното състояние в паметта (Context API, Redux Toolkit, Zustand) се изтрива при затваряне на приложението от операционната система. За трайно запазване на данни на телефона се използват два основни слоя:

| Механизъм | Какво представлява | Сигурност и ограничения | Кога се използва |
| :--- | :--- | :--- | :--- |
| **`AsyncStorage`** (`@react-native-async-storage/async-storage`) | Асинхронно key-value хранилище (аналог на `localStorage` в уеб) | **Не е криптирано**; съхранява само низове (`JSON.stringify`) | Потребителски настройки (тема, език), офлайн кеш, чернови |
| **`SecureStore`** (`expo-secure-store`) | Използва хардуерния **iOS Keychain** и **Android Keystore** | **Хардуерно криптирано**; ограничено до ~2 KB на ключ | JWT Access / Refresh токени, API ключове, биометрични маркери |
| **SQLite / WatermelonDB** | Локална релационна база данни на устройството | Бързи SQL заявки и индекси | Приложения с голям обем офлайн данни (каталози, бележки, задачи) |

---

## 2. Интеграция с Бекенд Услуги (Firebase Auth & Cloud Firestore)

При мобилни приложения без собствен custom сървър, **Firebase** често се използва като Backend-as-a-Service (BaaS):
* **Firebase Authentication:** Управлява регистрацията, входа и автоматичното опресняване на потребителската сесия чрез слушателя `onAuthStateChanged()`.
* **Cloud Firestore:** NoSQL документна база данни с **вградена офлайн поддръжка** и слушатели в реално време (`onSnapshot`), които автоматично обновяват UI компонентите при промяна на данните в облака.

---

## 3. Жизнен Цикъл на Разрешителните (Permissions Lifecycle)

iOS и Android строго защитават поверителността на потребителя — достъпът до камера, микрофон, галерия, GPS и нотификации е забранен по подразбиране. Всяка работа с хардуерна функция следва три задължителни стъпки:

1. **Проверка на текущия статус (`getPermissionsAsync`):** Проверява дали потребителят вече е дал разрешение (`granted`), отказал го е (`denied`) или все още не е питан (`undetermined`).
2. **Искане на разрешение с контекст (`requestPermissionsAsync`):** Показва системния диалог. Добра практика е преди системния прозорец да обясните на потребителя *защо* ви трябва камерата или локацията.
3. **Graceful Degradation (Обработка при отказ):** Ако потребителят откаже достъп (`status !== 'granted'`), приложението **не трябва да крашва** — вместо това показва информативно съобщение и бутон за отваряне на системните настройки (`Linking.openSettings()`).

---

## 4. Как Работят Push Известията (Push Notifications)?

1. При стартиране приложението иска разрешение за нотификации и регистрира устройството в **APNs** (Apple Push Notification service) или **FCM** (Firebase Cloud Messaging), получавайки уникален **Expo Push Token**.
2. Приложението изпраща този токен към вашия бекенд сървър, където той се записва срещу ID-то на потребителя.
3. Когато настъпи събитие (напр. ново съобщение или статус на поръчка), бекендът изпраща заявка до Expo Push API / FCM с токена на получателя, а операционната система доставя известието дори когато приложението е напълно затворено.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 06-01. React Native Core, Flexbox & Navigation — Syntax](06-01-Syntax-React-Native-Core-And-Navigation.md) | [➡️ Следваща: 07-01. Mobile State, Persistence & Native Features — Syntax](07-01-Syntax-React-Native-Persistence-And-Native-APIs.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
