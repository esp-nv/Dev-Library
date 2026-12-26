# 🔗 LinkUnifier — Markdown Library Auditor & Link Synchronizer

**LinkUnifier** е конзолен CLI инструмент на **C# (.NET 9)**, създаден за автоматизиран одит, структурно управление, навигационна синхронизация и поправка на препратки в мащабни Markdown бази от знания и техническа документация.

---

## 🎯 Основни функционалности

* **🌲 Йерархично сканиране (Post-Order DFS):** Обхожда цялата директорийна структура, изгражда дървовиден модел (`library-map.json`) и експортира визуална таблица и карта на съдържанието (`00-library-tree-map.md`).
* **🔍 Одит на линкове и `#anchor` котви:**
  * Проверява всички относителни препратки (`[текст](път)`) и вътрешни котви (`#anchor`) по стандарта на GitHub Flavored Markdown (GFM).
  * Игнорира външни URL адреси (`http/https/mailto`) и примери вътре в fenced code blocks (` ``` `).
  * Разпознава преместени файлове, преименувани папки, липсващи `README.md` суфикси и правописни разминавания чрез разстояние на Левенщайн (Levenshtein distance).
* **🧩 Интерактивен и автоматичен режим на поправка:**
  * Групово одобрение или преглед ред по ред.
  * Възможност за промяна само на пътя (с топ 5 предложения от библиотеката), промяна едновременно на текста и пътя, маркиране като *(в разработка)* или изтриване на остарял ред.
* **🧭 Синхронизация на Navbar и Footer:** Автоматично обновява горната и долната навигационна лента в домейните, модулите и уроците спрямо реалната йерархия.
* **🛠️ CRUD и Scaffolding управление:** Интерактивно меню за създаване, редакция, преименуване, изтриване на файлове/папки и генериране на липсващи `README.md` / `01-00` въвеждащи модули.
* **📊 Детайлна отчетност:** Генерира 10 отделни диагностични отчета в `reports/` с процентно здраве на библиотеката по категории и по домейни.

---

## 🗂️ Архитектура на проекта

```text
LinkUnifier/
├── Program.cs                        # Входна точка и главно интерактивно меню
├── LinkUnifier.csproj                # .NET 9 конзолен проект
├── linkunifier.config.json           # Конфигурация (игнорирани папки и имена на отчети)
├── Run-LinkUnifier.bat               # Интерактивен стартер в самостоятелен PowerShell прозорец
├── Run-Audit-Only.bat                # Автоматичен Read-Only одит (Опция 8 + 0)
├── run-linkunifier.sh                # Bash стартер за Git Bash / Linux / WSL
├── Models/
│   ├── LinkUnifierConfig.cs          # Модел на конфигурацията (без хардкоднати низове)
│   ├── LibraryModels.cs              # Дървовидна структура (FolderNode, FileNode)
│   └── AuditModels.cs                # Модели за одит, грешки и статистики (AuditStats)
├── Scanning/
│   ├── TreeScanner.cs                # DFS сканиране и JSON сериализация
│   └── TreeMapExporter.cs            # Генериране на визуалната Markdown карта
├── Navigation/
│   └── NavigationSyncer.cs           # Синхронизация на Navbar и Footer
├── Auditing/
│   ├── AnchorHelper.cs               # GFM slugify и Levenshtein съвпадение за котви
│   ├── LinkResolver.cs               # Интелигентно намиране на преместени файлове и папки
│   ├── LinkScanner.cs                # Двигател за проверка на линкове и котви
│   └── InteractiveAuditRunner.cs     # Интерактивен и автоматичен режим за поправки
├── Management/
│   ├── CrudManager.cs                # CRUD операции върху файлове и директории
│   └── ScaffoldGenerator.cs          # Генериране на липсващи README.md и Intro файлове
└── Reporting/
    ├── SummaryReportWriter.cs        # Обобщена статистика, препоръки и здраве % по домейни
    └── DetailReportsWriter.cs        # Генериране на детайлните диагностични файлове
```

---

## ⚙️ Изисквания и Стартиране

### Предварителни изисквания
* [.NET 9.0 SDK](https://microsoft.com) или по-нова версия

### Стартиране от корена на библиотеката
```bash
dotnet run --project LinkUnifier
```

### Или директно от папката `LinkUnifier/`
```bash
cd LinkUnifier
dotnet run
```

---

## 🚀 Команди за работа с инструмента (.NET CLI & PowerShell)

Всички команди се изпълняват от основната директория на хранилището:

| Команда | Предназначение | Кога се използва |
| :--- | :--- | :--- |
| `dotnet run --project LinkUnifier` | Компилира промените и стартира интерактивното меню. | При първо пускане или след редакция на `.cs` файлове. |
| `dotnet run --no-build --project LinkUnifier` | Стартира директно компилирания код без рекомпилация (~0.5 сек). | При ежедневна работа, когато не е променян изходният код. |
| `dotnet build LinkUnifier` | Проверява кода за грешки и warnings, без да стартира менюто. | Бърза проверка след промяна по класовете. |
| `dotnet publish LinkUnifier -c Release -o ./publish` | Генерира самостоятелно бързо `.exe` приложение в папка `publish/`. | За мигновен старт или публикуване в GitHub Releases. |
| `Stop-Process -Name "LinkUnifier" -Force -ea 0` | Спира принудително фонов процес на инструмента без грешка, ако не е активен. | Когато файл е заключен при повторна компилация. |

---

## ⚡ Бързо стартиране в самостоятелен PowerShell прозорец (`Run-LinkUnifier.bat`)

За да избегнеш прехвърлянето на фокуса в редактора на VS Code по време на интерактивен одит (Опция `4` / `10`), стартирай инструмента чрез готовия стартов скрипт **`LinkUnifier/Run-LinkUnifier.bat`** (с двоен клик или `Enter` във File Explorer):

```bat
@echo off
chcp 65001 > nul
title LinkUnifier
cd /d "D:\GitHub\Dev-Library\01-Theory-Notes"
powershell -NoExit -Command "Stop-Process -Name 'LinkUnifier' -Force -ErrorAction SilentlyContinue; dotnet run --project LinkUnifier"
```

* Спира автоматично евентуален стар процес на `LinkUnifier`, за да не блокира компилацията.
* Отваря самостоятелен PowerShell прозорец с UTF-8 поддръжка (`chcp 65001`), в който фокусът остава **100% в конзолата**.
* Може да бъде копиран и като пряк път на работния плот (Desktop), тъй като използва пълния път до библиотеката.

### ⚡ Автоматично създаване на готови помощни скриптове (`.bat` и `.sh`)

Можеш да създадеш наведнъж трите полезни стартови скрипта в папка `LinkUnifier/` с една команда в **PowerShell**:

```powershell
# 1. Интерактивен стартер в самостоятелен PowerShell прозорец (.bat)
Set-Content -Path "D:\GitHub\Dev-Library\01-Theory-Notes\LinkUnifier\Run-LinkUnifier.bat" -Encoding ASCII -Value "@echo off`r`nchcp 65001 > nul`r`ntitle LinkUnifier`r`ncd /d `"D:\GitHub\Dev-Library\01-Theory-Notes`"`r`npowershell -NoExit -Command `"Stop-Process -Name 'LinkUnifier' -Force -ErrorAction SilentlyContinue; dotnet run --project LinkUnifier`""

# 2. Автоматичен Read-Only одит без писане в менюто — подава директно Опция 8 и 0 (.bat)
Set-Content -Path "D:\GitHub\Dev-Library\01-Theory-Notes\LinkUnifier\Run-Audit-Only.bat" -Encoding ASCII -Value "@echo off`r`nchcp 65001 > nul`r`ntitle LinkUnifier — Автоматичен Read-Only Одит`r`ncd /d `"D:\GitHub\Dev-Library\01-Theory-Notes`"`r`npowershell -NoExit -Command `"Stop-Process -Name 'LinkUnifier' -Force -ErrorAction SilentlyContinue; `'8`n0`' | dotnet run --project LinkUnifier`""

# 3. Git Bash / Linux скрипт (.sh с LF нови редове)
$shContent = "#!/usr/bin/env bash`nset -e`ncd /d/GitHub/Dev-Library/01-Theory-Notes`ndotnet run --project LinkUnifier`n"
[System.IO.File]::WriteAllText("D:\GitHub\Dev-Library\01-Theory-Notes\LinkUnifier\run-linkunifier.sh", $shContent, (New-Object System.Text.UTF8Encoding(false)))
```

* **`Run-LinkUnifier.bat`** — спира евентуален стар процес на `LinkUnifier` и отваря интерактивното меню в самостоятелен PowerShell прозорец с UTF-8 кодиране (`chcp 65001`), без VS Code да премества фокуса от конзолата.
* **`Run-Audit-Only.bat`** — изпълнява директно **Опция `8`** (пълен Read-Only одит) и излиза (`0`), като обновява всички отчети в `reports/` с един двоен клик.
* **`run-linkunifier.sh`** — еквивалентен Bash скрипт с `LF` нови редове за стартиране под **Git Bash**, **WSL** или **Linux**.

> **💡 Забележка:** `TreeScanner` и `LinkScanner` обхождат и валидират единствено `*.md` файлове, а самата директория `LinkUnifier/` е изключена от сканирането на библиотеката (`ExcludedFolders`). Поради това наличието на `.bat`, `.ps1` и `.sh` помощни скриптове в `LinkUnifier/` е **100% безопасно** и не влияе на статистиките или одита.

---

## ⚙️ Настройки и кодировка (`linkunifier.config.json`)

При първо стартиране инструментът генерира автоматично `linkunifier.config.json`, от който можеш да адаптираш поведението му за всякакви Markdown проекти:
* **`FileEncoding`**: По подразбиране `"utf-8"` (без BOM). Може да се смени на `"utf-16"`, `"windows-1251"` и др., ако документите използват различна кодировка.
* **`ExcludedFolders`**: Списък с папки, които сканерът пропуска (напр. `.git`, `bin`, `obj`, `assets`, `LinkUnifier`).
* **`JsonMapFileName` / `ReportsFolderName`**: Персонализиране на имената на изходната JSON карта и папката с отчети.

---

## 📋 Опции в главното меню

| Опция | Действие |
| :---: | :--- |
| **`1`** | Пълен одит на структурата (`library-map.json` + визуална карта `.md`) |
| **`2`** | CRUD управление на файлове и папки (създаване, редакция, преименуване, изтриване) |
| **`3`** | Синхронизация на Navbar и Footer в цялата библиотека |
| **`4`** | Одит и поправка на всички счупени линкове и `#anchor` котви |
| **`5`** | Одит и поправка само на вътрешните `#anchor` котви |
| **`6`** | Генериране на всички отделни отчети в `reports/` |
| **`7`** | Пълен разширен цикъл (`1 -> 2 -> 3 -> 4 -> 5 -> 6 -> 9` стъпка по стъпка) |
| **`8`** | Пълен съкратен цикъл (бърз Read-Only одит на всичко + генериране на всички отчети) |
| **`9`** | Генериране на липсващи `README.md` / `# 01-00. Intro` подмодули |
| **`10`** | Интерактивен одит само на линкове към несъществуващи файлове (редакция на текст + път) |
| **`0`** | Запис на отчетите и изход |

---

## 📄 Генерирани отчети (`reports/`)

При всяко изпълнение инструментът обновява следните файлове:
* `00-library-tree-map.md` — Обобщена таблица по домейни и пълна дървовидна карта.
* `01-summary-report.txt` — Таблична статистика за линкове, котви и процент здраве по домейни.
* `02-approved-links.txt` — Лог на всички одобрени и приложени промени.
* `03-deleted-lines.txt` — Лог на изтритите остарели редове.
* `04-grouped-audit-report.txt` — Всички открити проблеми, групирани по файл с готови предложения.
* `05-empty-folders.txt` — Списък с празни директории от DFS обхождането.
* `06-crud-changes.txt` — Лог на извършените CRUD операции.
* `07-navbar-footer-sync.txt` — Списък на файловете с обновена навигация.
* `08-in-progress-to-create.txt` — Елементи, маркирани като *(в разработка)*.
* `09-missing-target-files.txt` — Извадка само на линковете, сочещи към несъществуващи файлове.

---

## 🔧 Конфигурация (`linkunifier.config.json`)

При първо стартиране `LinkUnifier` автоматично създава `linkunifier.config.json`, от който без промяна в кода могат да се настройват имената на отчетите и игнорираните директории (`assets`, `bin`, `obj`, `.git` и др.).