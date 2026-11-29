[📂 Назад към 🛠️ 01. Инструменти, Контрол на Версиите и Алгоритми Хъба](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md)

---

# 💻 Основни CLI команди за разработчици (.NET, PowerShell, Git & VS Code)

## 📑 Съдържание
* [1. Въведение и архитектурна роля](#1-въведение-и-архитектурна-роля)
* [2. .NET CLI команди (Работа с C# проекти)](#2-net-cli-команди-работа-с-c-проекти)
* [3. PowerShell команди (Файлове, папки и процеси в Windows)](#3-powershell-команди-файлове-папки-и-процеси-в-windows)
* [4. Git команди (Контрол на версиите)](#4-git-команди-контрол-на-версиите)
* [5. Най-полезни преки пътища в терминала и VS Code](#5-най-полезни-преки-пътища-в-терминала-и-vs-code)
* [6. Автоматизация с помощни скриптове (`.bat`, `.ps1`, `.sh`)](#6-автоматизация-с-помощни-скриптове-bat-ps1-sh)
  * [6.1. Windows Batch скрипт (`.bat`)](#61-windows-batch-скрипт-bat)
  * [6.2. PowerShell скрипт (`.ps1`)](#62-powershell-скрипт-ps1)
  * [6.3. Linux / macOS / Git Bash скрипт (`.sh`)](#63-linux--macos--git-bash-скрипт-sh)
  * [6.4. Сравнение кога кой формат да избереш](#64-сравнение-кога-кой-формат-да-избереш)
  * [6.5. Автоматично създаване на готови помощни скриптове (`.bat` и `.sh`)](#65-автоматично-създаване-на-готови-помощни-скриптове-bat-и-sh)

---

## 1. Въведение и архитектурна роля

Командният ред (**CLI — Command-Line Interface**) е основният контролен панел на всеки софтуерен инженер. Вместо да търсиш менюта с мишката, чрез кратки текстови команди управляваш компилацията на код, файловата система, процесите в операционната система и версиите в Git.

---

## 2. .NET CLI команди (Работа с C# проекти)

Изпълняват се в терминала срещу `.csproj` или `.sln` файл:

| Команда | Какво прави под капака | Практически пример и кога се ползва |
| :--- | :--- | :--- |
| `dotnet run` | Извиква MSBuild за компилация и веднага стартира приложението. | `dotnet run --project LinkUnifier` — след промяна в кода. |
| `dotnet run --no-build` | Пропуска етапа на компилация и пуска директно последното `.dll`/`.exe`. | `dotnet run --no-build --project LinkUnifier` — мигновен старт. |
| `dotnet build` | Компилира проекта и извежда грешки/warnings в конзолата. | `dotnet build LinkUnifier` — проверка дали кодът се компилира чисто. |
| `dotnet clean` | Изтрива временните компилирани файлове от папките `bin/` и `obj/`. | Когато Visual Studio / VS Code кешира стари грешки. |
| `dotnet publish` | Пакетира приложението за реално разпространение (Release). | `dotnet publish -c Release -o ./out` — създава готово `.exe`. |
| `dotnet new` | Създава нов проект или конфигурационен файл от шаблон. | `dotnet new console -n MyTool` — нов конзолен проект. |

---

## 3. PowerShell команди (Файлове, папки и процеси в Windows)

PowerShell работи с обекти (не само с чист текст) и използва структурата **`Verb-Noun`** (*Действие-Съществително*):

| Команда | Съкращение (Alias) | Какво прави и ключови флагове |
| :--- | :--- | :--- |
| `Get-ChildItem` | `ls`, `dir` | Изброява файловете и папките в текущата директория (`-Recurse` за всички подпапки). |
| `Set-Location <път>` | `cd <път>` | Сменя текущата папка (`cd ..` връща едно ниво нагоре). |
| `New-Item -ItemType Directory -Name "Test"` | `mkdir Test` | Създава нова папка. |
| `Remove-Item -Recurse -Force <път>` | `rm -rf <път>` | Изтрива файл или цяла папка с нейното съдържание без питане. |
| `Get-Process` | `ps` | Показва всички работещи процеси в RAM паметта. |
| `Stop-Process -Name "<име>" -Force` | `kill` | Принудително спира блокирал или фонов процес. |
| `-ErrorAction SilentlyContinue` | `-ea 0` | Флаг към всяка команда: потиска червените грешки (напр. ако процесът вече е спрян). |
| `Команда1 ; Команда2` | `;` | Изпълнява `Команда1`, а веднага след нея `Команда2` на един ред. |

---

## 4. Git команди (Контрол на версиите)

| Команда | Какво прави | Кога се използва |
| :--- | :--- | :--- |
| `git status` | Показва кои файлове са променени, нови или изтрити. | Преди всеки commit, за да провериш какво си променила. |
| `git diff <файл>` | Показва ред по ред разликите (**Преди `-`** и **След `+`**). | За преглед на точните промени преди запис в историята. |
| `git add .` | Добавя всички променени и нови файлове в зоната за подготовка (*Staging*). | Преди да направиш commit. |
| `git commit -m "описание"` | Записва постоянна снимка (*snapshot*) на промените в локалната история. | След завършване на логическа стъпка или поправка. |
| `git push` | Качва локалните commits в отдалеченото хранилище (GitHub). | За синхронизация и споделяне в GitHub. |
| `git restore <файл>` | Връща променен файл към последното му запазено състояние в Git. | Ако си объркала редакция и искаш да върнеш оригинала. |

---

## 5. Най-полезни преки пътища в терминала и VS Code

* **`Ctrl + C`** (в терминала) — Прекъсва веднага текущо изпълняващата се команда.
* **`Стрелка нагоре` (`↑`)** (в терминала) — Извиква предишните въведени команди (не е нужно да ги пишеш наново).
* **`Tab`** (в терминала) — Автоматично довършва имена на файлове, папки и команди.
* **`Ctrl + K S`** (във VS Code) — Запазва **всички** отворени променени файлове наведнъж.
* **`Ctrl + T`** (във VS Code) — Бързо търсене на клас, метод или символ в целия C# проект.
* **`Ctrl + Shift + G`** (във VS Code) — Отваря панела **Source Control (Git)** за визуален преглед на разликите (*Преди / След*).

---

## 6. Автоматизация с помощни скриптове (`.bat`, `.ps1`, `.sh`)

Когато изпълняваш поредица от команди често (компилиране на .NET проект, одит на документация или Git синхронизация), записването им в прост скриптов файл спестява време и елиминира грешки при писане.

### 6.1. Windows Batch скрипт (`.bat`)
Batch файловете се изпълняват директно в Windows с двоен клик или `Enter`.

```bat
@echo off
chcp 65001 > nul
title Стартиране на LinkUnifier
cd /d "D:\GitHub\Dev-Library\01-Theory-Notes"
powershell -NoExit -Command "Stop-Process -Name 'LinkUnifier' -Force -ErrorAction SilentlyContinue; dotnet run --project LinkUnifier"
```

* `@echo off` — скрива изписването на самите команди в конзолата.
* `chcp 65001 > nul` — превключва конзолата на **UTF-8**, за да се четат правилно кирилица и емоджита.
* `cd /d "..."` — сменя едновременно и устройството (`D:`), и работната директория.
* `powershell -NoExit -Command "..."` — стартира PowerShell команда и оставя прозореца отворен след приключване.

### 6.2. PowerShell скрипт (`.ps1`)
PowerShell скриптовете дават пълен контрол върху процеси, файлова система и структурирани данни в Windows:

```powershell
# Спира стар процес, ако работи, и стартира .NET проекта на чисто
Stop-Process -Name "LinkUnifier" -Force -ErrorAction SilentlyContinue
Set-Location "D:\GitHub\Dev-Library\01-Theory-Notes"
dotnet run --project LinkUnifier
```

### 6.3. Linux / macOS / Git Bash скрипт (`.sh`)
В Linux, macOS и Windows Git Bash се използват Shell (`.sh`) скриптове със **Shebang** (`#!/usr/bin/env bash`) на първия ред:

```bash
#!/usr/bin/env bash
set -e

cd /d/GitHub/Dev-Library/01-Theory-Notes
dotnet run --project LinkUnifier
```

* `#!/usr/bin/env bash` — указва на операционната система да изпълни файла с Bash интерпретатора.
* `set -e` — прекратява скрипта незабавно, ако някоя команда върне грешка.
* `chmod +x script.sh` — прави файла изпълним в Linux/macOS (`./script.sh`).

### 6.4. Сравнение кога кой формат да избереш

| Формат | ОС / Среда | Как се стартира | Най-подходящ за |
| :--- | :--- | :--- | :--- |
| **`.bat`** | Windows (CMD) | Двоен клик във File Explorer | Бързо стартиране на програми, смяна на папка и извикване на PowerShell/CLI |
| **`.ps1`** | Windows (PowerShell) | `.\script.ps1` в терминал | Работа с процеси, JSON/CSV файлове, .NET автоматизация |
| **`.sh`** | Linux / macOS / Git Bash | `./script.sh` в терминал | Git автоматизация, сървърни задачи, Docker и CI/CD стъпки |

### 6.5. Автоматично създаване на готови помощни скриптове (`.bat` и `.sh`)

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

[📂 Назад към 🛠️ 01. Инструменти, Контрол на Версиите и Алгоритми Хъба](README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../README.md) | [🏛️ Начало Dev-Library](../../README.md)

© 2026 Dev-Library / 💻 Основни CLI команди за разработчици (.NET, PowerShell, Git & VS Code)

