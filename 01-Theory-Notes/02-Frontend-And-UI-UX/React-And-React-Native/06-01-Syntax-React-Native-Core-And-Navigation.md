[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 06-00. React Native Core, Flexbox Layout & Navigation](06-00-React-Native-Core-And-Navigation.md) | [➡️ Следваща: 07-00. Mobile State, Persistence, Firebase & Native Features](07-00-React-Native-Persistence-And-Native-APIs.md)

---

# 📱 06-01. React Native Core, Flexbox & Navigation — Syntax

> **Резюме:** Практически шаблони за изграждане на мобилни екрани с **React Native Core компоненти** (`View`, `Text`, `Pressable`, `TextInput`, `FlatList`), подредба с **`StyleSheet` + Flexbox**, защита от изрези и клавиатура (`SafeAreaView`, `KeyboardAvoidingView`) и типизирана навигация с **React Navigation (Native Stack & Bottom Tabs)**.

---

## 1. Мобилен Екран с `SafeAreaView`, `Pressable`, `TextInput` и `StyleSheet`

```tsx
import { useState } from 'react';
import {
  View,
  Text,
  TextInput,
  Pressable,
  StyleSheet,
  KeyboardAvoidingView,
  Platform,
} from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

export function QuickNoteScreen() {
  const [note, setNote] = useState('');

  const handleSave = () => {
    if (!note.trim()) return;
    console.log('Запазена бележка:', note);
    setNote('');
  };

  return (
    <SafeAreaView style={styles.safeArea}>
      {/* Предпазва формата от скриване под софтуерната клавиатура */}
      <KeyboardAvoidingView
        style={styles.container}
        behavior={Platform.OS === 'ios' ? 'padding' : 'height'}
      >
        <Text style={styles.title}>Нова мобилна бележка</Text>

        <TextInput
          style={styles.input}
          value={note}
          onChangeText={setNote} // В React Native подава директно string (не event!)
          placeholder="Напишете текст..."
          placeholderTextColor="#94a3b8"
        />

        {/* Pressable дава достъп до { pressed } за визуална обратна връзка при докосване */}
        <Pressable
          onPress={handleSave}
          style={({ pressed }) => [
            styles.button,
            pressed && styles.buttonPressed,
          ]}
        >
          <Text style={styles.buttonText}>Запази</Text>
        </Pressable>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safeArea: {
    flex: 1,
    backgroundColor: '#f8fafc',
  },
  container: {
    flex: 1,
    padding: 20,
    justifyContent: 'center',
    gap: 16, // Поддържа се в модерния React Native
  },
  title: {
    fontSize: 22,
    fontWeight: '700',
    color: '#0f172a',
  },
  input: {
    backgroundColor: '#ffffff',
    borderWidth: 1,
    borderColor: '#cbd5e1',
    borderRadius: 10,
    paddingHorizontal: 14,
    paddingVertical: 12,
    fontSize: 16,
  },
  button: {
    backgroundColor: '#2563eb',
    paddingVertical: 14,
    borderRadius: 10,
    alignItems: 'center',
  },
  buttonPressed: {
    opacity: 0.8,
  },
  buttonText: {
    color: '#ffffff',
    fontSize: 16,
    fontWeight: '600',
  },
});
```

---

## 2. Виртуализиран Списък с `<FlatList>` и Pull-to-Refresh

