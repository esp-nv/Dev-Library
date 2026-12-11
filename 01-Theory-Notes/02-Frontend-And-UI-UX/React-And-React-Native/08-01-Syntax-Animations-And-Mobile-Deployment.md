[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 08-00. Animations, Mobile Auth & Production Build/Deploy](08-00-Animations-And-Mobile-Deployment.md) | [➡️ Следваща: 96. Performance & Rendering Optimization](96-Performance-And-Rendering-Optimization.md)

---

# 📱 08-01. Animations, Mobile Auth & Production Build/Deploy — Syntax

> **Резюме:** Готови шаблони за плавни GPU-ускорени анимации с вградения **`Animated` API (`useNativeDriver: true`)** и **React Native Reanimated (`useSharedValue`, `useAnimatedStyle`)**, декларативен **Mobile Auth Navigator** със скриване на Splash Screen, както и производствени конфигурации за **`app.json`** и **`eas.json`**.

---

## 1. Плавно Появяване и Пулсиране с `Animated` (`useNativeDriver: true`)

```tsx
import { useEffect, useRef } from 'react';
import { Animated, Text, StyleSheet } from 'react-native';

export function FadeInSlideCard({ title }: { title: string }) {
  // useRef запазва инстанцията на Animated.Value без ре-рендериране
  const opacity = useRef(new Animated.Value(0)).current;
  const translateY = useRef(new Animated.Value(20)).current;

  useEffect(() => {
    // Паралелно изпълнение на две анимации директно на Native UI Thread
    Animated.parallel([
      Animated.timing(opacity, {
        toValue: 1,
        duration: 350,
        useNativeDriver: true,
      }),
      Animated.spring(translateY, {
        toValue: 0,
        friction: 7,
        useNativeDriver: true,
      }),
    ]).start();
  }, [opacity, translateY]);

  return (
    <Animated.View
      style={[
        styles.card,
        {
          opacity,
          transform: [{ translateY }],
        },
      ]}
    >
      <Text style={styles.title}>{title}</Text>
    </Animated.View>
  );
}

const styles = StyleSheet.create({
  card: {
    backgroundColor: '#ffffff',
    padding: 20,
    borderRadius: 12,
    elevation: 2,
  },
  title: {
    fontSize: 16,
    fontWeight: '600',
  },
});
```

---

## 2. Анимации на UI Нишката с `react-native-reanimated` (Worklets)

```tsx
import { Pressable, Text, StyleSheet } from 'react-native';
import Animated, {
  useSharedValue,
  useAnimatedStyle,
  withSpring,
} from 'react-native-reanimated';

export function BouncyActionButton({ label, onPress }: { label: string; onPress: () => void }) {
  const scale = useSharedValue(1);

  // Изпълнява се директно на UI нишката като Worklet
  const animatedStyle = useAnimatedStyle(() => ({
    transform: [{ scale: scale.value }],
  }));

  return (
    <Pressable
      onPressIn={() => {
        scale.value = withSpring(0.94);
      }}
      onPressOut={() => {
        scale.value = withSpring(1);
      }}
      onPress={onPress}
    >
      <Animated.View style={[styles.button, animatedStyle]}>
        <Text style={styles.text}>{label}</Text>
      </Animated.View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: {
    backgroundColor: '#2563eb',
    paddingVertical: 14,
    paddingHorizontal: 24,
    borderRadius: 12,
    alignItems: 'center',
  },
  text: {
    color: '#ffffff',
    fontWeight: '700',
    fontSize: 16,
  },
});
```

---

## 3. Защитен Mobile Auth Navigator със Splash Screen (`RootNavigator.tsx`)

```tsx
import { useEffect } from 'react';
import { NavigationContainer } from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import * as SplashScreen from 'expo-splash-screen';
import { useAuth } from '../context/AuthContext';
import { LoginScreen } from '../screens/LoginScreen';
import { RegisterScreen } from '../screens/RegisterScreen';
import { HomeScreen } from '../screens/HomeScreen';

// Задържа системния Splash Screen, докато проверим токена в SecureStore
SplashScreen.preventAutoHideAsync();

const Stack = createNativeStackNavigator();

export function RootNavigator() {
  const { isAuthenticated, isLoading } = useAuth();

  useEffect(() => {
    if (!isLoading) {
      SplashScreen.hideAsync();
    }
  }, [isLoading]);

  if (isLoading) {
    return null; // Splash Screen все още покрива екрана
  }

  return (
    <NavigationContainer>
      <Stack.Navigator>
        {isAuthenticated ? (
          // Защитен стек — достъпен само след успешен вход
          <Stack.Group>
            <Stack.Screen name="Home" component={HomeScreen} options={{ title: 'Начало' }} />
          </Stack.Group>
        ) : (
          // Публичен стек — унищожава се автоматично след вход (няма Back бутон към Login!)
          <Stack.Group screenOptions={{ headerShown: false }}>
            <Stack.Screen name="Login" component={LoginScreen} />
            <Stack.Screen name="Register" component={RegisterScreen} />
          </Stack.Group>
        )}
      </Stack.Navigator>
    </NavigationContainer>
  );
}
```

---

## 4. Конфигурация за Build и Публикация (`eas.json` + CLI Команди)

```json
{
  "cli": {
    "version": ">= 12.0.0",
    "appVersionSource": "remote"
  },
  "build": {
    "development": {
      "developmentClient": true,
      "distribution": "internal"
    },
    "preview": {
      "distribution": "internal",
      "android": {
        "buildType": "apk"
      }
    },
    "production": {
      "autoIncrement": true
    }
  },
  "submit": {
    "production": {}
  }
}
```

### Основни команди за компилация и публикуване:
```bash
# 1. Инсталиране на EAS CLI и вход в Expo акаунта
npm install -g eas-cli
eas login

# 2. Генериране на APK файл за директно тестване на Android телефони
eas build --platform android --profile preview

# 3. Генериране на финални пакети за Google Play (.aab) и App Store (.ipa)
eas build --platform all --profile production

# 4. Автоматично изпращане към магазините
eas submit --platform all --profile production
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 08-00. Animations, Mobile Auth & Production Build/Deploy](08-00-Animations-And-Mobile-Deployment.md) | [➡️ Следваща: 96. Performance & Rendering Optimization](96-Performance-And-Rendering-Optimization.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
