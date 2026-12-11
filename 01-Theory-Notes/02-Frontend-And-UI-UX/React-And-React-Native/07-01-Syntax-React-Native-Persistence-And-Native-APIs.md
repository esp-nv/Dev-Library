[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 07-00. Mobile State, Persistence, Firebase & Native Features](07-00-React-Native-Persistence-And-Native-APIs.md) | [➡️ Следваща: 08-00. Animations, Mobile Auth & Production Build/Deploy](08-00-Animations-And-Mobile-Deployment.md)

---

# 📱 07-01. Mobile State, Persistence & Native Features — Syntax

> **Резюме:** Готови производствени шаблони за съхранение на настройки с **`AsyncStorage`** и криптирани токени със **`SecureStore`**, реално-времеви заявки към **Firebase Firestore**, работа с **камера и галерия (`expo-image-picker`)**, **геолокация (`expo-location`)** и регистрация за **Push известия (`expo-notifications`)**.

---

## 1. Персистиране на Данни: `AsyncStorage` (Настройки) и `SecureStore` (Токени)

```tsx
import AsyncStorage from '@react-native-async-storage/async-storage';
import * as SecureStore from 'expo-secure-store';

// 1. Запазване и четене на нечувствителни настройки (JSON обект)
export async function saveUserPreferences(prefs: { darkMode: boolean; language: string }) {
  await AsyncStorage.setItem('user_prefs', JSON.stringify(prefs));
}

export async function loadUserPreferences() {
  const raw = await AsyncStorage.getItem('user_prefs');
  return raw ? (JSON.parse(raw) as { darkMode: boolean; language: string }) : null;
}

// 2. Криптирано съхранение на Auth Token в Keychain / Keystore
export async function saveAuthToken(token: string) {
  await SecureStore.setItemAsync('auth_token', token);
}

export async function getAuthToken(): Promise<string | null> {
  return await SecureStore.getItemAsync('auth_token');
}

export async function deleteAuthToken() {
  await SecureStore.deleteItemAsync('auth_token');
}
```

---

## 2. Firebase Firestore: Четене в Реално Време (`onSnapshot`) и Запис (`addDoc`)

```tsx
import { useState, useEffect } from 'react';
import {
  collection,
  addDoc,
  onSnapshot,
  query,
  orderBy,
  serverTimestamp,
} from 'firebase/firestore';
import { db } from '../config/firebase'; // Инициализиран Firestore instance

export interface Task {
  id: string;
  title: string;
  completed: boolean;
}

export function useRealtimeTasks() {
  const [tasks, setTasks] = useState<Task[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const q = query(collection(db, 'tasks'), orderBy('createdAt', 'desc'));

    // Абониране за промени в реално време (връща unsubscribe функция)
    const unsubscribe = onSnapshot(q, (snapshot) => {
      const items: Task[] = snapshot.docs.map((doc) => ({
        id: doc.id,
        title: doc.data().title as string,
        completed: doc.data().completed as boolean,
      }));
      setTasks(items);
      setLoading(false);
    });

    return () => unsubscribe(); // Задължителен cleanup при unmount!
  }, []);

  const createTask = async (title: string) => {
    await addDoc(collection(db, 'tasks'), {
      title,
      completed: false,
      createdAt: serverTimestamp(),
    });
  };

  return { tasks, loading, createTask };
}
```

---

## 3. Достъп до Камера и Галерия (`expo-image-picker`) с Проверка на Права

```tsx
import { useState } from 'react';
import { View, Button, Image, Alert, Linking } from 'react-native';
import * as ImagePicker from 'expo-image-picker';

export function AvatarPicker() {
  const [imageUri, setImageUri] = useState<string | null>(null);

  const handleTakePhoto = async () => {
    // 1. Заявяване на разрешение за достъп до камерата
    const permission = await ImagePicker.requestCameraPermissionsAsync();

    if (!permission.granted) {
      Alert.alert(
        'Няма достъп до камерата',
        'Моля, разрешете достъпа до камерата от настройките на телефона.',
        [
          { text: 'Отказ', style: 'cancel' },
          { text: 'Настройки', onPress: () => Linking.openSettings() },
        ]
      );
      return;
    }

    // 2. Стартиране на нативната камера
    const result = await ImagePicker.launchCameraAsync({
      allowsEditing: true,
      aspect:,
      quality: 0.8,
    });

    if (!result.canceled && result.assets.length > 0) {
      setImageUri(result.assets[0].uri);
    }
  };

  return (
    <View style={{ alignItems: 'center', gap: 16 }}>
      {imageUri && (
        <Image source={{ uri: imageUri }} style={{ width: 120, height: 120, borderRadius: 60 }} />
      )}
      <Button title="Направи снимка" onPress={handleTakePhoto} />
    </View>
  );
}
```

---

## 4. Геолокация (`expo-location`) и Регистрация за Push Известия (`expo-notifications`)

```tsx
import * as Location from 'expo-location';
import * as Notifications from 'expo-notifications';
import Constants from 'expo-constants';
import { Platform } from 'react-native';

// 1. Взимане на текущите GPS координати на устройството
export async function getCurrentCoordinates() {
  const { status } = await Location.requestForegroundPermissionsAsync();
  if (status !== 'granted') {
    throw new Error('Достъпът до локацията е отказан.');
  }

  const location = await Location.getCurrentPositionAsync({
    accuracy: Location.Accuracy.Balanced,
  });

  return {
    latitude: location.coords.latitude,
    longitude: location.coords.longitude,
  };
}

// 2. Регистрация на устройството и получаване на Expo Push Token
export async function registerForPushNotificationsAsync(): Promise<string | null> {
  if (Platform.OS === 'android') {
    await Notifications.setNotificationChannelAsync('default', {
      name: 'default',
      importance: Notifications.AndroidImportance.MAX,
    });
  }

  const { status: existingStatus } = await Notifications.getPermissionsAsync();
  let finalStatus = existingStatus;

  if (existingStatus !== 'granted') {
    const { status } = await Notifications.requestPermissionsAsync();
    finalStatus = status;
  }

  if (finalStatus !== 'granted') {
    return null;
  }

  const projectId = Constants.expoConfig?.extra?.eas?.projectId;
  const tokenData = await Notifications.getExpoPushTokenAsync({ projectId });
  return tokenData.data; // Изпраща се към бекенд сървъра
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 07-00. Mobile State, Persistence, Firebase & Native Features](07-00-React-Native-Persistence-And-Native-APIs.md) | [➡️ Следваща: 08-00. Animations, Mobile Auth & Production Build/Deploy](08-00-Animations-And-Mobile-Deployment.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture
