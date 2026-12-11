[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 97. GitHub Actions YAML & Expressions Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

---

# 🚫 98. Common Errors, Broken Pipelines & Fixes (GitHub Actions)

> **Резюме:** Най-честите грешки, които спират GitHub Actions конвейерите (грешки с права, липсващи файлове между Jobs, проблеми с кеша и разлики в главни/малки букви в Docker таговете) и как да ги оправите веднага.

---

## 1. `Error: denied: permission_denied` при `docker push` към `ghcr.io`

* **Причина:** Вграденият `GITHUB_TOKEN` по подразбиране има права само за четене (`contents: read`) и няма право да записва пакети.
* **Решение:** Добавете изрично блок `permissions:` на ниво Workflow или Job:
  ```yaml
  permissions:
    contents: read
    packages: write
  ```

---

## 2. `invalid reference format: repository name must be lowercase`

* **Причина:** Вашето потребителско име или име на репозиторито в GitHub съдържа главна буква (напр. `IvanPetrov/MyShop`), но Docker регистрите строго изискват имената на образите да са изцяло с **малки букви**!
* **Решение:** Използвайте `docker/metadata-action@v5` (който автоматично ги превръща в малки букви) или конвертирайте името в bash:
  ```bash
  IMAGE_NAME_LOWER=\$(echo "\${{ github.repository }}" | tr '[:upper:]' '[:lower:]')
  ```

---

## 3. Файловете от Job 1 Липсват в Job 2

* **Причина:** Всеки `Job` стартира на **чисто нова виртуална машина (Runner)**! Файловете, компилирани в Job 1, не съществуват на диска в Job 2.
* **Решение:** Ако трябва да предадете компилирани файлове или тестови отчети между два Job-а, използвайте **`actions/upload-artifact@v4`** в Job 1 и **`actions/download-artifact@v4`** в Job 2.

---

## 4. `HttpError: Resource not accessible by integration` при OIDC Login

* **Причина:** Забравили сте да дадете право **`id-token: write`** на Workflow-а, без което GitHub не може да генерира OIDC токена за Azure или AWS.
* **Решение:** Добавете `id-token: write` в секция `permissions:`.

---

## 5. Тестовете Минават на Windows Лаптопа ви, но Падат на `ubuntu-latest`

* **Причина:** Windows не прави разлика между главни и малки букви в имената на файлове и папки (`appsettings.json` срещу `AppSettings.json`), докато **Linux (`ubuntu-latest`) е Case-Sensitive**!
* **Решение:** Винаги проверявайте точните имена на файловете и разделителите на пътища (`Path.Combine` вместо твърдо записано `\` в C#).

---

[⬅️ Назад към Домейн 06 (Облак, DevOps и Архитектура)](../README.md) | [📚 Инженерна Библиотека 01-Theory-Notes](../../README.md) | [🏛️ Начало Dev-Library](../../../README.md) | [📂 Текуща папка: 🔄 CI/CD & GitHub Actions](README.md) | [⬅️ Предишна: 97. GitHub Actions YAML & Expressions Cheat Sheet](97-Category-Cheat-Sheet.md) | [➡️ Следваща: 99. Interview Q&A, Скрити Капани & Debugging](99-Interview-QA-Traps-And-Debugging.md)

© 2026 Dev-Library / 🔄 CI/CD & GitHub Actions
