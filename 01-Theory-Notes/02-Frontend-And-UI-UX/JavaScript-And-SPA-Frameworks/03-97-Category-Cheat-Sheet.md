[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-96. Performance & Rendering Optimization](03-96-Performance-And-Rendering-Optimization.md) | [➡️ Следваща: 03-98. Common Errors, Edge Cases & Fixes](03-98-Common-Errors-Edge-Cases-And-Fixes.md)

---

# ⚛️ 03-97. Category Cheat Sheet

> **Резюме:** Бърз инженерен справочник за съпоставка на основните концепции между **React 19+** и **Modern Angular (Signals)**, най-използваните **TypeScript Utility Types** във фронтенда и ключовите **Web Storage & Browser APIs**.

---

## 1. React срещу Modern Angular (Бърза Съпоставка)

| Концепция | React (TypeScript / TSX) | Modern Angular (Standalone + Signals) |
| :--- | :--- | :--- |
| **Дефиниция на компонент** | Функция `function Card(props: Props) { return <div />; }` | Клас с декоратор `@Component({ standalone: true, ... })` |
| **Входни данни (Props)** | Аргументи на функцията `{ title }: Props` | `title = input.required<string>()` |
| **Събития нагоре (Events)** | Callback проп `onSave: (id: string) => void` | `save = output<string>()` (`this.save.emit(id)`) |
| **Локално състояние** | `const [count, setCount] = useState(0)` | `count = signal(0)` (`this.count.set(1)`) |
| **Производно състояние** | `const double = useMemo(() => count * 2, [count])` | `double = computed(() => this.count() * 2)` |
| **Странични ефекти** | `useEffect(() => { ... }, [dep])` | `effect(() => { ... })` |
| **Условно рендериране** | `{isOpen && <Modal />}` или `{isOk ? <A /> : <B />}` | `@if (isOpen) { <app-modal /> } @else { ... }` |
| **Списъци** | `{items.map((i) => <Item key={i.id} data={i} />)}` | `@for (i of items(); track i.id) { <app-item [data]="i" /> }` |
| **Контент проекция** | `{children}` (`ReactNode`) | `<ng-content />` |
| **Споделена логика / DI** | Custom Hooks (`useAuth()`) & Context | Injectable Services (`private auth = inject(AuthService)`) |

---

## 2. TypeScript Utility Types за Frontend Разработка

| Utility Type | Действие | Типичен Frontend сценарий |
| :--- | :--- | :--- |
| **`Partial<T>`** | Прави всички свойства на `T` опционални (`?`) | Типизиране на частични обновления (`PATCH`) или филтри |
| **`Required<T>`** | Прави всички опционални свойства задължителни | Валидирана конфигурация със запълнени default стойности |
| **`Pick<T, K>`** | Създава нов тип само с изброените ключове `K` | Извличане на малък модел за преглед от голям DTO обект |
| **`Omit<T, K>`** | Създава нов тип без изброените ключове `K` | Форма за създаване на запис (премахване на `id`, `createdAt`) |
| **`Record<K, V>`** | Създава обект-речник с ключове `K` и стойности `V` | Мапинг на статуси към цветове/етикети (`Record<Status, string>`) |
| **`ReturnType<typeof fn>`** | Извлича типа, връщан от дадена функция | Типизиране на резултата от API хелпър или Store селектор |
| **`Awaited<T>`** | Разопакова типа вътре в `Promise<T>` | Получаване на чистия тип на данните от `async` функция |

---

## 3. Браузърни Механизми за Съхранение (Storage Comparison)

| Механизъм | Капацитет | Живот (Lifetime) | Изпраща ли се към сървъра? | Подходящ за |
| :--- | :--- | :--- | :--- | :--- |
| **`localStorage`** | ~5–10 MB | Постоянен (до ръчно изтриване) | Не | Тема (Dark/Light), език, чернова на форма, количка |
| **`sessionStorage`** | ~5 MB | До затваряне на конкретния таб | Не | Временни стъпки в multi-step wizard форма |
| **`HttpOnly Cookie`** | ~4 KB | Според `Expires` / `Max-Age` | **Да** (автоматично с HTTP заявките) | **JWT Access / Refresh токени**, Session ID (защитено от XSS) |
| **Memory (State / Query)** | Ограничен от RAM | До презареждане на страницата (`F5`) | Не | Кеширани API отговори (TanStack Query), чувствителни данни |

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ⚛️ JavaScript & SPA Frameworks](README.md) | [⬅️ Предишна: 03-96. Performance & Rendering Optimization](03-96-Performance-And-Rendering-Optimization.md) | [➡️ Следваща: 03-98. Common Errors, Edge Cases & Fixes](03-98-Common-Errors-Edge-Cases-And-Fixes.md)

© 2026 Dev-Library / ⚛️ JavaScript & SPA Frameworks Architecture
