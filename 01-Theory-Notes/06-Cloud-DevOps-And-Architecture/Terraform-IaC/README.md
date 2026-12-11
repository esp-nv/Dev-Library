[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Terraform и Infrastructure as Code (IaC)?](00-Intro-Terraform-IaC-Basics.md)

---

# 🏗️ Terraform & Infrastructure as Code (`Terraform-IaC/`)

> **Резюме на модула:** Пълно практическо ръководство по **Terraform** — индустриалният стандарт за **Infrastructure as Code (IaC)**. Покрива декларативния език **HCL (HashiCorp Configuration Language)**, жизнения цикъл (`init`, `plan`, `apply`, `destroy`), управлението на **`terraform.tfstate`**, променливи и преизползваеми модули с готови примери за **AWS** и **Microsoft Azure**.

---

## 🗺️ Учебна Програма (Пълен Списък на Файловете)

### Архитектурна Основа
* **[00-Intro. Какво е Terraform и Infrastructure as Code (IaC)?](00-Intro-Terraform-IaC-Basics.md)** — Житейската аналогия с архитектурния чертеж, Декларативен срещу Императивен подход и как работят Providers.

### Лекции (Теория + Подробно Коментиран HCL Синтаксис)
1. **Основен Синтаксис (HCL), Providers & Жизнен Цикъл (`init`, `plan`, `apply`)**
   * [01-00. Теория: Блокове в HCL, Providers и Дърво на Зависимостите](01-00-Terraform-HCL-And-Lifecycle.md)
   * [01-01. Синтаксис: Първи Конфигурации за AWS (S3) и Azure (Resource Group)](01-01-Syntax-HCL-AWS-And-Azure.md)
2. **Променливи, Изходни Данни и Функции (`variables`, `outputs`, `locals`)**
   * [02-00. Теория: Типове Променливи, `tfvars` Файлове и `data` Източници](02-00-Terraform-Variables-And-Data.md)
   * [02-01. Синтаксис: Динамични Конфигурации с `variables.tf`, `locals` и `outputs.tf`](02-01-Syntax-Variables-Locals-Outputs.md)
3. **Състояние на Инфраструктурата (`terraform.tfstate` & Remote Backend)**
   * [03-00. Теория: Защо Terraform Пази State, State Locking и Екипна Работа](03-00-Terraform-State-And-Backends.md)
   * [03-01. Синтаксис: Настройка на Remote Backend в Amazon S3 и Azure Blob Storage](03-01-Syntax-Remote-State-Backend.md)
4. **Преизползваема Инфраструктура: Модули (`modules`) & Цикли (`count`, `for_each`)**
   * [04-00. Теория: Изграждане на Модулна Архитектура (Dev / Staging / Prod)](04-00-Terraform-Modules-And-Loops.md)
   * [04-01. Синтаксис: Създаване и Извикване на Собствен Terraform Модул](04-01-Syntax-Terraform-Modules.md)

### Инженерни Справочници (94–99)
* **[94-Cheatsheet. Жизнен Цикъл, Структура на Проект и Архитектура на Terraform](94-Cheatsheet-Terraform-Architecture.md)** — Стандартна файлова структура и поток на изпълнение.
* **[95-Cheatsheet. Terraform CLI Команди (`init`, `plan`, `apply`, `state`, `import`)](95-Cheatsheet-Terraform-CLI.md)** — Бърз терминален справочник за ежедневна работа.
* **[96-Cheatsheet. HCL Синтаксис, Вградени Функции и `for_each` Шаблони](96-Cheatsheet-HCL-Functions.md)** — Готови конструкции за условия, цикли и динамични блокове.
* **[97-Troubleshooting. Чести Грешки в Terraform (`State Lock`, `Drift`, `Cycle`)](97-Troubleshooting-Terraform-Errors.md)** — Диагностика и безопасно възстановяване при счупен State или Drift.
* **[98-Best-Practices. Сигурност, Тайни и CI/CD Автоматизация с GitHub Actions](98-Best-Practices-Terraform-CICD.md)** — Как да пускате `terraform plan` в Pull Request без хардкоднати ключове.
* **[99-Interview-Questions. Въпроси за Интервю по Terraform & IaC](99-Interview-Questions-Terraform-IaC.md)** — 10 ключови въпроса с точни инженерни отговори.

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [▶️ Започни от 00-Intro. Какво е Terraform и Infrastructure as Code (IaC)?](00-Intro-Terraform-IaC-Basics.md)

© 2026 Dev-Library / 🏗️ Terraform & Infrastructure as Code
