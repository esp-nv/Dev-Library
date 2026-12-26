[⬅️ 08-04-01. OPcache, JIT & Production Tuning CheatSheet](08-04-01-OPcache-JIT-And-Production-Tuning-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-05-01. Profiling with Xdebug & Blackfire CheatSheet](08-05-01-Profiling-With-Xdebug-And-Blackfire-CheatSheet.md)

---

# 08-05-00. Profiling with Xdebug & Blackfire: Концепции

**Цел:** Точно разграничаване между CPU, I/O и паметови тесни места (*bottlenecks*) и избор на правилния профайлър за локална разработка, staging и продукция.

## 1. Избор на инструмент според средата

| Инструмент | Среда | Тип измерване | Overhead |
| :--- | :--- | :--- | :--- |
| **Xdebug (`xdebug.mode=profile`)** | Само локално | Детерминистично (всяко извикване на функция) | Висок — не се пуска в продукция |
| **Blackfire** | Staging и продукция (по заявка) | Инструментирано по задействана заявка + сравнения | Нисък при нормален трафик без активна проба |
| **Excimer (`ext-excimer`)** | Продукция (непрекъснато) | Периодично sampling (напр. на всеки `10 ms`) | Много нисък (`< 1–2%`) |

## 2. Как да четеш метриките в един профил (Wall Time срещу CPU Time)

```text
Wall Time = 1 200 ms
   ├── CPU Time =   45 ms  (PHP код, масиви, JSON кодиране)
   └── I/O Wait = 1 155 ms (чакане по сокет: N+1 SQL заявки или бавно външно API)
   ──► Оптимизиране на PHP циклите тук ще спести под 10 ms; фокусът е SQL / I/O!
```

* **Inclusive time:** Общото време във функцията заедно с всичко, което тя е извикала.
* **Exclusive (self) time:** Времето, прекарано само в тялото на самата функция — тук се крият скъпите цикли, регулярни изрази и сериализации.
* **Call count:** Голям брой извиквания на дребна функция (напр. `PDOStatement::execute` 400 пъти на една страница) веднага издава N+1 проблем.

---

[⬅️ 08-04-01. OPcache, JIT & Production Tuning CheatSheet](08-04-01-OPcache-JIT-And-Production-Tuning-CheatSheet.md) | [📂 Назад към 🐘 Module 08: Observability, Caching & Performance Profiling Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 08 — Observability, Caching & Performance Profiling](README.md) | [➡️ 08-05-01. Profiling with Xdebug & Blackfire CheatSheet](08-05-01-Profiling-With-Xdebug-And-Blackfire-CheatSheet.md)

© 2026 Dev-Library / 08-05-00. Profiling with Xdebug & Blackfire: Концепции
