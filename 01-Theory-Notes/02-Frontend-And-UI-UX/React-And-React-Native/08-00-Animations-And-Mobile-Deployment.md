[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 07-01. Mobile State, Persistence & Native Features — Syntax](07-01-Syntax-React-Native-Persistence-And-Native-APIs.md) | [➡️ Следваща: 08-01. Animations, Mobile Auth & Production Build/Deploy — Syntax](08-01-Syntax-Animations-And-Mobile-Deployment.md)

---

# 📱 08-00. Animations, Mobile Auth & Production Build/Deploy (Теория)

> **Резюме:** Гладките 60/120 FPS анимации, сигурната автентикация и правилното компилиране са това, което отличава професионалното мобилно приложение от прототипа. Този урок разглежда как работят **JS Thread срещу UI Thread** при анимациите (`Animated` с `useNativeDriver: true` и `react-native-reanimated`), как се изгражда **Mobile Auth Stack** с условно рендериране на екрани и как се пакетира и публикува приложението за **App Store (iOS)** и **Google Play (Android)** чрез **Expo Application Services (EAS)**.

---

## 1. Архитектура на Мобилните Анимации (JS Thread срещу UI Thread)

В React Native кодът се изпълнява върху две основни нишки:
* **JavaScript Thread:** Изпълнява вашата React бизнес логика, `useState`, API заявки и изчисления.
* **Native UI Thread (Main Thread):** Отрисува нативните компоненти на екрана на телефона.

Ако анимацията се изчислява стъпка по стъпка в JS нишката и в същия момент приложението парсва голям JSON отговор, анимацията ще насича (Frame Drops). Решението е анимацията да се прехвърли изцяло на **Native UI Thread**:

1. **Вградено `Animated` API + `useNativeDriver: true`:** Сериализира конфигурацията на анимацията предварително към нативния слой. Поддържа свойства, ускорявани от GPU (`transform`: `translateX`, `translateY`, `scale`, `rotate` и `opacity`), но **не поддържа** layout свойства като `width`, `height`, `top` или `backgroundColor`.
2. **React Native Reanimated (Worklets):** Съвременният индустриален стандарт за сложни анимации и жестове (`react-native-gesture-handler`). Компилира специални малки JS функции (**Worklets**), които се изпълняват директно на UI нишката с гарантирани 60/120 FPS, поддържайки абсолютно всички стилови свойства.

---

## 2. Мобилна Автентикация и Защитени Навигационни Стекове

В уеб използваме `<Navigate to="/login" />` за пренасочване, но в мобилната навигация (React Navigation) това би позволило на потребителя да натисне хардуерния бутон *Back* на Android и да се върне в защитен екран.

**Правилният архитектурен модел в React Native (Conditional Screen Rendering):**
* Вместо ръчно навигиране след Login/Logout, навигаторът рендерира **два напълно отделни стека от екрани** според състоянието `isAuthenticated` в `AuthContext`:
  * Когато `isAuthenticated === false`: Монтират се единствено екраните `LoginScreen` и `RegisterScreen`.
  * Когато `isAuthenticated === true`: React Navigation автоматично унищожава Login стека и монтира основния защитен стек (`HomeTabs`, `ProfileScreen`), без каквато и да е история за връщане назад.
* **Splash Screen при стартиране:** Докато приложението чете криптирания токен от `SecureStore` при стартиране (`isLoading === true`), системният **Splash Screen** (`expo-splash-screen`) остава видим, за да не премигва екранът за вход пред вече логнат потребител.

---

## 3. Компилиране и Публикация в Магазините (EAS Build & Submit)

По време на разработка използвате **Expo Go**, но за реални потребители ви трябват самостоятелни нативни пакети:
* **Android:** генерира се **`.apk`** (за директно тестване на устройства) или **`.aab`** (Android App Bundle — задължителен формат за Google Play Console).
* **iOS:** генерира се **`.ipa`** пакет, подписан с Apple Distribution Certificate и Provisioning Profile (изисква платен Apple Developer акаунт).

### Какво осигурява EAS (Expo Application Services)?
1. **EAS Build:** Компилира нативните iOS и Android бинари в облака (без да се налага да притежавате Mac с Xcode за iOS компилации) въз основа на профили в `eas.json` (`development`, `preview`, `production`).
2. **EAS Submit:** Автоматично качва готовите `.aab` и `.ipa` пакети в Google Play Console и App Store Connect.
3. **EAS Update (OTA — Over-The-Air Updates):** Позволява изпращане на мигновени поправки по JavaScript кода и стиловете директно до устройствата на потребителите без ново чакане за одобрение от Apple/Google (стига да не са променяни нативни модули).

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 07-01. Mobile State, Persistence & Native Features — Syntax](07-01-Syntax-React-Native-Persistence-And-Native-APIs.md) | [➡️ Следваща: 08-01. Animations, Mobile Auth & Production Build/Deploy — Syntax](08-01-Syntax-Animations-And-Mobile-Deployment.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
