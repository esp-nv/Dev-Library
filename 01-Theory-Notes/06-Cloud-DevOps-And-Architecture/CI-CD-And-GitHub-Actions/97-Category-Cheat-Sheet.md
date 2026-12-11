[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 96. Стратегии за Пускане (Blue-Green, Canary & Feature Flags)](96-Deployment-Strategies-BlueGreen-Canary.md) | [➡️ Следваща: 98. Common Errors, Broken Pipelines & Fixes](98-Common-Errors-And-Fixes.md)

---

# 📋 97. GitHub Actions YAML & Expressions — Cheat Sheet

> **Резюме:** Бърз справочник с най-използваните тригери (`on:`), вградени променливи (`github.*`, `secrets.*`), условия (`if:`) и защита срещу застъпващи се изпълнения (`concurrency:`).

---

## 1. Често Използвани Тригери (`on:`)

```yaml
on:
  push:
    branches: [ main ]
    paths: [ 'src/**', 'Dockerfile' ]   # Пуска се САМО ако са променени файлове в тези папки!
  pull_request:
    branches: [ main ]
  schedule:
    - cron: '0 3 * * *'                  # Всеки ден в 03:00 UTC (напр. за нощни тестове)
  workflow_dispatch:                     # Бутон за ръчно пускане от интерфейса на GitHub
```

---

## 2. Защита Срещу Паралелно Застъпване (`concurrency:`)

Ако направите два бързи `git push` един след друг за 10 секунди, този блок автоматично прекратява старото CI изпълнение за същия Pull Request и пести време:

```yaml
concurrency:
  group:  github.workflow -{{ github.ref }}
  cancel-in-progress: true    # Спира старото изпълнение (за Production Deploy сложете false!)
```

---

## 3. Полезни Вградени Променливи и Условия

| Израз | Какво връща? |
| :--- | :--- |
| `\${{ github.sha }}` | Пълният 40-символен Git Commit Hash |
| `\${{ github.ref_name }}` | Името на текущия клон или таг (напр. `main` или `v1.0.0`) |
| `\${{ github.repository }}` | Пълното име на репото (`owner/repo`) |
| `\${{ secrets.MY_SECRET }}` | Стойността на криптирана тайна от Settings $\rightarrow$ Secrets |
| `\${{ vars.MY_VARIABLE }}` | Стойността на обикновена променлива от Settings $\rightarrow$ Variables |
| `if: github.ref == 'refs/heads/main'` | Изпълнява стъпката само когато кодът е в клон `main` |
| `if: failure()` | Изпълнява стъпката само ако предишна стъпка е гръмнала (напр. за известие в Slack) |

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 96. Стратегии за Пускане (Blue-Green, Canary & Feature Flags)](96-Deployment-Strategies-BlueGreen-Canary.md) | [➡️ Следваща: 98. Common Errors, Broken Pipelines & Fixes](98-Common-Errors-And-Fixes.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
