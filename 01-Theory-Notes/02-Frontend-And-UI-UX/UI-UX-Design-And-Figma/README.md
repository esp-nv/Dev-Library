[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🎯 UI/UX Design & Figma](README.md) | [▶️ Започни от 🎯 04-00. Intro to UI/UX & Product Design](04-00-Intro-To-UI-UX-And-Product-Design.md)

---

# 🎯 UI/UX Design & Figma Architecture

Дълбочинен инженерен и продуктов модул, посветен на фундаменталните принципи на **User Experience (UX)** и **User Interface (UI)** дизайна, **Information Architecture**, **8pt Grid & Typography Systems**, **WCAG 2.2 Accessibility**, професионалната архитектура във **Figma** (**Auto Layout**, **Components & Variants**, **Figma Variables & Design Tokens**), **Interactive Prototyping** и **Developer Handoff (Figma Dev Mode)**.

[▶️ Започни от 04-00. Intro to UI/UX & Product Design](04-00-Intro-To-UI-UX-And-Product-Design.md)

---

## 📚 Съдържание на модула (Лекции & Спецификации)

### 00. Архитектурен увод в UI/UX & Продуктовия Дизайн
* [04-00. Intro to UI/UX & Product Design](04-00-Intro-To-UI-UX-And-Product-Design.md) — Разлика между UI и UX, Design Thinking, User-Centered Design (UCD), Double Diamond модел и мястото на дизайна в софтуерния жизнен цикъл.

### 01. UX Research, Потребителски Потоци & Информационна Архитектура
* [04-01-00. UX Research & Information Architecture (Теория)](04-01-00-UX-Research-And-Information-Architecture.md) — User Personas, Empathy Maps, User Journey Maps, Information Architecture (IA), Sitemaps, User Flows и Card Sorting.
* [04-01-01. UX Deliverables & Templates — Specs](04-01-01-Artifacts-UX-Deliverables-And-Templates.md) — Практически шаблони и чеклисти за Personas, User Flows, Heuristic Evaluation (10-те принципа на Nielsen) и Usability Testing сценарии.

### 02. Wireframing, Layouts, Grids & Визуална Йерархия
* [04-02-00. Wireframing, Grids & Visual Hierarchy (Теория)](04-02-00-Wireframing-Grids-And-Visual-Hierarchy.md) — Low-Fi vs Mid-Fi vs Hi-Fi Wireframes, 12-колонна Responsive Grid система, 8pt Spatial System, Gestalt принципи и визуална йерархия (F-pattern / Z-pattern).
* [04-02-01. Grids, Spacing & Breakpoints — Specs](04-02-01-Patterns-Grids-Spacing-And-Breakpoints.md) — Конкретни конфигурации за Desktop/Tablet/Mobile grids, Spacing скали, Safe Areas и Responsive правила.

### 03. Типография, Цветови Системи & Accessibility (WCAG)
* [04-03-00. Typography, Color Theory & Accessibility (Теория)](04-03-00-Typography-Color-Theory-And-Accessibility.md) — Типографски скали, Line Height & Measure, цветови модели (HSL/OKLCH), 60-30-10 правило, Dark Mode архитектура и **WCAG 2.2** (AA/AAA контраст, Focus states, Screen Readers).
* [04-03-01. Type Scales & Color Palettes — Specs](04-03-01-Specs-Type-Scales-And-Color-Palettes.md) — Готови типографски скали (Modular Scale), семантични цветови палитри (Primary, Surface, Semantic states) и формули за контраст.

### 04. Figma Core: Frames, Auto Layout & Responsive Constraints
* [04-04-00. Figma Core, Auto Layout & Constraints (Теория)](04-04-00-Figma-Core-Auto-Layout-And-Constraints.md) — Frames vs Groups, вложения на Auto Layout (пряко съответствие с CSS Flexbox/Grid), Hug / Fill / Fixed режими, Constraints и Responsive Resizing.
* [04-04-01. Figma Auto Layout & Shortcuts — Workflow](04-04-01-Workflow-Figma-Auto-Layout-And-Shortcuts.md) — Практически шаблони за Auto Layout (Cards, Navbars, Forms, Modals) и професионални Figma клавишни комбинации.