```tsx
import { useState } from 'react';
import { View, Text, FlatList, Pressable, StyleSheet } from 'react-native';

interface CourseItem {
  id: string;
  title: string;
  weeks: number;
}

export function CoursesListScreen({
  courses,
  onSelectCourse,
}: {
  courses: CourseItem[];
  onSelectCourse: (id: string) => void;
}) {
  const [refreshing, setRefreshing] = useState(false);

  const handleRefresh = async () => {
    setRefreshing(true);
    // Презареждане на данни от API...
    setTimeout(() => setRefreshing(false), 800);
  };

  return (
    <FlatList
      data={courses}
      keyExtractor={(item) => item.id}
      contentContainerStyle={styles.listContent}
      refreshing={refreshing}
      onRefresh={handleRefresh}
      ListEmptyComponent={
        <Text style={styles.emptyText}>Няма налични курсове.</Text>
      }
      renderItem={({ item }) => (
        <Pressable
          style={styles.card}
          onPress={() => onSelectCourse(item.id)}
        >
          <Text style={styles.cardTitle}>{item.title}</Text>
          <Text style={styles.cardMeta}>Продължителност: {item.weeks} седмици</Text>
        </Pressable>
      )}
    />
  );
}

const styles = StyleSheet.create({
  listContent: {
    padding: 16,
    gap: 12,
  },
  card: {
    backgroundColor: '#ffffff',
    padding: 16,
    borderRadius: 12,
    borderWidth: 1,
    borderColor: '#e2e8f0',
  },
  cardTitle: {
    fontSize: 17,
    fontWeight: '600',
    color: '#1e293b',
    marginBottom: 4,
  },
  cardMeta: {
    fontSize: 14,
    color: '#64748b',
  },
  emptyText: {
    textAlign: 'center',
    marginTop: 40,
    color: '#64748b',
  },
});
```

---

## 3. Типизирана Навигация с React Navigation (Native Stack + Bottom Tabs)

```tsx
import { NavigationContainer } from '@react-navigation/native';
import {
  createNativeStackNavigator,
  NativeStackScreenProps,
} from '@react-navigation/native-stack';
import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { View, Text, Button } from 'react-native';

// 1. Дефиниране на типовете на екраните и техните параметри
export type CatalogStackParamList = {
  CatalogHome: undefined;
  CourseDetails: { courseId: string; title: string };
};

const Stack = createNativeStackNavigator<CatalogStackParamList>();
const Tab = createBottomTabNavigator();

// 2. Екран със списък, който навигира към детайли с параметри
function CatalogHomeScreen({
  navigation,
}: NativeStackScreenProps<CatalogStackParamList, 'CatalogHome'>) {
  return (
    <View style={{ flex: 1, justifyContent: 'center', alignItems: 'center' }}>
      <Text>Каталог с курсове</Text>
      <Button
        title="Отвори React Native"
        onPress={() =>
          navigation.navigate('CourseDetails', {
            courseId: '5152',
            title: 'React Native',
          })
        }
      />
    </View>
  );
}

// 3. Детайлен екран, който чете route.params
function CourseDetailsScreen({
  route,
  navigation,
}: NativeStackScreenProps<CatalogStackParamList, 'CourseDetails'>) {
  const { courseId, title } = route.params;

  return (
    <View style={{ flex: 1, justifyContent: 'center', alignItems: 'center', gap: 12 }}>
      <Text>Курс: {title} (ID: {courseId})</Text>
      <Button title="Назад" onPress={() => navigation.goBack()} />
    </View>
  );
}

// 4. Stack Navigator за секция Каталог
function CatalogStackNavigator() {
  return (
    <Stack.Navigator>
      <Stack.Screen
        name="CatalogHome"
        component={CatalogHomeScreen}
        options={{ title: 'Курсове' }}
      />
      <Stack.Screen
        name="CourseDetails"
        component={CourseDetailsScreen}
        options={({ route }) => ({ title: route.params.title })}
      />
    </Stack.Navigator>
  );
}

// 5. Главен Bottom Tab Navigator
export function AppMobileNavigator() {
  return (
    <NavigationContainer>
      <Tab.Navigator screenOptions={{ headerShown: false }}>
        <Tab.Screen name="CatalogTab" component={CatalogStackNavigator} options={{ title: 'Каталог' }} />
      </Tab.Navigator>
    </NavigationContainer>
  );
}
```

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ React & React Native](README.md) | [⬅️ Предишна: 06-00. React Native Core, Flexbox Layout & Navigation](06-00-React-Native-Core-And-Navigation.md) | [➡️ Следваща: 07-00. Mobile State, Persistence, Firebase & Native Features](07-00-React-Native-Persistence-And-Native-APIs.md)

© 2026 Dev-Library / ⚛️ React & React Native Architecture

