[⬅️ 10-00. Module 10 Overview: High-Concurrency Runtimes, API Gateways & Resilience](10-00-High-Concurrency-Runtimes-Gateways-And-Resilience-Overview.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-01-01. Long-Running PHP Runtimes CheatSheet](10-01-01-Long-Running-PHP-Runtimes-CheatSheet.md)

---

# 10-01-00. Long-Running PHP Runtimes (FrankenPHP, RoadRunner, Swoole): Концепции

**Цел:** Разбиране как работят дългоживеещите PHP процеси в сравнение с класическия shared-nothing модел на **PHP-FPM**, кога носят реално ускорение и как се предотвратяват течове на състояние и памет между заявки.

## 1. Класически PHP-FPM срещу Worker Mode

```text
PHP-FPM (shared-nothing):
   Заявка 1 ──► Bootstrap + DI + Config ──► Handler ──► Унищожаване на паметта
   Заявка 2 ──► Bootstrap + DI + Config ──► Handler ──► Унищожаване на паметта

Worker Mode (FrankenPHP / RoadRunner / Swoole):
   Старт    ──► Bootstrap + DI + Config (веднъж)
   Заявка 1 ──► Handler ──► reset() на per-request услугите + gc_collect_cycles()
   Заявка 2 ──► Handler ──► reset() на per-request услугите
   След N заявки (напр. 1 000) ──► плавен рестарт на worker-а
```

## 2. Сравнение на основните опции в PHP 8.3+

| Runtime | Архитектура | Силна страна | На какво да внимаваш |
| :--- | :--- | :--- | :--- |
| **FrankenPHP (worker mode)** | Caddy уеб сървър + вграден PHP ZTS runtime | Един бинарен процес с HTTP/2, HTTP/3 и автоматичен TLS | Изисква thread-safe (ZTS) разширения |
| **RoadRunner** | Go сървър + пул от стандартни CLI PHP worker-и по IPC | Работи със стандартен NTS PHP без специални разширения | Сериализация на HTTP съобщенията през IPC |
| **Swoole / OpenSwoole** | C++ разширение с event loop и корутини | Висока конкурентност при I/O-интензивни услуги и WebSockets | Блокиращи C библиотеки изискват корутинни hook-ове |

## 3. Задължителна хигиена в worker цикъл
1. **Нулирай заявковия контекст в `finally`:** `CorrelationContext`, текущ потребител, `tenant_id`, локален масивен identity map и буфери за логове се чистят след всяка заявка — включително при хвърлено изключение.
2. **Проверявай дългоживеещите връзки към БД и Redis:** Мрежова връзка може да бъде затворена от сървъра при неактивност; при грешка в сокета отвори нова връзка преди следващата заявка.
3. **Задай твърд лимит `max_requests` и праг на паметта:** Плавното рециклиране на worker-а след определен брой заявки (напр. `500`–`2 000`) или над зададен RSS таван предпазва контейнера от постепенно фрагментиране на паметта.

---

[⬅️ 10-00. Module 10 Overview: High-Concurrency Runtimes, API Gateways & Resilience](10-00-High-Concurrency-Runtimes-Gateways-And-Resilience-Overview.md) | [📂 Назад към 🐘 Module 10: High-Concurrency Runtimes, API Gateways & Resilience Хъба](README.md) | [🌐 Домейн: 📚 Инженерна Библиотека и Технологичен Архив](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🐘 Module 10 — High-Concurrency Runtimes, API Gateways & Resilience](README.md) | [➡️ 10-01-01. Long-Running PHP Runtimes CheatSheet](10-01-01-Long-Running-PHP-Runtimes-CheatSheet.md)

© 2026 Dev-Library / 10-01-00. Long-Running PHP Runtimes (FrankenPHP, RoadRunner, Swoole): Концепции
