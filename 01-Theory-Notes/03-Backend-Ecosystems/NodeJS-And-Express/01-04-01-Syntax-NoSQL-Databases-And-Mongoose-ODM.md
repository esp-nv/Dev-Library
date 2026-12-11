[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-04-00. NoSQL Databases & Mongoose ODM](01-04-00-NoSQL-Databases-And-Mongoose-ODM.md) | [➡️ Следваща: 01-05-00. Sessions, Cookies & JWT Authentication](01-05-00-Sessions-Cookies-And-JWT-Authentication.md)

---

# 🟩 01-04-01. Mongoose ODM & MongoDB — Syntax

> **Резюме:** Практически синтаксис и рецепти за работа с **Mongoose ODM** и **MongoDB**: свързване към базата, дефиниране на `Schema` с вградени и персонализирани валидатори, `pre('save')` hooks, релации с `ObjectId` и `.populate()`, CRUD заявки с `.lean()` и **Aggregation Pipeline**.

---

## 1. Свързване с MongoDB (`src/config/db.js`)

```javascript
import mongoose from 'mongoose';

export async function connectDB(uri) {
  try {
    await mongoose.connect(uri, {
      serverSelectionTimeoutMS: 5000, // Бърз отказ при недостъпен сървър
    });
    console.log(`MongoDB connected: ${mongoose.connection.host}`);
  } catch (err) {
    console.error('MongoDB connection failed:', err.message);
    process.exit(1);
  }
}
```

---

## 2. Дефиниране на `Schema`, Валидации и Hooks (`src/models/User.js`)

```javascript
import mongoose from 'mongoose';
import bcrypt from 'bcrypt';

const userSchema = new mongoose.Schema(
  {
    email: {
      type: String,
      required: [true, 'Имейлът е задължителен'],
      unique: true, // Създава уникален индекс в MongoDB
      lowercase: true,
      trim: true,
      match: \([/^\S+@\S+\.\S+\)\$/, 'Невалиден формат на имейл'],
    },
    password: {
      type: String,
      required: true,
      minlength: [8, 'Паролата трябва да е поне 8 символа'],
      select: false, // Изключва паролата по подразбиране при find() заявки!
    },
    role: {
      type: String,
      enum: {
        values: ['user', 'admin'],
        message: 'Невалидна роля: {VALUE}',
      },
      default: 'user',
    },
    // Вграден поддокумент (Embedding)
    profile: {
      firstName: { type: String, trim: true },
      lastName: { type: String, trim: true },
    },
  },
  {
    timestamps: true, // Автоматично добавя createdAt и updatedAt
  }
);

// Virtual свойство (не се записва в базата)
userSchema.virtual('fullName').get(function () {
  return `${this.profile?.firstName || ''} ${this.profile?.lastName || ''}`.trim();
});

// Pre-save Hook за хеширане на паролата
userSchema.pre('save', async function () {
  if (!this.isModified('password')) return;
  this.password = await bcrypt.hash(this.password, 12);
});

const User = mongoose.model('User', userSchema);
export default User;
```

---

## 3. Референции (`ObjectId`) и `.populate()` (`src/models/Course.js`)

```javascript
import mongoose from 'mongoose';

const courseSchema = new mongoose.Schema(
  {
    title: { type: String, required: true, trim: true },
    price: { type: Number, required: true, min: 0 },
    // Референция към модела User
    owner: {
      type: mongoose.Schema.Types.ObjectId,
      ref: 'User',
      required: true,
      index: true,
    },
    students: [
      {
        type: mongoose.Schema.Types.ObjectId,
        ref: 'User',
      },
    ],
  },
  { timestamps: true }
);

const Course = mongoose.model('Course', courseSchema);
export default Course;
```

---

## 4. CRUD Операции, `.populate()` и `.lean()`

```javascript
import Course from '../models/Course.js';
import User from '../models/User.js';

// 1. CREATE
const course = await Course.create({
  title: 'Node.js & Express Architecture',
  price: 120,
  owner: userId,
});

// 2. READ с филтриране, сортиране, проекция и .lean()
const courses = await Course.find({ price: { \$lte: 200 } })
  .select('title price owner createdAt') // Връща само тези полета
  .populate('owner', 'email profile.firstName') // Зарежда данните на автора
  .sort({ createdAt: -1 })
  .skip(0)
  .limit(10)
  .lean(); // Връща чисти JS обекти за максимална скорост

// 3. Четене на скрито поле (select: false) при Login
const userForLogin = await User.findOne({ email: 'ivan@example.com' }).select('+password');

// 4. UPDATE (задължително new: true и runValidators: true!)
const updatedCourse = await Course.findByIdAndUpdate(
  course._id,
  { \$set: { price: 99 }, \(addToSet: { students: studentId } }, //\)addToSet не допуска дубликати в масива
  { new: true, runValidators: true }
).lean();

// 5. DELETE
await Course.findByIdAndDelete(course._id);
```

---

## 5. Aggregation Pipeline (Аналитични Заявки)

Когато трябва да групирате, сумирате или трансформирате данни директно в сървъра на MongoDB:

```javascript
const statsByOwner = await Course.aggregate([
  // Етап 1: Филтриране (еквивалент на SQL WHERE)
  { \(match: { price: {\)gt: 0 } } },
  // Етап 2: Групиране и изчисления (еквивалент на SQL GROUP BY)
  {
    \$group: {
      _id: '\$owner',
      totalCourses: { \$sum: 1 },
      avgPrice: { \(avg: '\)price' },
      maxPrice: { \(max: '\)price' },
    },
  },
  // Етап 3: Сортиране по брой курсове низходящо
  { \$sort: { totalCourses: -1 } },
]);
```

---

[🌐 Домейн: ⚙️ 03. Бекенд Архитектура](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🟩 Node.js & Express Architecture](README.md) | [⬅️ Предишна: 01-04-00. NoSQL Databases & Mongoose ODM](01-04-00-NoSQL-Databases-And-Mongoose-ODM.md) | [➡️ Следваща: 01-05-00. Sessions, Cookies & JWT Authentication](01-05-00-Sessions-Cookies-And-JWT-Authentication.md)

© 2026 Dev-Library / 🟩 Node.js & Express Architecture (Node 22+ LTS)
