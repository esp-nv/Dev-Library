[⬅️ Предишна: 00-00. Intro & Cloud SDK Architecture](00-00-Intro-Cloud-SDK-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-01. Python Имплементация](01-01-Object-Storage-Python.md)

---

# 📄 01-00. Object Storage — Теория, Buckets vs Containers & Pre-Signed URLs

> **Резюме:** Обектното хранилище (**Amazon S3** и **Azure Blob Storage**) съхранява неструктурирани файлове (снимки, PDF, видео, бекъпи) като плоски обекти с уникален ключ и метаданни, без традиционна файлова система на операционната система.

---

## 1. Терминологичен Мост (AWS S3 срещу Azure Blob Storage)

| Концепция | 🟠 Amazon S3 | 🔵 Azure Blob Storage |
| :--- | :--- | :--- |
| **Основен контейнер** | **Bucket** (глобално уникално име) | **Storage Account** \(\rightarrow\) **Container** |
| **Файлът + метаданните** | **Object** | **Blob** (Block Blob за файлове) |
| **Път / Име на файла** | **Key** (напр. `invoices/2026/01.pdf`) | **Blob Name** (напр. `invoices/2026/01.pdf`) |
| **Временен линк за достъп** | **Pre-Signed URL** | **SAS Token / User Delegation SAS** |
| **Големи файлове (>100 MB)** | **Multipart Upload** | **Put Block / Put Block List** |

---

## 2. Моделът „Pre-Signed URL“ (Никога не проксирайте големи файлове през API-то!)

```text
  Клиент (Browser/Mobile)          Вашият Backend API             Cloud Storage (S3 / Blob)
┌─────────────────────────┐      ┌──────────────────────┐      ┌────────────────────────────┐
│ 1. GET /api/upload-url  │ ───► │ Проверява правата и  │      │                            │
│                         │ ◄─── │ генерира подписан    │      │                            │
│    (Връща временен URL) │      │ линк (валиден 10 мин)│      │                            │
├─────────────────────────┤      └──────────────────────┘      │                            │
│ 2. HTTP PUT директно към подписания облачен URL ───────────► │ Записва файла без да товари│
│                                                              │ паметта и CPU на сървъра!  │
└──────────────────────────────────────────────────────────────┴────────────────────────────┘
```

---

## 3. Чести Капани при Работа с Object Storage

1. **Зареждане на целия файл в RAM (`byte[]` / `Buffer`):** Ако 50 потребители качат по 100 MB файл едновременно, сървърът ви ще падне с `OutOfMemoryException`. Винаги използвайте **Streams** или **Pre-Signed URLs**.
2. **Липсващ `Content-Type`:** Ако не зададете `ContentType = "application/pdf"` или `"image/png"` при качване, браузърът ще третира файла като `application/octet-stream` и ще го сваля вместо да го визуализира.
3. **Забравен `Close()` / `Dispose()` на потока при четене:** В C#, Java и Python отвореният HTTP поток от `GetObject` държи мрежов сокет отворен до пълното му изчитане или затваряне.

---

[⬅️ Предишна: 00-00. Intro & Cloud SDK Architecture](00-00-Intro-Cloud-SDK-Architecture.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: ☁️ Cloud SDK Multi-Language Atlas](README.md) | [➡️ Следваща: 01-01. Python Имплементация](01-01-Object-Storage-Python.md)

© 2026 Dev-Library / ☁️ Cloud SDK Multi-Language Atlas