### 05. Design Systems: Components, Variants, Variables & Tokens
* [04-05-00. Design Systems, Components & Variables (Теория)](04-05-00-Design-Systems-Components-And-Variables.md) — Atomic Design (Atoms → Molecules → Organisms), Component Properties (Boolean, Instance Swap, Text), Variants, **Figma Variables** (Colors, Numbers, Modes за Light/Dark & Breakpoints) и **Design Tokens** (W3C формат).
* [04-05-01. Component Library & Design Tokens — Architecture](04-05-01-Architecture-Component-Library-And-Tokens.md) — Именуване на токени (`primitive` → `semantic` → `component`), структура на мулти-бранд/мулти-тема библиотека и Token JSON примери.

### 06. Interactive Prototyping & Micro-interactions
* [04-06-00. Interactive Prototyping & Micro-interactions (Теория)](04-06-00-Interactive-Prototyping-And-Micro-interactions.md) — Prototyping Flows, Triggers & Actions, Smart Animate алгоритъм, Interactive Components (Hover, Focus, Pressed, Loading) и Usability Testing в Figma.
* [04-06-01. Smart Animate & Transitions — Recipes](04-06-01-Recipes-Smart-Animate-And-Transitions.md) — Готови рецепти за анимации (Drawers, Modals, Tabs, Skeleton loaders, Page transitions) с правилни Easing криви и времетраене.

### 07. Developer Handoff, Figma Dev Mode & Design-to-Code
* [04-07-00. Developer Handoff & Figma Dev Mode (Теория)](04-07-00-Developer-Handoff-And-Figma-Dev-Mode.md) — Подготовка на файлове за разработка, **Figma Dev Mode**, инспекция на CSS/Tokens, експорт на SVG/WebP активи, Code Connect и документация на Edge Cases (Empty, Loading, Error states).
* [04-07-01. Dev Handoff & Asset Export — Checklist](04-07-01-Checklist-Dev-Handoff-And-Asset-Export.md) — Стандартизиран Handoff чеклист за дизайнери и фронтенд разработчици + правила за оптимизация на SVG и растерни графики.

---

## 🛠️ Инженерни Справочници (96 – 99)

* [04-96. Design Performance & Asset Optimization](04-96-Design-Performance-And-Asset-Optimization.md) — Оптимизация на тежки Figma файлове (Memory usage, Nested variants) и уеб оптимизация на дизайн активи (SVG minification, Responsive images, Variable fonts).
* [04-97. Category Cheat Sheet](04-97-Category-Cheat-Sheet.md) — Бърз справочник: **Figma Auto Layout ↔ CSS Flexbox/Grid**, стандартни размери на UI елементи (Touch targets, Inputs, Modals), WCAG нива и Figma Shortcuts.
* [04-98. Common UI/UX Mistakes & Fixes](04-98-Common-UI-UX-Mistakes-And-Fixes.md) — Типични грешки (Groups вместо Frames, счупен Auto Layout, хардкоднати цветове без Variables, липсващи Error/Empty състояния, нисък контраст).
* [04-99. Interview Q&A, Portfolio & Design Critique](04-99-Interview-QA-Portfolio-And-Design-Critique.md) — Въпроси за UI/UX & Product Design интервюта, структуриране на Case Study и методология за Design Critique.

---

[🌐 Домейн: 🎨 02. Фронтенд и UI/UX Дизайн](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🎯 UI/UX Design & Figma](README.md) | [▶️ Започни от 🎯 04-00. Intro to UI/UX & Product Design](04-00-Intro-To-UI-UX-And-Product-Design.md)

© 2026 Dev-Library / 🎯 UI/UX Design & Figma Architecture
