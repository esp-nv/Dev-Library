[⬅️ Предишна](01-08-01-Namespaces-Autoloading-And-Composer-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-97-Category-Cheat-Sheet-And-Libraries.md)

---

# 🐘 01-96. Performance & Optimizations (с Блок-схеми)

**Резюме:** Как да ускорите **PHP 8.3+** приложения на ниво runtime (**OPcache**, **Preloading**, **JIT**, Composer `--classmap-authoritative`), памет (поточни `Generator` и `php://temp` вместо големи `array` буфери) и CPU (специализирани opcode извиквания, избягване на \(O(n^2)\) при `array_shift()` и `in_array()` в цикли).

---

## 1. Пътят на една PHP заявка и къде печелим най-много

```text
HTTP заявка ──► Nginx / Caddy ──► PHP-FPM Worker
                                      │
          ┌───────────────────────────┴───────────────────────────┐
          ▼                                                       ▼
  [OPcache + Preloading]                               [Composer Authoritative Classmap]
  Прескача четене, лексинг и                            Прескача stat()/file_exists()
  парсване на .php файлове                               по диска при всяко зареждане
          │                                                       │
          └───────────────────────────┬───────────────────────────┘
                                      ▼
                     [Изпълнение на Zend VM opcodes]
                     • Генератори (yield) -> O(1) памет
                     • Hash lookup (\(set[\)id]) -> O(1) време
                     • Специализирани функции (\strlen, \is_array)
```

| Слой на оптимизация | Настройка / Техника | Ефект в продукция | Кога има смисъл |
| :--- | :--- | :--- | :--- |
| **OPcache** | `opcache.enable=1`, `opcache.validate_timestamps=0` | Премахва файловото I/O и повторната компилация | Винаги в продукция (при deploy се рестартира/reload-ва PHP-FPM) |
| **OPcache Preloading** | `opcache.preload=/app/config/preload.php` | Зарежда горещите класове веднъж при старт на master процеса | Големи приложения (Laravel / Symfony) с много файлове на заявка |
| **Composer Autoload** | `composer dump-autoload -o --classmap-authoritative` | Директно таблично търсене без `is_file()` проверки | Винаги в Docker / CI build |
| **JIT (Tracing)** | `opcache.jit=tracing`, `opcache.jit_buffer_size=64M` | Ускорява чисти CPU цикли и парсери | Изчислителни задачи; при типично I/O уеб API ефектът е минимален |

---

## 2. Горещи пътища в кода: памет и алгоритмична сложност

1. **Заменете `in_array($needle, $list, true)` в цикъл с хеш-карта (`isset($lookup[$needle])`):** `in_array()` сканира линейно в $O(n)$, което вътре в цикъл става $O(n \cdot m)$. Обръщането с `array_fill_keys($list, true)` прави всяка проверка $O(1)$.
2. **Не ползвайте `array_shift()` за опашки:** Всеки `array_shift()` преиндексира всички числови ключове в $O(n)$. Използвайте `\SplQueue` ($O(1)$) или индексен курсор.
3. **Стриймвайте големи резултати с `yield` и `php://temp`:** Вместо да строите масив от 200 000 реда и да го подавате към `json_encode()`, излъчвайте ред по ред към изходния поток или `php://temp`.
4. **Избягвайте `array_merge()` вътре в цикъл:** Повтарящото се `$all = array_merge($all, $chunk)` копира натрупания масив на всяка итерация ($O(k^2)$). Събирайте парчетата `$chunks[] = $chunk;` и накрая направете еднократно `$all = array_merge(...$chunks);`.
5. **Специализирани глобални функции в `namespace`:** Извиквания като `\strlen()`, `\count()`, `\is_string()` и `\array_key_exists()` се компилират директно до Zend VM opcode вместо търсене в таблицата с функции.

---

[⬅️ Предишна](01-08-01-Namespaces-Autoloading-And-Composer-CheatSheet.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка](README.md) | [➡️ Следваща](01-97-Category-Cheat-Sheet-And-Libraries.md)

© 2026 Dev-Library / Backend Ecosystems — PHP, Laravel & Symfony
